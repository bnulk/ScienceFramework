namespace ScienceFramework.Core.Events
{
    /// <summary>
    /// 窗口键盘焦点变化。
    /// </summary>
    public readonly struct WindowFocusChangedEvent
    {
        /// <summary>当前是否拥有键盘焦点。</summary>
        public readonly bool HasKeyboardFocus;

        /// <summary>
        /// 创建事件。
        /// </summary>
        /// <param name="hasKeyboardFocus">是否拥有焦点。</param>
        public WindowFocusChangedEvent(bool hasKeyboardFocus)
        {
            this.HasKeyboardFocus = hasKeyboardFocus;
        }
    }
}