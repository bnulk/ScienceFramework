using ScienceFramework.Core;

namespace ScienceFramework.Samples.ScienceAtlas
{
    /// <summary>属性面板中的一行只读文本。</summary>
    internal sealed class AtlasInspectorLine
    {
        private readonly string text;
        private readonly Color color;
        private readonly float indent;
        private readonly float height;

        /// <summary>创建面板行。</summary>
        internal AtlasInspectorLine(string text, Color color, float indent, float height)
        {
            if (text == null)
            {
                throw new System.ArgumentNullException(nameof(text));
            }

            this.text = text;
            this.color = color;
            this.indent = indent;
            this.height = height;
        }

        /// <summary>行文本。</summary>
        internal string Text
        {
            get
            {
                return this.text;
            }
        }

        /// <summary>文字颜色。</summary>
        internal Color Color
        {
            get
            {
                return this.color;
            }
        }

        /// <summary>左侧缩进。</summary>
        internal float Indent
        {
            get
            {
                return this.indent;
            }
        }

        /// <summary>行高。</summary>
        internal float Height
        {
            get
            {
                return this.height;
            }
        }
    }
}
