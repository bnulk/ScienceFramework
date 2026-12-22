using System;
using System.Collections.Generic;
using System.Text;
using ScienceFramework.Core;

namespace ScienceFramework.Samples.ScienceAtlas
{
    /// <summary>
    /// 只读属性面板的简单换行工具。
    /// <para>
    /// 这里按实际字体宽度逐字符测量，支持中英文混排。它不是完整排版引擎，
    /// 只服务于当前面板，不引入额外布局依赖。
    /// </para>
    /// </summary>
    internal static class AtlasTextLayout
    {
        /// <summary>追加重叠换行后的文本行。</summary>
        internal static void AppendWrapped(
            List<AtlasInspectorLine> lines,
            string text,
            Color color,
            float indent,
            float maxWidth,
            float lineHeight,
            IFont font)
        {
            if (lines == null)
            {
                throw new ArgumentNullException(nameof(lines));
            }

            if (text == null)
            {
                throw new ArgumentNullException(nameof(text));
            }

            if (font == null)
            {
                throw new ArgumentNullException(nameof(font));
            }

            if (maxWidth <= 0.0f)
            {
                return;
            }

            StringBuilder current = new StringBuilder();
            float width = 0.0f;
            for (int index = 0; index < text.Length; index++)
            {
                char character = text[index];
                if (character == '\r')
                {
                    continue;
                }

                if (character == '\n')
                {
                    Flush(lines, current, color, indent, lineHeight);
                    width = 0.0f;
                    continue;
                }

                string glyph = character.ToString();
                float glyphWidth = font.MeasureText(glyph).X;
                if (current.Length > 0 && width + glyphWidth > maxWidth)
                {
                    Flush(lines, current, color, indent, lineHeight);
                    width = 0.0f;
                }

                current.Append(character);
                width = width + glyphWidth;
            }

            Flush(lines, current, color, indent, lineHeight);
        }

        /// <summary>提交当前行并清空缓冲区。</summary>
        private static void Flush(
            List<AtlasInspectorLine> lines,
            StringBuilder current,
            Color color,
            float indent,
            float lineHeight)
        {
            if (current.Length == 0)
            {
                return;
            }

            lines.Add(new AtlasInspectorLine(current.ToString(), color, indent, lineHeight));
            current.Clear();
        }
    }
}
