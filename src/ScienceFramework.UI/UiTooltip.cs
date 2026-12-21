using System;
using System.Numerics;
using ScienceFramework.Core;
using ScienceFramework.Graphics;

namespace ScienceFramework.UI
{
    /// <summary>
    /// 延迟显示的简单单行提示。提示不参与命中，应在场景和普通控件之后绘制。
    /// 每个提示目标持有独立的 <see cref="TooltipState"/>。
    /// </summary>
    public static class UiTooltip
    {
        /// <summary>更新提示计时并在达到延迟后绘制。</summary>
        /// <param name="ui">UI 上下文。</param>
        /// <param name="canvas">画布。</param>
        /// <param name="anchor">提示目标的屏幕逻辑边界。</param>
        /// <param name="targetHovered">目标本帧是否被悬停。</param>
        /// <param name="state">目标的跨帧提示状态。</param>
        /// <param name="text">提示文字，不能为空。</param>
        /// <param name="font">字体。</param>
        /// <param name="deltaSeconds">本帧经过的秒数。</param>
        /// <param name="delaySeconds">显示前需要连续悬停的秒数。</param>
        /// <returns>本帧是否显示提示。</returns>
        /// <exception cref="ArgumentNullException">任一引用参数为 null 时抛出。</exception>
        /// <exception cref="ArgumentException"><paramref name="text"/> 为空时抛出。</exception>
        public static bool Draw(
            UiContext ui,
            Canvas canvas,
            RectF anchor,
            bool targetHovered,
            TooltipState state,
            string text,
            IFont font,
            float deltaSeconds,
            float delaySeconds)
        {
            if (ui == null)
            {
                throw new ArgumentNullException(nameof(ui));
            }

            if (canvas == null)
            {
                throw new ArgumentNullException(nameof(canvas));
            }

            if (state == null)
            {
                throw new ArgumentNullException(nameof(state));
            }

            if (font == null)
            {
                throw new ArgumentNullException(nameof(font));
            }

            if (string.IsNullOrWhiteSpace(text))
            {
                throw new ArgumentException("提示文字不能为空。", nameof(text));
            }

            if (state.Update(targetHovered, deltaSeconds, delaySeconds) == false)
            {
                return false;
            }

            RectF viewport = ui.CurrentClip;
            Vector2 textSize = font.MeasureText(text);
            float horizontalPadding = ui.Theme.Metrics.ControlPaddingX;
            float verticalPadding = ui.Theme.Metrics.ControlPaddingY;
            float desiredWidth = textSize.X + horizontalPadding * 2.0f;
            float width = MathF.Min(desiredWidth, viewport.Width);
            float height = MathF.Max(ui.Theme.Metrics.RowHeight, textSize.Y + verticalPadding * 2.0f);
            float x = anchor.X;
            float y = anchor.Bottom + 4.0f;
            if (y + height > viewport.Bottom)
            {
                y = anchor.Y - height - 4.0f;
            }

            if (x + width > viewport.Right)
            {
                x = viewport.Right - width;
            }

            if (x < viewport.X)
            {
                x = viewport.X;
            }

            if (y < viewport.Y)
            {
                y = viewport.Y;
            }

            RectF bounds = new RectF(x, y, width, height);
            ui.PushZ(5000.0f);
            try
            {
                ui.PushClip(bounds);
                try
                {
                    UiControlDrawing.DrawFrame(
                        canvas,
                        ui,
                        bounds,
                        ui.Theme.Palette.PanelBackground,
                        ui.Theme.Palette.Border);
                    Vector2 textPosition = new Vector2(
                        bounds.X + horizontalPadding,
                        bounds.Y + (bounds.Height - textSize.Y) * 0.5f);
                    canvas.DrawText(text, textPosition, font, ui.Theme.Palette.Text);
                }
                finally
                {
                    ui.PopClip();
                }
            }
            finally
            {
                ui.PopZ();
            }

            return true;
        }
    }
}
