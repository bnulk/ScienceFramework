using System;
using System.Numerics;
using ScienceFramework.Core;
using ScienceFramework.Graphics;

namespace ScienceFramework.UI
{
    /// <summary>带滚轮和垂直滚动条的单区域 ScrollView。</summary>
    public static class UiScrollView
    {
        /// <summary>开始 ScrollView，推入裁剪并返回内容坐标。</summary>
        /// <param name="ui">UI 上下文。</param>
        /// <param name="canvas">画布。</param>
        /// <param name="bounds">可见边界。</param>
        /// <param name="state">滚动状态。</param>
        /// <param name="contentHeight">内容总高度。</param>
        /// <returns>必须调用 End 的作用域。</returns>
        public static UiScrollViewScope Begin(
            UiContext ui,
            Canvas canvas,
            RectF bounds,
            ScrollViewState state,
            float contentHeight)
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

            if (contentHeight < 0.0f)
            {
                throw new ArgumentOutOfRangeException(nameof(contentHeight), contentHeight, "内容高度不能为负数。");
            }

            UiInteraction interaction = ui.Interact(bounds, true);
            if (interaction.IsHot && ui.Input.WheelDelta != 0.0f)
            {
                state.OffsetY = state.OffsetY - ui.Input.WheelDelta * 32.0f;
            }

            if (interaction.IsFocused && ui.Input.HasKeyboardFocus)
            {
                float lineStep = ui.Theme.Metrics.RowHeight;
                float pageStep = bounds.Height * 0.9f;
                if (ui.Input.WasKeyPressed(KeyCode.Up))
                {
                    state.OffsetY = state.OffsetY - lineStep;
                }
                else if (ui.Input.WasKeyPressed(KeyCode.Down))
                {
                    state.OffsetY = state.OffsetY + lineStep;
                }
                else if (ui.Input.WasKeyPressed(KeyCode.PageUp))
                {
                    state.OffsetY = state.OffsetY - pageStep;
                }
                else if (ui.Input.WasKeyPressed(KeyCode.PageDown))
                {
                    state.OffsetY = state.OffsetY + pageStep;
                }
                else if (ui.Input.WasKeyPressed(KeyCode.Home))
                {
                    state.OffsetY = 0.0f;
                }
                else if (ui.Input.WasKeyPressed(KeyCode.End))
                {
                    state.OffsetY = contentHeight;
                }
            }

            state.Clamp(contentHeight, bounds.Height);
            canvas.FillRectangle(bounds, ui.Theme.Palette.PanelBackground);
            canvas.DrawRectangle(bounds, ui.Theme.Metrics.BorderThickness, ui.Theme.Palette.Border);
            canvas.PushClip(bounds);

            if (contentHeight > bounds.Height)
            {
                float trackWidth = 6.0f;
                RectF track = new RectF(bounds.Right - trackWidth - 2.0f, bounds.Y + 2.0f, trackWidth, MathF.Max(0.0f, bounds.Height - 4.0f));
                float thumbHeight = MathF.Max(16.0f, track.Height * bounds.Height / contentHeight);
                float maximum = MathF.Max(1.0f, contentHeight - bounds.Height);
                float thumbY = track.Y + (track.Height - thumbHeight) * (state.OffsetY / maximum);
                canvas.FillRectangle(track, ui.Theme.Palette.ControlBackground);
                canvas.FillRectangle(new RectF(track.X, thumbY, track.Width, thumbHeight), ui.Theme.Palette.ControlActive);
            }

            Vector2 origin = new Vector2(bounds.X, bounds.Y - state.OffsetY);
            return new UiScrollViewScope(canvas, bounds, origin, state.OffsetY);
        }
    }
}
