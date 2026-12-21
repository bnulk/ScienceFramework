using System;
using System.Numerics;
using ScienceFramework.Core;
using ScienceFramework.Graphics;

namespace ScienceFramework.UI
{
    /// <summary>可拖动、可折叠的 Panel 外框。</summary>
    public static class UiPanel
    {
        /// <summary>绘制 Panel 并返回内容区。</summary>
        /// <param name="ui">UI 上下文。</param>
        /// <param name="canvas">画布。</param>
        /// <param name="state">Panel 状态。</param>
        /// <param name="title">标题。</param>
        /// <param name="font">字体。</param>
        /// <returns>内容区；折叠时高度为 0。</returns>
        public static RectF Draw(UiContext ui, Canvas canvas, PanelState state, string title, IFont font)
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

            float headerHeight = ui.Theme.Metrics.RowHeight;
            RectF header = new RectF(state.X, state.Y, state.Width, headerHeight);
            float foldSize = MathF.Min(headerHeight - 8.0f, 20.0f);
            RectF foldBounds = new RectF(header.Right - foldSize - 6.0f, header.Y + 4.0f, foldSize, foldSize);

            ui.PushId("header");
            UiInteraction headerState = ui.Interact(header, false);
            ui.PopId();
            ui.PushId("fold");
            UiInteraction foldState = ui.Interact(foldBounds, true);
            ui.PopId();

            if (headerState.IsActive && ui.Input.IsMouseButtonDown(MouseButton.Left))
            {
                state.MoveBy(ui.Input.MouseDelta);
            }

            if (foldState.WasClicked || foldState.WasActivated)
            {
                state.Collapsed = state.Collapsed == false;
            }

            float totalHeight = state.Collapsed ? headerHeight : state.Height;
            RectF total = new RectF(state.X, state.Y, state.Width, totalHeight);
            canvas.FillRectangle(total, ui.Theme.Palette.PanelBackground);
            canvas.FillRectangle(new RectF(total.X, total.Y, total.Width, headerHeight), ui.Theme.Palette.ControlBackground);
            canvas.DrawRectangle(total, ui.Theme.Metrics.BorderThickness, ui.Theme.Palette.Border);
            if (string.IsNullOrEmpty(title) == false)
            {
                canvas.DrawText(title, new Vector2(total.X + ui.Theme.Metrics.ControlPaddingX, total.Y + (headerHeight - font.MeasureText(title).Y) * 0.5f), font, ui.Theme.Palette.Text);
            }

            string foldGlyph = state.Collapsed ? "+" : "-";
            canvas.DrawText(foldGlyph, new Vector2(foldBounds.X + foldBounds.Width * 0.25f, foldBounds.Y + (foldBounds.Height - font.MeasureText(foldGlyph).Y) * 0.5f), font, ui.Theme.Palette.MutedText);

            if (state.Collapsed)
            {
                return new RectF(total.X, total.Y + headerHeight, total.Width, 0.0f);
            }

            RectF body = new RectF(total.X, total.Y + headerHeight, total.Width, total.Height - headerHeight);
            UiPadding padding = UiPadding.Symmetric(ui.Theme.Metrics.PanelPaddingX, ui.Theme.Metrics.PanelPaddingY);
            return padding.Apply(body);
        }
    }
}
