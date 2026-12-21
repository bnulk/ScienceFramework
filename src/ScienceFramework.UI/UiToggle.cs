using System;
using System.Numerics;
using ScienceFramework.Core;
using ScienceFramework.Graphics;

namespace ScienceFramework.UI
{
    /// <summary>立即模式开关。</summary>
    public static class UiToggle
    {
        /// <summary>绘制开关并返回本帧切换后的值。</summary>
        /// <param name="ui">UI 上下文。</param>
        /// <param name="canvas">画布。</param>
        /// <param name="bounds">开关边界。</param>
        /// <param name="text">标签文字。</param>
        /// <param name="value">当前值。</param>
        /// <param name="font">字体。</param>
        /// <returns>切换后的值。</returns>
        public static bool Draw(UiContext ui, Canvas canvas, RectF bounds, string text, bool value, IFont font)
        {
            if (ui == null)
            {
                throw new ArgumentNullException(nameof(ui));
            }

            if (canvas == null)
            {
                throw new ArgumentNullException(nameof(canvas));
            }

            if (font == null)
            {
                throw new ArgumentNullException(nameof(font));
            }

            UiInteraction state = ui.Interact(bounds, true);
            Color fill = state.IsActive
                ? ui.Theme.Palette.ControlActive
                : (state.IsHot ? ui.Theme.Palette.ControlHovered : ui.Theme.Palette.ControlBackground);
            Color border = state.IsFocused ? ui.Theme.Palette.Focus : ui.Theme.Palette.Border;
            UiControlDrawing.DrawFrame(canvas, ui, bounds, fill, border);

            UiPadding padding = UiPadding.Symmetric(ui.Theme.Metrics.ControlPaddingX, ui.Theme.Metrics.ControlPaddingY);
            RectF content = padding.Apply(bounds);
            float boxSize = MathF.Min(content.Height, ui.Theme.Metrics.RowHeight * 0.55f);
            RectF box = new RectF(content.Right - boxSize, content.Y + (content.Height - boxSize) * 0.5f, boxSize, boxSize);
            canvas.DrawRectangle(box, ui.Theme.Metrics.BorderThickness, ui.Theme.Palette.Border);
            if (value)
            {
                RectF check = new RectF(box.X + box.Width * 0.25f, box.Y + box.Height * 0.25f, box.Width * 0.5f, box.Height * 0.5f);
                canvas.FillRectangle(check, ui.Theme.Palette.Focus);
            }

            RectF labelBounds = new RectF(content.X, content.Y, content.Width - boxSize - ui.Theme.Metrics.ItemSpacing, content.Height);
            if (string.IsNullOrEmpty(text) == false)
            {
                canvas.DrawText(text, new Vector2(labelBounds.X, labelBounds.Y + (labelBounds.Height - font.MeasureText(text).Y) * 0.5f), font, ui.Theme.Palette.Text);
            }

            if (state.WasClicked || state.WasActivated)
            {
                return value == false;
            }

            return value;
        }
    }
}
