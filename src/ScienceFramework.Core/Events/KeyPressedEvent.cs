namespace ScienceFramework.Core.Events
{
    /// <summary>
    /// 按键按下（含操作系统产生的自动重复）。
    /// </summary>
    public readonly struct KeyPressedEvent
    {
        /// <summary>按下的按键。</summary>
        public readonly KeyCode Key;

        /// <summary>是否为系统重复产生的按下。</summary>
        public readonly bool IsRepeat;

        /// <summary>按下后的修饰键状态。</summary>
        public readonly KeyModifiers Modifiers;

        /// <summary>
        /// 创建事件。
        /// </summary>
        /// <param name="key">按下的按键。</param>
        /// <param name="isRepeat">是否由系统重复产生。</param>
        /// <param name="modifiers">按下后的修饰键。</param>
        public KeyPressedEvent(KeyCode key, bool isRepeat, KeyModifiers modifiers)
        {
            this.Key = key;
            this.IsRepeat = isRepeat;
            this.Modifiers = modifiers;
        }
    }
}