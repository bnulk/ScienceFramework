using System;

namespace ScienceFramework.Core
{
    /// <summary>
    /// 主循环实现：采样时钟、计算帧间隔、执行更新与绘制，直到收到退出请求。
    /// <para>
    /// 三个保护措施写在实现里而不是留给调用方：
    /// </para>
    /// <list type="bullet">
    /// <item><description>巨帧钳制：单帧时间增量不超过 <see cref="MaxFrameDeltaSeconds"/>，
    /// 避免断点调试或系统挂起后一次补上数秒的模拟；</description></item>
    /// <item><description>单帧更新次数上限：固定步长下最多补算 <see cref="MaxUpdatesPerFrame"/> 次，
    /// 避免"死亡螺旋"（算不完 → 越积越多 → 更算不完）；</description></item>
    /// <item><description>负数增量归零：时钟若因实现问题倒退，不会产生负时间步。</description></item>
    /// </list>
    /// </summary>
    internal sealed class GameLoop
    {
        /// <summary>单帧允许计入的最大时间增量（秒）。</summary>
        private const double MaxFrameDeltaSeconds = 0.25;

        /// <summary>单帧最多执行的固定步长更新次数。</summary>
        private const int MaxUpdatesPerFrame = 8;

        /// <summary>
        /// 帧率平滑的时间常数（秒）。数值越大，显示的帧率越稳但反应越慢。
        /// 0.5 秒意味着大约半秒内跟随一次明显变化。
        /// </summary>
        private const double FpsSmoothingTimeConstantSeconds = 0.5;

        private readonly ScienceApplication application;
        private readonly IApplicationHost host;
        private readonly IFrameClock clock;
        private readonly AppConfig config;

        private double smoothedFramesPerSecond;
        private bool hasFramesPerSecondSample;

        /// <summary>
        /// 创建主循环。
        /// </summary>
        /// <param name="application">被驱动的应用实例。</param>
        /// <param name="host">应用宿主。</param>
        /// <param name="clock">帧时钟。</param>
        /// <param name="config">已校验的配置。</param>
        public GameLoop(ScienceApplication application, IApplicationHost host, IFrameClock clock, AppConfig config)
        {
            this.application = application;
            this.host = host;
            this.clock = clock;
            this.config = config;
            this.smoothedFramesPerSecond = 0.0;
            this.hasFramesPerSecondSample = false;
        }

        /// <summary>
        /// 运行循环，直到宿主或应用请求退出，或达到配置的帧数上限。
        /// </summary>
        public void Run()
        {
            double previousSeconds = this.clock.ElapsedSeconds;
            double accumulatorSeconds = 0.0;
            long frameIndex = 0;

            while (true)
            {
                // 先泵事件：窗口关闭、按键等输入必须在更新之前生效。
                this.host.PumpEvents();

                if (this.host.IsExitRequested)
                {
                    break;
                }

                if (this.application.IsExitRequested)
                {
                    break;
                }

                if (this.config.MaxFrames > 0 && frameIndex >= this.config.MaxFrames)
                {
                    break;
                }

                double nowSeconds = this.clock.ElapsedSeconds;
                double deltaSeconds = nowSeconds - previousSeconds;
                previousSeconds = nowSeconds;

                if (deltaSeconds < 0.0)
                {
                    deltaSeconds = 0.0;
                }

                if (deltaSeconds > MaxFrameDeltaSeconds)
                {
                    deltaSeconds = MaxFrameDeltaSeconds;
                }

                this.UpdateFramesPerSecond(deltaSeconds);

                if (this.config.UseFixedTimestep)
                {
                    accumulatorSeconds = this.StepFixed(accumulatorSeconds, deltaSeconds, nowSeconds, frameIndex);
                }
                else
                {
                    FrameTime updateTime = new FrameTime(deltaSeconds, nowSeconds, frameIndex, this.smoothedFramesPerSecond);
                    this.application.Tick(updateTime);
                }

                // 绘制始终使用真实帧间隔，即使更新使用的是固定步长。
                FrameTime renderTime = new FrameTime(deltaSeconds, nowSeconds, frameIndex, this.smoothedFramesPerSecond);
                this.application.Render(renderTime);
                this.host.Present(renderTime);

                frameIndex = frameIndex + 1;
            }
        }

        /// <summary>
        /// 固定步长推进：把本帧真实耗时累积起来，按固定步长结算整数次更新。
        /// </summary>
        /// <param name="accumulatorSeconds">进入本帧时尚未结算的时间（秒）。</param>
        /// <param name="deltaSeconds">本帧真实耗时（秒），已钳制。</param>
        /// <param name="nowSeconds">本帧的累计时间（秒），同一帧内的多次更新共享该值。</param>
        /// <param name="frameIndex">当前帧序号。</param>
        /// <returns>结算后剩余的时间（秒）。</returns>
        private double StepFixed(double accumulatorSeconds, double deltaSeconds, double nowSeconds, long frameIndex)
        {
            double stepSeconds = this.config.FixedTimestepSeconds;
            double remainingSeconds = accumulatorSeconds + deltaSeconds;
            int updateCount = 0;

            while (remainingSeconds >= stepSeconds && updateCount < MaxUpdatesPerFrame)
            {
                FrameTime updateTime = new FrameTime(stepSeconds, nowSeconds, frameIndex, this.smoothedFramesPerSecond);
                this.application.Tick(updateTime);
                remainingSeconds = remainingSeconds - stepSeconds;
                updateCount = updateCount + 1;
            }

            // 达到单帧上限仍有积压时，丢弃积压时间。
            // 宁可让模拟"变慢于真实时间"，也不要让循环永远追不上。
            if (updateCount >= MaxUpdatesPerFrame && remainingSeconds >= stepSeconds)
            {
                remainingSeconds = 0.0;
            }

            return remainingSeconds;
        }

        /// <summary>
        /// 更新平滑帧率。
        /// <para>
        /// 使用指数移动平均的连续形式：alpha = 1 - exp(-dt / tau)。
        /// 相比固定 alpha 的写法，这种形式保证平滑程度与帧率无关：
        /// 无论 30 帧还是 144 帧，同样的时间常数产生同样的响应速度。
        /// </para>
        /// </summary>
        /// <param name="deltaSeconds">本帧真实耗时（秒）。</param>
        private void UpdateFramesPerSecond(double deltaSeconds)
        {
            if (deltaSeconds <= 0.0)
            {
                // 时间为 0 时瞬时帧率无定义，保持上一次的平滑值。
                return;
            }

            double instantFramesPerSecond = 1.0 / deltaSeconds;

            if (this.hasFramesPerSecondSample == false)
            {
                // 第一帧没有历史可平滑，直接采用瞬时值，避免启动时长时间显示 0。
                this.smoothedFramesPerSecond = instantFramesPerSecond;
                this.hasFramesPerSecondSample = true;
                return;
            }

            double alpha = 1.0 - Math.Exp(-deltaSeconds / FpsSmoothingTimeConstantSeconds);
            this.smoothedFramesPerSecond =
                this.smoothedFramesPerSecond + (instantFramesPerSecond - this.smoothedFramesPerSecond) * alpha;
        }
    }
}