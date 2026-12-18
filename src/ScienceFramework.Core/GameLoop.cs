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

        private readonly ScienceApplication application;
        private readonly IApplicationHost host;
        private readonly IFrameClock clock;
        private readonly AppConfig config;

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
        }

        /// <summary>
        /// 运行循环，直到宿主或应用请求退出，或达到配置的帧数上限。
        /// </summary>
        public void Run()
        {
            double previousSeconds = this.clock.ElapsedSeconds;
            double accumulatorSeconds = 0.0;
            int frameIndex = 0;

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

                if (this.config.UseFixedTimestep)
                {
                    accumulatorSeconds = this.StepFixed(accumulatorSeconds, deltaSeconds);
                }
                else
                {
                    this.application.Tick(deltaSeconds);
                }

                this.application.Render();
                this.host.Present();

                frameIndex = frameIndex + 1;
            }
        }

        /// <summary>
        /// 固定步长推进：把本帧真实耗时累积起来，按固定步长结算整数次更新。
        /// </summary>
        /// <param name="accumulatorSeconds">进入本帧时尚未结算的时间（秒）。</param>
        /// <param name="deltaSeconds">本帧真实耗时（秒），已钳制。</param>
        /// <returns>结算后剩余的时间（秒）。</returns>
        private double StepFixed(double accumulatorSeconds, double deltaSeconds)
        {
            double stepSeconds = this.config.FixedTimestepSeconds;
            double remainingSeconds = accumulatorSeconds + deltaSeconds;
            int updateCount = 0;

            while (remainingSeconds >= stepSeconds && updateCount < MaxUpdatesPerFrame)
            {
                this.application.Tick(stepSeconds);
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
    }
}