using ScienceFramework.Core.Events;

namespace ScienceFramework.Core.Input
{
    /// <summary>
    /// 输入消费者：UI 控件或场景都可以实现它。
    /// <para>
    /// 每个处理方法返回"是否消费"。返回 true 表示事件已被处理，
    /// 路由不会再把它交给下一级——这就是输入优先级的实现方式。
    /// </para>
    /// </summary>
    public interface IInputSink
    {
        /// <summary>处理按键按下。</summary>
        /// <param name="eventData">事件。</param>
        /// <returns>已消费时为 true。</returns>
        bool HandleKeyPressed(KeyPressedEvent eventData);

        /// <summary>处理按键松开。</summary>
        /// <param name="eventData">事件。</param>
        /// <returns>已消费时为 true。</returns>
        bool HandleKeyReleased(KeyReleasedEvent eventData);

        /// <summary>处理文本上屏。</summary>
        /// <param name="eventData">事件。</param>
        /// <returns>已消费时为 true。</returns>
        bool HandleTextInput(TextInputEvent eventData);

        /// <summary>处理鼠标按键。</summary>
        /// <param name="eventData">事件。</param>
        /// <returns>已消费时为 true。</returns>
        bool HandleMouseButton(MouseButtonEvent eventData);

        /// <summary>处理滚轮。</summary>
        /// <param name="eventData">事件。</param>
        /// <returns>已消费时为 true。</returns>
        bool HandleMouseWheel(MouseWheelEvent eventData);

        /// <summary>处理鼠标移动。</summary>
        /// <param name="eventData">事件。</param>
        /// <returns>已消费时为 true。</returns>
        bool HandleMouseMoved(MouseMovedEvent eventData);
    }
}