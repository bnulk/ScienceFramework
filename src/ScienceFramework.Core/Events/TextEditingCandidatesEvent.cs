namespace ScienceFramework.Core.Events
{
    /// <summary>
    /// 输入法候选词更新。
    /// </summary>
    public readonly struct TextEditingCandidatesEvent
    {
        /// <summary>候选词列表。</summary>
        public readonly string[] Candidates;

        /// <summary>选中下标，-1 表示未选中。</summary>
        public readonly int SelectedIndex;

        /// <summary>
        /// 创建事件。
        /// </summary>
        /// <param name="candidates">候选词列表。</param>
        /// <param name="selectedIndex">选中下标。</param>
        public TextEditingCandidatesEvent(string[] candidates, int selectedIndex)
        {
            this.Candidates = candidates;
            this.SelectedIndex = selectedIndex;
        }
    }
}