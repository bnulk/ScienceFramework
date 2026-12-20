using ScienceFramework.Core.Events;

namespace ScienceFramework.Core
{
    /// <summary>
    /// 无窗口宿主：不创建任何平台资源，只推进主循环。
    /// <para>
    /// 用途有三类：
    /// 1. 自动化测试：在没有图形设备的机器上验证生命周期与主循环；
    /// 2. 批处理与离线计算：需要逐帧逻辑但不需要显示的科学应用；
    /// 3. M1 阶段的联调：在窗口层实现之前先跑通 <see cref="ScienceApplication"/>。
    /// </para>
    /// <para>
    /// 该宿主不会限制帧率，循环会以最快速度推进；用 <see cref="AppConfig.MaxFrames"/>
    /// 控制运行帧数，避免无限循环。
    /// </para>
    /// </summary>
    public sealed class HeadlessHost : IApplicationHost
    {
        private int framesPresented;
        private readonly NullRenderer renderer = new NullRenderer();
        private readonly InputState input = new InputState();
        private readonly EventBus eventBus = new EventBus();
        private readonly TextInputState textInput = new TextInputState();
        private bool initialized;

        /// <summary>已呈现的帧数，可用于验证主循环是否按预期推进。</summary>
        public int FramesPresented
        {
            get
            {
                return this.framesPresented;
            }
        }

        /// <summary>是否已经完成初始化。</summary>
        public bool IsInitialized
        {
            get
            {
                return this.initialized;
            }
        }

        /// <summary>记录初始化状态。不创建任何资源。</summary>
        /// <param name="config">已经过校验的应用配置。</param>
        public void Initialize(AppConfig config)
        {
            this.framesPresented = 0;
            this.initialized = true;
        }

        /// <summary>无事件源，因此本方法不做任何事。</summary>
        public void PumpEvents()
        {
            this.input.BeginFrame();
        }

        /// <summary>无窗口，因此永远不会由宿主发起退出。</summary>
        public bool IsExitRequested
        {
            get
            {
                return false;
            }
        }

        /// <summary>空渲染器：所有绘制调用都会被静默忽略。</summary>
        public IRenderer Renderer
        {
            get
            {
                return this.renderer;
            }
        }

        /// <summary>无窗口时永远为空的输入状态。</summary>
        public InputState Input
        {
            get
            {
                return this.input;
            }
        }

        /// <summary>无窗口宿主的事件总线：没有事件源，但应用仍可安全订阅。</summary>
        public EventBus EventBus
        {
            get
            {
                return this.eventBus;
            }
        }

        /// <summary>无窗口时永远为空的文本输入状态。</summary>
        public TextInputState TextInput
        {
            get
            {
                return this.textInput;
            }
        }

        /// <summary>累计已呈现帧数。无窗口，帧时间被忽略。</summary>
        /// <param name="time">本帧的时间信息。</param>
        public void Present(FrameTime time)
        {
            this.framesPresented = this.framesPresented + 1;
        }

        /// <summary>清除初始化状态。</summary>
        public void Shutdown()
        {
            this.initialized = false;
        }
    }
}
