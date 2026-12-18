using System;

namespace ScienceFramework.Core
{
    /// <summary>
    /// 所有科学应用与工具的基类：负责编排启动、逐帧循环与关闭的全部顺序。
    /// <para>
    /// 生命周期顺序固定为：
    /// </para>
    /// <list type="number">
    /// <item><description><see cref="OnConfigure"/>：填写 <see cref="AppConfig"/>，此后配置被校验；</description></item>
    /// <item><description>宿主 <see cref="IApplicationHost.Initialize"/>：创建窗口等平台资源；</description></item>
    /// <item><description><see cref="OnLoad"/>：装载数据与资源，此时平台已可用；</description></item>
    /// <item><description>每帧：<see cref="OnUpdate"/> 若干次（固定步长时）或一次（可变步长时），随后 <see cref="OnRender"/> 一次；</description></item>
    /// <item><description><see cref="OnShutdown"/>：释放应用资源，随后宿主 <see cref="IApplicationHost.Shutdown"/>。</description></item>
    /// </list>
    /// <para>
    /// 子类只需覆盖自己关心的方法；未覆盖的阶段为空实现，因此"继承即可运行"。
    /// </para>
    /// </summary>
    public abstract class ScienceApplication
    {
        private readonly AppConfig config;
        private bool exitRequested;
        private bool hasRun;

        /// <summary>
        /// 创建应用实例，同时创建默认配置对象。
        /// </summary>
        protected ScienceApplication()
        {
            this.config = new AppConfig();
        }

        /// <summary>
        /// 本次运行使用的配置。该对象在 <see cref="OnConfigure"/> 中填写，
        /// 之后由框架持有，应用不应在运行期间再修改。
        /// </summary>
        protected AppConfig Config
        {
            get
            {
                return this.config;
            }
        }

        /// <summary>
        /// 运行应用：执行完整生命周期，直到用户关闭窗口、请求退出或达到帧数上限。
        /// </summary>
        /// <param name="host">应用宿主，负责窗口、事件与画面呈现。</param>
        /// <returns>进程退出码，正常结束为 0。</returns>
        /// <exception cref="ArgumentNullException"><paramref name="host"/> 为 null 时抛出。</exception>
        /// <exception cref="InvalidOperationException">同一个实例被重复运行时抛出。</exception>
        public int Run(IApplicationHost host)
        {
            if (host == null)
            {
                throw new ArgumentNullException(nameof(host));
            }

            if (this.hasRun)
            {
                throw new InvalidOperationException("同一个 ScienceApplication 实例只能运行一次；如需重启，请创建新实例。");
            }

            this.hasRun = true;

            // 先让应用填写配置，再统一校验：此时还没有分配任何平台资源，失败代价最小。
            this.OnConfigure(this.config);
            this.config.Validate();

            host.Initialize(this.config);

            try
            {
                this.OnLoad();

                GameLoop loop = new GameLoop(this, host, this.CreateFrameClock(), this.config);
                loop.Run();
            }
            finally
            {
                // 即使 OnLoad 或主循环抛出异常，也必须执行清理：
                // 已分配的资源不释放，比吞掉异常更难排查。
                try
                {
                    this.OnShutdown();
                }
                finally
                {
                    host.Shutdown();
                }
            }

            return 0;
        }

        /// <summary>
        /// 请求退出主循环。可在 <see cref="OnUpdate"/> 或事件回调中调用。
        /// 当前帧仍会走完 <see cref="OnRender"/>，循环在下一帧开始时结束。
        /// </summary>
        public void RequestExit()
        {
            this.exitRequested = true;
        }

        /// <summary>
        /// 创建帧时钟。默认使用 <see cref="StopwatchFrameClock"/>；
        /// 测试通过覆盖该方法来注入脚本化时钟，从而获得确定性的时间序列。
        /// </summary>
        /// <returns>主循环使用的时钟。</returns>
        protected virtual IFrameClock CreateFrameClock()
        {
            return new StopwatchFrameClock();
        }

        /// <summary>
        /// 填写应用配置。仅在启动时调用一次，此时尚未创建任何平台资源。
        /// </summary>
        /// <param name="config">待填写的配置对象，其默认值已可用。</param>
        protected virtual void OnConfigure(AppConfig config)
        {
        }

        /// <summary>
        /// 装载应用数据与资源。仅在启动时调用一次，此时平台资源已就绪。
        /// </summary>
        protected virtual void OnLoad()
        {
        }

        /// <summary>
        /// 更新一帧逻辑。
        /// <para>
        /// 固定步长模式下，一帧内可能被调用多次，每次的 <see cref="FrameTime.DeltaSeconds"/>
        /// 都等于 <see cref="AppConfig.FixedTimestepSeconds"/>；可变步长模式下每帧调用一次。
        /// </para>
        /// </summary>
        /// <param name="time">本帧的时间信息。</param>
        protected virtual void OnUpdate(FrameTime time)
        {
        }

        /// <summary>
        /// 绘制一帧画面。每帧在全部 <see cref="OnUpdate"/> 之后调用一次。
        /// </summary>
        /// <param name="time">本帧的时间信息，其中 <see cref="FrameTime.DeltaSeconds"/> 始终是真实帧间隔。</param>
        protected virtual void OnRender(FrameTime time)
        {
        }

        /// <summary>
        /// 释放应用资源。无论正常结束还是异常退出都会被调用一次。
        /// </summary>
        protected virtual void OnShutdown()
        {
        }

        /// <summary>
        /// 应用是否已请求退出。供主循环查询。
        /// </summary>
        internal bool IsExitRequested
        {
            get
            {
                return this.exitRequested;
            }
        }

        /// <summary>
        /// 驱动一次逻辑更新。由主循环调用，把受保护的钩子暴露给同程序集内的循环实现。
        /// </summary>
        /// <param name="time">本帧的时间信息。</param>
        internal void Tick(FrameTime time)
        {
            this.OnUpdate(time);
        }

        /// <summary>
        /// 驱动一次绘制。由主循环调用。
        /// </summary>
        /// <param name="time">本帧的时间信息。</param>
        internal void Render(FrameTime time)
        {
            this.OnRender(time);
        }
    }
}