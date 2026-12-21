using System.Numerics;
using ScienceFramework.Core;
using ScienceFramework.Graphics;

namespace ScienceFramework.UI
{
    /// <summary>只读文本标签。</summary>
    public static class UiLabel
    {
        /// <summary>在边界左上角绘制单行标签。</summary>
        /// <param name="ui">UI 上下文。</param>
        /// <param name="canvas">画布。</param>
        /// <param name="bounds">标签边界。</param>
        /// <param name="text">文本。</param>
        /// <param name="font">字体。</param>
        public static void Draw(UiContext ui, Canvas canvas, RectF bounds, string text, IFont font)
        {
            if (ui == null)
            {
                throw new System.ArgumentNullException(nameof(ui));
            }

            if (canvas == null)
            {
                throw new System.ArgumentNullException(nameof(canvas));
            }

            if (font == null)
            {
                throw new System.ArgumentNullException(nameof(font));
            }

            if (string.IsNullOrEmpty(text))
            {
                return;
            }

            UiPadding padding = UiPadding.Symmetric(
                ui.Theme.Metrics.ControlPaddingX,
                ui.Theme.Metrics.ControlPaddingY);
            RectF content = padding.Apply(bounds);
            Vector2 size = font.MeasureText(text);
            canvas.DrawText(
                text,
                new Vector2(content.X, content.Y + (content.Height - size.Y) * 0.5f),
                font,
                ui.Theme.Palette.Text);
        }
    }
}
