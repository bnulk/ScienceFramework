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
        /// <summary>绘制树并处理滚动、鼠标选择与键盘导航。</summary>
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
            UiInteraction viewportInteraction = ui.Interact(bounds, true);
            ui.PopId();
            if (viewportInteraction.IsHot && ui.Input.WheelDelta != 0.0f)
            {
                state.SetOffsetY(state.OffsetY - ui.Input.WheelDelta * 32.0f, contentHeight, bounds.Height);
            }

            if (viewportInteraction.IsFocused && ui.Input.HasKeyboardFocus)
            {
                ProcessKeyboard(ui, bounds, state, visibleRows, rowHeight, contentHeight);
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
                        UiInteraction interaction = ui.Interact(rowBounds, false);
                        bool expanded = state.IsExpanded(row.Id);
                        if (interaction.WasClicked)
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

        /// <summary>处理方向键、分页键和树的左/右展开语义。</summary>
        private static void ProcessKeyboard<T>(
            UiContext ui,
            RectF bounds,
            TreeViewState state,
            IReadOnlyList<TreeViewRow<T>> visibleRows,
            float rowHeight,
            float contentHeight)
        {
            if (visibleRows.Count == 0)
            {
                return;
            }

            int index = FindSelectedIndex(state, visibleRows);
            int page = Math.Max(1, (int)MathF.Floor(bounds.Height / rowHeight) - 1);
            if (ui.Input.WasKeyPressed(KeyCode.Down))
            {
                index = index < 0 ? 0 : index + 1;
            }
            else if (ui.Input.WasKeyPressed(KeyCode.Up))
            {
                index = index < 0 ? visibleRows.Count - 1 : index - 1;
            }
            else if (ui.Input.WasKeyPressed(KeyCode.PageDown))
            {
                index = index < 0 ? 0 : index + page;
            }
            else if (ui.Input.WasKeyPressed(KeyCode.PageUp))
            {
                index = index < 0 ? visibleRows.Count - 1 : index - page;
            }
            else if (ui.Input.WasKeyPressed(KeyCode.Home))
            {
                index = 0;
            }
            else if (ui.Input.WasKeyPressed(KeyCode.End))
            {
                index = visibleRows.Count - 1;
            }
            else if (ui.Input.WasKeyPressed(KeyCode.Left))
            {
                if (index >= 0)
                {
                    TreeViewRow<T> current = visibleRows[index];
                    if (current.HasChildren && state.IsExpanded(current.Id))
                    {
                        state.ToggleExpanded(current.Id);
                    }
                    else if (current.Depth > 0)
                    {
                        index = FindParentIndex(visibleRows, index, current.Depth);
                    }
                }

                if (index < 0)
                {
                    return;
                }
            }
            else if (ui.Input.WasKeyPressed(KeyCode.Right))
            {
                if (index < 0)
                {
                    index = 0;
                }
                else
                {
                    TreeViewRow<T> current = visibleRows[index];
                    if (current.HasChildren)
                    {
                        if (state.IsExpanded(current.Id) == false)
                        {
                            state.ToggleExpanded(current.Id);
                        }
                        else if (index + 1 < visibleRows.Count && visibleRows[index + 1].Depth > current.Depth)
                        {
                            index = index + 1;
                        }
                    }
                }
            }
            else
            {
                return;
            }

            if (index < 0)
            {
                index = 0;
            }
            else if (index >= visibleRows.Count)
            {
                index = visibleRows.Count - 1;
            }

            state.Select(visibleRows[index].Id);
            EnsureVisible(state, index, rowHeight, contentHeight, bounds.Height);
        }

        /// <summary>查找当前选中节点在可见行中的下标。</summary>
        private static int FindSelectedIndex<T>(TreeViewState state, IReadOnlyList<TreeViewRow<T>> visibleRows)
        {
            for (int index = 0; index < visibleRows.Count; index++)
            {
                if (string.Equals(visibleRows[index].Id, state.SelectedId, StringComparison.Ordinal))
                {
                    return index;
                }
            }

            return -1;
        }

        /// <summary>查找指定行的父节点可见行下标。</summary>
        private static int FindParentIndex<T>(IReadOnlyList<TreeViewRow<T>> visibleRows, int index, int depth)
        {
            for (int parentIndex = index - 1; parentIndex >= 0; parentIndex--)
            {
                if (visibleRows[parentIndex].Depth < depth)
                {
                    return parentIndex;
                }
            }

            return -1;
        }

        /// <summary>调整滚动偏移，使指定可见行完整进入视口。</summary>
        private static void EnsureVisible(TreeViewState state, int index, float rowHeight, float contentHeight, float viewportHeight)
        {
            float rowTop = index * rowHeight;
            float rowBottom = rowTop + rowHeight;
            float offset = state.OffsetY;
            if (rowTop < offset)
            {
                offset = rowTop;
            }
            else if (rowBottom > offset + viewportHeight)
            {
                offset = rowBottom - viewportHeight;
            }

            state.SetOffsetY(offset, contentHeight, viewportHeight);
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
