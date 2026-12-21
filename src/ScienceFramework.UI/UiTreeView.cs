using System;
using System.Collections.Generic;
using System.Numerics;
using ScienceFramework.Core;
using ScienceFramework.Graphics;

namespace ScienceFramework.UI
{
    /// <summary>只绘制传入可见行的虚拟化 TreeView。调用方负责按展开状态展平节点。</summary>
    public static class UiTreeView
    {
        /// <summary>绘制树并处理滚动、选择和展开箭头。</summary>
        /// <typeparam name="T">节点数据类型。</typeparam>
        /// <param name="ui">UI 上下文。</param>
        /// <param name="canvas">画布。</param>
        /// <param name="bounds">树边界。</param>
        /// <param name="state">滚动、选择和展开状态。</param>
        /// <param name="visibleRows">已展平的可见行。</param>
        /// <param name="rowHeight">行高。</param>
        /// <param name="renderer">行渲染器。</param>
        /// <param name="font">字体。</param>
        public static void Draw<T>(
            UiContext ui,
            Canvas canvas,
            RectF bounds,
            TreeViewState state,
            IReadOnlyList<TreeViewRow<T>> visibleRows,
            float rowHeight,
            ITreeViewItemRenderer<T> renderer,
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

            if (visibleRows == null)
            {
                throw new ArgumentNullException(nameof(visibleRows));
            }

            if (renderer == null)
            {
                throw new ArgumentNullException(nameof(renderer));
            }

            if (font == null)
            {
                throw new ArgumentNullException(nameof(font));
            }

            if (float.IsFinite(rowHeight) == false || rowHeight <= 0.0f)
            {
                throw new ArgumentOutOfRangeException(nameof(rowHeight), rowHeight, "行高必须是正有限值。");
            }

            float contentHeight = visibleRows.Count * rowHeight;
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

            int firstVisible = (int)MathF.Floor(state.OffsetY / rowHeight);
            int visibleCount = (int)MathF.Ceiling(bounds.Height / rowHeight) + 1;
            int lastExclusive = firstVisible + visibleCount;
            if (lastExclusive > visibleRows.Count)
            {
                lastExclusive = visibleRows.Count;
            }

            ui.PushClip(bounds);
            try
            {
                for (int index = firstVisible; index < lastExclusive; index++)
                {
                    TreeViewRow<T> row = visibleRows[index];
                    float rowY = bounds.Y + index * rowHeight - state.OffsetY;
                    RectF rowBounds = new RectF(bounds.X, rowY, bounds.Width, rowHeight);
                    ui.PushId(row.Id);
                    try
                    {
                        UiInteraction interaction = ui.Interact(rowBounds, true);
                        bool expanded = state.IsExpanded(row.Id);
                        if (interaction.WasClicked || interaction.WasActivated)
                        {
                            Vector2 mouse = ui.Input.MousePosition;
                            float arrowSize = MathF.Max(8.0f, MathF.Min(14.0f, rowBounds.Height - 8.0f));
                            float arrowX = rowBounds.X + ui.Theme.Metrics.ControlPaddingX + row.Depth * 16.0f;
                            float arrowY = rowBounds.Y + (rowBounds.Height - arrowSize) * 0.5f;
                            RectF arrowBounds = new RectF(arrowX, arrowY, arrowSize, arrowSize);
                            if (row.HasChildren && arrowBounds.Contains(mouse))
                            {
                                state.ToggleExpanded(row.Id);
                                expanded = state.IsExpanded(row.Id);
                            }
                            else
                            {
                                state.Select(row.Id);
                            }
                        }

                        bool selected = string.Equals(state.SelectedId, row.Id, StringComparison.Ordinal);
                        renderer.Draw(ui, canvas, rowBounds, row, selected, expanded, font);
                    }
                    finally
                    {
                        ui.PopId();
                    }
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
