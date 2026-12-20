namespace ScienceFramework.Core.Events
{
    /// <summary>
    /// 按键松开。
    /// </summary>
    public readonly struct KeyReleasedEvent
    {
        /// <summary>松开的按键。</summary>
        public readonly KeyCode Key;

        /// <summary>松开后的修饰键状态。</summary>
        public readonly KeyModifiers Modifiers;

        /// <summary>
        /// 创建事件。
        /// </summary>
        /// <param name="key">松开的按键。</param>
        /// <param name="modifiers">松开后的修饰键。</param>
        public KeyReleasedEvent(KeyCode key, KeyModifiers modifiers)
        {
            this.Key = key;
            this.Modifiers = modifiers;
        }
    }
}