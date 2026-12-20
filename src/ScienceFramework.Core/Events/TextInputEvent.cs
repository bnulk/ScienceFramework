namespace ScienceFramework.Core.Events
{
    /// <summary>
    /// 文本上屏：一次可能包含多个字符（例如输入法一次提交一个词）。
    /// </summary>
    public readonly struct TextInputEvent
    {
        /// <summary>已确认的文本。</summary>
        public readonly string Text;

        /// <summary>
        /// 创建事件。
        /// </summary>
        /// <param name="text">已确认的文本。</param>
        public TextInputEvent(string text)
        {
            this.Text = text;
        }
    }
}