using System;
using System.Collections.Generic;
using ScienceFramework.Core;
using ScienceFramework.Graphics;

namespace ScienceFramework.UI
{
    /// <summary>只绘制可见行的虚拟化 ListView。</summary>
    public static class UiListView
    {
        /// <summary>绘制列表并处理滚动与选择。</summary>
        /// <typeparam name="T">行数据类型。</typeparam>
        /// <param name="ui">UI 上下文。</param>
        /// <param name="canvas">画布。</param>
        /// <param name="bounds">列表边界。</param>
        /// <param name="state">滚动和选择状态。</param>
        /// <param name="items">全部行数据。</param>
        /// <param name="itemHeight">每行高度。</param>
        /// <param name="renderer">行渲染器。</param>
        /// <param name="font">字体。</param>
        public static void Draw<T>(
            UiContext ui,
            Canvas canvas,
            RectF bounds,
            ListViewState state,
            IReadOnlyList<T> items,
            float itemHeight,
            IListViewItemRenderer<T> renderer,
            IFont font)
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

            if (items == null)
            {
                throw new ArgumentNullException(nameof(items));
            }

            if (renderer == null)
            {
                throw new ArgumentNullException(nameof(renderer));
            }

            if (font == null)
            {
                throw new ArgumentNullException(nameof(font));
            }

            if (float.IsFinite(itemHeight) == false || itemHeight <= 0.0f)
            {
                throw new ArgumentOutOfRangeException(nameof(itemHeight), itemHeight, "行高必须是正有限值。");
            }

            float contentHeight = items.Count * itemHeight;
            ui.PushId("viewport");
            UiInteraction viewportInteraction = ui.Interact(bounds, false);
            ui.PopId();
            if (viewportInteraction.IsHot && ui.Input.WheelDelta != 0.0f)
            {
                state.SetOffsetY(state.OffsetY - ui.Input.WheelDelta * 32.0f, contentHeight, bounds.Height);
            }

            state.SetOffsetY(state.OffsetY, contentHeight, bounds.Height);
            canvas.FillRectangle(bounds, ui.Theme.Palette.PanelBackground);
            canvas.DrawRectangle(bounds, ui.Theme.Metrics.BorderThickness, ui.Theme.Palette.Border);

            int firstVisible = (int)MathF.Floor(state.OffsetY / itemHeight);
            int visibleCount = (int)MathF.Ceiling(bounds.Height / itemHeight) + 1;
            int lastExclusive = firstVisible + visibleCount;
            if (lastExclusive > items.Count)
            {
                lastExclusive = items.Count;
            }

            ui.PushClip(bounds);
            try
            {
                for (int index = firstVisible; index < lastExclusive; index++)
                {
                    float rowY = bounds.Y + index * itemHeight - state.OffsetY;
                    RectF rowBounds = new RectF(bounds.X, rowY, bounds.Width, itemHeight);
                    string key = renderer.GetKey(items[index]);
                    ui.PushId(key);
                    UiInteraction interaction = ui.Interact(rowBounds, true);
                    ui.PopId();
                    if (interaction.WasClicked || interaction.WasActivated)
                    {
                        state.Select(key);
                    }

                    bool selected = string.Equals(state.SelectedKey, key, StringComparison.Ordinal);
                    renderer.Draw(ui, canvas, rowBounds, index, items[index], selected, font);
                }
            }
            finally
            {
                ui.PopClip();
            }

            DrawScrollBar(ui, canvas, bounds, state.OffsetY, contentHeight);
        }

        /// <summary>绘制垂直滚动条。</summary>
        private static void DrawScrollBar(UiContext ui, Canvas canvas, RectF bounds, float offsetY, float contentHeight)
        {
            if (contentHeight <= bounds.Height)
            {
                return;
            }

            float width = 6.0f;
            RectF track = new RectF(bounds.Right - width - 2.0f, bounds.Y + 2.0f, width, MathF.Max(0.0f, bounds.Height - 4.0f));
            float thumbHeight = MathF.Max(16.0f, track.Height * bounds.Height / contentHeight);
            float maximum = MathF.Max(1.0f, contentHeight - bounds.Height);
            float thumbY = track.Y + (track.Height - thumbHeight) * (offsetY / maximum);
            canvas.FillRectangle(track, ui.Theme.Palette.ControlBackground);
            canvas.FillRectangle(new RectF(track.X, thumbY, track.Width, thumbHeight), ui.Theme.Palette.ControlActive);
        }
    }
}
