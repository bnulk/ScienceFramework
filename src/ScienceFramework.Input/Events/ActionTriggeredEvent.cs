namespace ScienceFramework.Input.Events
{
    /// <summary>
    /// 逻辑动作被触发：应用只关心动作名，不关心是哪个键触发的。
    /// </summary>
    public readonly struct ActionTriggeredEvent
    {
        /// <summary>动作名，例如 ZoomIn、ResetView。</summary>
        public readonly string Action;

        /// <summary>
        /// 创建事件。
        /// </summary>
        /// <param name="action">动作名。</param>
        public ActionTriggeredEvent(string action)
        {
            this.Action = action;
        }
    }
}
