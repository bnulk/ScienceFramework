using System;
using System.Collections.Generic;
using System.Text;

namespace ScienceFramework.Core
{
    /// <summary>
    /// 文本输入状态：输入法的预编辑串、选区与候选词。
    /// <para>
    /// 与 <see cref="InputState"/> 不同，这些内容**跨帧持续**：用户输入拼音期间，
    /// 预编辑串会一直存在，直到上屏或取消。
    /// </para>
    /// <para>
    /// 选区起点与长度按平台定义（SDL 使用 UTF-8 字节偏移），v0.1 只透传，
    /// 由将来的 TextBox 负责换算成字符索引。
    /// </para>
    /// </summary>
    public sealed class TextInputState
    {
        private string compositionText;
        private int compositionStart;
        private int compositionLength;
        private string[] candidates;
        private int selectedCandidateIndex;
        private readonly StringBuilder committedText;

        /// <summary>
        /// 创建空状态：没有预编辑串与候选词。
        /// </summary>
        public TextInputState()
        {
            this.compositionText = string.Empty;
            this.compositionStart = 0;
            this.compositionLength = 0;
            this.candidates = Array.Empty<string>();
            this.selectedCandidateIndex = -1;
            this.committedText = new StringBuilder();
        }

        /// <summary>本帧已上屏、尚未被界面消费的文本。</summary>
        public string CommittedText
        {
            get
            {
                return this.committedText.ToString();
            }
        }

        /// <summary>开始新的一帧：清空已上屏文本，保留输入法预编辑状态。</summary>
        public void BeginFrame()
        {
            this.committedText.Clear();
        }

        /// <summary>追加一段已上屏文本，供本帧界面消费。</summary>
        /// <param name="text">已上屏文本，不能为 null。</param>
        /// <exception cref="ArgumentNullException"><paramref name="text"/> 为 null 时抛出。</exception>
        public void AppendCommittedText(string text)
        {
            if (text == null)
            {
                throw new ArgumentNullException(nameof(text));
            }

            this.committedText.Append(text);
        }

        /// <summary>取走并清空本帧已上屏文本。</summary>
        /// <returns>已上屏文本。</returns>
        public string TakeCommittedText()
        {
            string result = this.committedText.ToString();
            this.committedText.Clear();
            return result;
        }

        /// <summary>当前预编辑串（输入法尚未上屏的文本）；为空表示没有正在输入。</summary>
        public string CompositionText
        {
            get
            {
                return this.compositionText;
            }
        }

        /// <summary>预编辑串中的选区起点（平台定义的单位）。</summary>
        public int CompositionStart
        {
            get
            {
                return this.compositionStart;
            }
        }

        /// <summary>预编辑串中的选区长度（平台定义的单位）。</summary>
        public int CompositionLength
        {
            get
            {
                return this.compositionLength;
            }
        }

        /// <summary>当前候选词列表；没有候选时为空。</summary>
        public IReadOnlyList<string> Candidates
        {
            get
            {
                return this.candidates;
            }
        }

        /// <summary>当前选中的候选词下标；没有选中时为 -1。</summary>
        public int SelectedCandidateIndex
        {
            get
            {
                return this.selectedCandidateIndex;
            }
        }

        /// <summary>是否正在输入（预编辑串非空）。</summary>
        public bool IsComposing
        {
            get
            {
                return this.compositionText.Length > 0;
            }
        }

        /// <summary>
        /// 更新预编辑串。文本为空时同时清空候选词。
        /// </summary>
        /// <param name="text">预编辑串，不能为 null。</param>
        /// <param name="start">选区起点（平台单位）。</param>
        /// <param name="length">选区长度（平台单位）。</param>
        /// <exception cref="ArgumentNullException"><paramref name="text"/> 为 null 时抛出。</exception>
        public void SetComposition(string text, int start, int length)
        {
            if (text == null)
            {
                throw new ArgumentNullException(nameof(text));
            }

            this.compositionText = text;
            this.compositionStart = start;
            this.compositionLength = length;

            if (text.Length == 0)
            {
                this.candidates = Array.Empty<string>();
                this.selectedCandidateIndex = -1;
            }
        }

        /// <summary>
        /// 更新候选词列表。由宿主在收到候选事件时调用。
        /// </summary>
        /// <param name="newCandidates">候选词；不能为 null。</param>
        /// <param name="selected">选中下标，-1 表示未选中。</param>
        /// <exception cref="ArgumentNullException"><paramref name="newCandidates"/> 为 null 时抛出。</exception>
        public void SetCandidates(string[] newCandidates, int selected)
        {
            if (newCandidates == null)
            {
                throw new ArgumentNullException(nameof(newCandidates));
            }

            this.candidates = newCandidates;
            this.selectedCandidateIndex = selected;
        }

        /// <summary>
        /// 清空预编辑串与候选词（例如文本已上屏）。
        /// </summary>
        public void Clear()
        {
            this.compositionText = string.Empty;
            this.compositionStart = 0;
            this.compositionLength = 0;
            this.candidates = Array.Empty<string>();
            this.selectedCandidateIndex = -1;
        }
    }
}
