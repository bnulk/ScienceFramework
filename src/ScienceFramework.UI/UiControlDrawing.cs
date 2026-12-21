using System.Numerics;
using ScienceFramework.Core;
using ScienceFramework.Graphics;

namespace ScienceFramework.UI
{
    /// <summary>基础控件共用的矩形与文字绘制助手。</summary>
    internal static class UiControlDrawing
    {
        /// <summary>绘制填充背景和边框。</summary>
        /// <param name="canvas">画布。</param>
        /// <param name="ui">UI 上下文。</param>
        /// <param name="bounds">控件边界。</param>
        /// <param name="fill">填充色。</param>
        /// <param name="border">边框色。</param>
        public static void DrawFrame(Canvas canvas, UiContext ui, RectF bounds, Color fill, Color border)
        {
            canvas.FillRectangle(bounds, fill);
            float thickness = ui.Theme.Metrics.BorderThickness;
            if (thickness > 0.0f)
            {
                canvas.DrawRectangle(bounds, thickness, border);
            }
        }

        /// <summary>在控件内水平居中绘制单行文本。</summary>
        /// <param name="canvas">画布。</param>
        /// <param name="bounds">控件边界。</param>
        /// <param name="text">文本。</param>
        /// <param name="font">字体。</param>
        /// <param name="color">文字颜色。</param>
        public static void DrawCenteredText(Canvas canvas, RectF bounds, string text, IFont font, Color color)
        {
            if (string.IsNullOrEmpty(text))
            {
                return;
            }

            Vector2 size = font.MeasureText(text);
            Vector2 position = new Vector2(
                bounds.X + (bounds.Width - size.X) * 0.5f,
                bounds.Y + (bounds.Height - size.Y) * 0.5f);
            canvas.DrawText(text, position, font, color);
        }
    }
}
