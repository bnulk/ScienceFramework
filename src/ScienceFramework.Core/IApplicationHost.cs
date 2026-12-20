using ScienceFramework.Core.Events;

namespace ScienceFramework.Core
{
    /// <summary>
    /// 应用宿主抽象：负责窗口、事件泵与画面呈现，是主循环之外唯一与平台打交道的地方。
    /// <para>
    /// 生命周期由 <see cref="ScienceApplication.Run"/> 驱动，顺序固定为：
    /// <see cref="Initialize"/> → 每帧 <see cref="PumpEvents"/> 与 <see cref="Present"/> → <see cref="Shutdown"/>。
    /// </para>
    /// <para>
    /// 该抽象把"平台"与"应用"解耦：M1 使用 <see cref="HeadlessHost"/>（无窗口），
    /// 后续里程碑加入基于 SDL 的宿主实现，而 <see cref="ScienceApplication"/> 无需改动。
    /// </para>
    /// </summary>
    public interface IApplicationHost
    {
        /// <summary>
        /// 按配置创建平台资源（窗口、渲染器、字体上下文等）。只会在启动时调用一次。
        /// </summary>
        /// <param name="config">已经过校验的应用配置。</param>
        void Initialize(AppConfig config);

        /// <summary>
        /// 处理自上一帧以来产生的平台事件（鼠标、键盘、窗口关闭等）。
        /// 每帧调用一次，必须是非阻塞的。
        /// </summary>
        void PumpEvents();

        /// <summary>
        /// 平台是否已请求退出（例如用户点击了窗口关闭按钮）。
        /// 主循环每帧检查该属性，为 true 时结束循环。
        /// </summary>
        bool IsExitRequested { get; }

        /// <summary>
        /// 当前渲染器。宿主必须始终返回可用实例：无窗口宿主返回空渲染器，
        /// 因此应用在 <see cref="ScienceApplication.OnRender"/> 中不需要判空。
        /// </summary>
        IRenderer Renderer { get; }

        /// <summary>
        /// 每帧的输入快照。无窗口宿主返回永远为空的状态，应用无需判空。
        /// </summary>
        InputState Input { get; }

        /// <summary>事件总线：宿主在泵事件时同步派发输入与窗口事件。</summary>
        EventBus EventBus { get; }

        /// <summary>文本输入状态（输入法预编辑串与候选词）。无窗口宿主返回永远为空的状态。</summary>
        TextInputState TextInput { get; }

        /// <summary>
        /// 呈现本帧画面。每帧在 <see cref="ScienceApplication.OnRender"/> 之后调用一次。
        /// </summary>
        /// <param name="time">本帧的时间信息，宿主可用它在标题栏显示帧率或做统计。</param>
        void Present(FrameTime time);

        /// <summary>
        /// 释放平台资源。无论正常运行结束还是异常退出都会被调用一次。
        /// </summary>
        void Shutdown();
    }
}
