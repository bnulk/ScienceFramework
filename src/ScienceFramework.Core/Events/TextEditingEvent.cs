namespace ScienceFramework.Core.Events
{
    /// <summary>
    /// 输入法预编辑串更新（尚未上屏）。
    /// </summary>
    public readonly struct TextEditingEvent
    {
        /// <summary>预编辑串。</summary>
        public readonly string Text;

        /// <summary>选区起点（平台单位）。</summary>
        public readonly int Start;

        /// <summary>选区长度（平台单位）。</summary>
        public readonly int Length;

        /// <summary>
        /// 创建事件。
        /// </summary>
        /// <param name="text">预编辑串。</param>
        /// <param name="start">选区起点。</param>
        /// <param name="length">选区长度。</param>
        public TextEditingEvent(string text, int start, int length)
        {
            this.Text = text;
            this.Start = start;
            this.Length = length;
        }
    }
}