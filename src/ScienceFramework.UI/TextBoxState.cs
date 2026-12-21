using System;

namespace ScienceFramework.UI
{
    /// <summary>
    /// TextBox 的可序列化编辑状态：文本、光标、选区和水平滚动。
    /// 由应用持有并跨帧复用，不存放在控件临时结构体中。
    /// </summary>
    public sealed class TextBoxState
    {
        private string text;
        private int caretIndex;
        private int selectionAnchor;
        private float scrollX;

        /// <summary>创建空文本框状态。</summary>
        public TextBoxState()
        {
            this.text = string.Empty;
            this.caretIndex = 0;
            this.selectionAnchor = 0;
            this.scrollX = 0.0f;
        }

        /// <summary>创建带初始文本的状态。</summary>
        /// <param name="initialText">初始文本，不能为 null。</param>
        public TextBoxState(string initialText)
        {
            if (initialText == null)
            {
                throw new ArgumentNullException(nameof(initialText));
            }

            this.text = initialText;
            this.caretIndex = initialText.Length;
            this.selectionAnchor = this.caretIndex;
            this.scrollX = 0.0f;
        }

        /// <summary>当前文本。</summary>
        public string Text
        {
            get
            {
                return this.text;
            }
        }

        /// <summary>光标位置（UTF-16 字符索引）。</summary>
        public int CaretIndex
        {
            get
            {
                return this.caretIndex;
            }
        }

        /// <summary>选区锚点。</summary>
        public int SelectionAnchor
        {
            get
            {
                return this.selectionAnchor;
            }
        }

        /// <summary>选区起点（较小索引）。</summary>
        public int SelectionStart
        {
            get
            {
                return this.caretIndex < this.selectionAnchor ? this.caretIndex : this.selectionAnchor;
            }
        }

        /// <summary>选区终点（较大索引）。</summary>
        public int SelectionEnd
        {
            get
            {
                return this.caretIndex > this.selectionAnchor ? this.caretIndex : this.selectionAnchor;
            }
        }

        /// <summary>是否存在非空选区。</summary>
        public bool HasSelection
        {
            get
            {
                return this.caretIndex != this.selectionAnchor;
            }
        }

        /// <summary>当前选中的文本；没有选区时为空串。</summary>
        public string SelectedText
        {
            get
            {
                int start = this.SelectionStart;
                int length = this.SelectionEnd - start;
                if (length <= 0)
                {
                    return string.Empty;
                }

                return this.text.Substring(start, length);
            }
        }

        /// <summary>文本框内部水平滚动偏移（由控件更新）。</summary>
        public float ScrollX
        {
            get
            {
                return this.scrollX;
            }

            set
            {
                if (float.IsFinite(value) == false || value < 0.0f)
                {
                    throw new ArgumentOutOfRangeException(nameof(this.ScrollX), value, "水平滚动必须是非负有限值。");
                }

                this.scrollX = value;
            }
        }

        /// <summary>替换全部文本，并把光标移到末尾。</summary>
        /// <param name="value">新文本，不能为 null。</param>
        public void SetText(string value)
        {
            if (value == null)
            {
                throw new ArgumentNullException(nameof(value));
            }

            this.text = value;
            this.caretIndex = value.Length;
            this.selectionAnchor = this.caretIndex;
            this.scrollX = 0.0f;
        }

        /// <summary>选中全部文本。</summary>
        public void SelectAll()
        {
            this.selectionAnchor = 0;
            this.caretIndex = this.text.Length;
        }

        /// <summary>设置光标位置，可选择扩展选区。</summary>
        /// <param name="index">字符索引。</param>
        /// <param name="extendSelection">true 时保留锚点以扩展选区。</param>
        public void SetCaret(int index, bool extendSelection)
        {
            int clamped = Clamp(index);
            this.caretIndex = clamped;
            if (extendSelection == false)
            {
                this.selectionAnchor = clamped;
            }

            if (this.scrollX < 0.0f)
            {
                this.scrollX = 0.0f;
            }
        }

        /// <summary>按字符数移动光标，可选择扩展选区。</summary>
        /// <param name="delta">移动量，负数向左。</param>
        /// <param name="extendSelection">是否扩展选区。</param>
        public void MoveCaret(int delta, bool extendSelection)
        {
            this.SetCaret(this.caretIndex + delta, extendSelection);
        }

        /// <summary>用新文本替换选区；没有选区时插入到光标处。</summary>
        /// <param name="replacement">替换文本，不能为 null。</param>
        public void ReplaceSelection(string replacement)
        {
            if (replacement == null)
            {
                throw new ArgumentNullException(nameof(replacement));
            }

            int start = this.SelectionStart;
            int end = this.SelectionEnd;
            this.text = this.text.Substring(0, start) + replacement + this.text.Substring(end);
            this.caretIndex = start + replacement.Length;
            this.selectionAnchor = this.caretIndex;
        }

        /// <summary>删除选区；没有选区时删除光标前一个字符。</summary>
        public void Backspace()
        {
            if (this.HasSelection)
            {
                this.ReplaceSelection(string.Empty);
                return;
            }

            if (this.caretIndex > 0)
            {
                this.text = this.text.Remove(this.caretIndex - 1, 1);
                this.caretIndex = this.caretIndex - 1;
                this.selectionAnchor = this.caretIndex;
            }
        }

        /// <summary>删除选区；没有选区时删除光标后一个字符。</summary>
        public void DeleteForward()
        {
            if (this.HasSelection)
            {
                this.ReplaceSelection(string.Empty);
                return;
            }

            if (this.caretIndex < this.text.Length)
            {
                this.text = this.text.Remove(this.caretIndex, 1);
            }
        }

        /// <summary>把索引钳制到文本范围。</summary>
        /// <param name="index">索引。</param>
        /// <returns>合法索引。</returns>
        private int Clamp(int index)
        {
            if (index < 0)
            {
                return 0;
            }

            if (index > this.text.Length)
            {
                return this.text.Length;
            }

            return index;
        }
    }
}
