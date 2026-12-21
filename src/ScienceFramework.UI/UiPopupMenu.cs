using System;
using System.Collections.Generic;
using System.Numerics;
using ScienceFramework.Core;
using ScienceFramework.Graphics;

namespace ScienceFramework.UI
{
    /// <summary>
    /// 立即模式弹出菜单。菜单打开时先绘制透明遮罩接收外部点击，再以更高 z 层绘制菜单项。
    /// 应用必须持有 <see cref="PopupMenuState"/>，并在场景控件之后调用本类。
    /// </summary>
    public static class UiPopupMenu
    {
        /// <summary>绘制菜单并返回本帧被选择的项目下标。</summary>
        /// <param name="ui">UI 上下文。</param>
        /// <param name="canvas">画布。</param>
        /// <param name="state">跨帧菜单状态。</param>
        /// <param name="items">菜单项；下标与返回值一致。</param>
        /// <param name="font">字体。</param>
        /// <returns>被选择的项目下标；没有选择时为 -1。</returns>
        /// <exception cref="ArgumentNullException">任一引用参数为 null 时抛出。</exception>
        public static int Draw(
            UiContext ui,
            Canvas canvas,
            PopupMenuState state,
            IReadOnlyList<PopupMenuItem> items,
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

            if (font == null)
            {
                throw new ArgumentNullException(nameof(font));
            }

            if (state.IsOpen == false)
            {
                return -1;
            }

            if (items.Count == 0)
            {
                state.Close();
                return -1;
            }

            RectF viewport = ui.CurrentClip;
            float padding = ui.Theme.Metrics.PanelPaddingX;
            float rowHeight = MathF.Max(ui.Theme.Metrics.RowHeight, font.MeasureText("Ag").Y + ui.Theme.Metrics.ControlPaddingY * 2.0f);
            float menuWidth = MathF.Min(state.Width, viewport.Width);
            if (menuWidth <= 0.0f)
            {
                state.Close();
                return -1;
            }

            float desiredX = state.Position.X;
            float desiredY = state.Position.Y;
            float maximumX = viewport.Right - menuWidth;
            float maximumY = viewport.Bottom - (items.Count * rowHeight + padding * 2.0f);
            if (desiredX > maximumX)
            {
                desiredX = maximumX;
            }

            if (desiredY > maximumY)
            {
                desiredY = maximumY;
            }

            if (desiredX < viewport.X)
            {
                desiredX = viewport.X;
            }

            if (desiredY < viewport.Y)
            {
                desiredY = viewport.Y;
            }

            state.SetHighlightedIndex(state.HighlightedIndex, items.Count);
            int selectedIndex = -1;
            bool closeRequested = false;

            ui.PushId(state.Id);
            try
            {
                ui.PushZ(state.Z);
                try
                {
                    ui.PushId("backdrop");
                    UiInteraction backdrop = ui.Interact(viewport, false);
                    ui.PopId();
                    if (backdrop.WasClicked)
                    {
                        closeRequested = true;
                    }
                }
                finally
                {
                    ui.PopZ();
                }

                if (ui.Input.HasKeyboardFocus)
                {
                    if (ui.Input.WasKeyPressed(KeyCode.Escape))
                    {
                        closeRequested = true;
                    }
                    else
                    {
                        if (ui.Input.WasKeyPressed(KeyCode.Down))
                        {
                            state.MoveHighlight(1, items);
                        }
                        else if (ui.Input.WasKeyPressed(KeyCode.Up))
                        {
                            state.MoveHighlight(-1, items);
                        }

                        if (ui.Input.WasKeyPressed(KeyCode.Enter))
                        {
                            int highlightedIndex = state.HighlightedIndex;
                            if (highlightedIndex >= 0 && items[highlightedIndex].Enabled)
                            {
                                selectedIndex = highlightedIndex;
                            }
                        }
                    }
                }

                float menuHeight = items.Count * rowHeight + padding * 2.0f;
                RectF menuBounds = new RectF(desiredX, desiredY, menuWidth, menuHeight);
                ui.PushZ(state.Z + 1.0f);
                try
                {
                    ui.PushClip(menuBounds);
                    try
                    {
                        UiControlDrawing.DrawFrame(
                            canvas,
                            ui,
                            menuBounds,
                            ui.Theme.Palette.PanelBackground,
                            ui.Theme.Palette.Border);

                        if (selectedIndex < 0 && closeRequested == false)
                        {
                            for (int index = 0; index < items.Count; index++)
                            {
                                PopupMenuItem item = items[index];
                                float rowY = menuBounds.Y + padding + index * rowHeight;
                                RectF rowBounds = new RectF(menuBounds.X, rowY, menuBounds.Width, rowHeight);
                                ui.PushId(item.Id);
                                UiInteraction interaction = ui.Interact(rowBounds, item.Enabled);
                                ui.PopId();

                                if (interaction.IsHot && item.Enabled)
                                {
                                    state.SetHighlightedIndex(index, items.Count);
                                }

                                bool highlighted = state.HighlightedIndex == index;
                                Color fill = ui.Theme.Palette.PanelBackground;
                                if (highlighted && item.Enabled)
                                {
                                    fill = ui.Theme.Palette.ControlHovered;
                                }

                                if (interaction.IsActive && item.Enabled)
                                {
                                    fill = ui.Theme.Palette.ControlActive;
                                }

                                canvas.FillRectangle(rowBounds, fill);
                                Color textColor = item.Enabled ? ui.Theme.Palette.Text : ui.Theme.Palette.Disabled;
                                Vector2 textSize = font.MeasureText(item.Label);
                                Vector2 textPosition = new Vector2(
                                    rowBounds.X + ui.Theme.Metrics.ControlPaddingX,
                                    rowBounds.Y + (rowBounds.Height - textSize.Y) * 0.5f);
                                canvas.DrawText(item.Label, textPosition, font, textColor);

                                if (interaction.WasClicked || interaction.WasActivated)
                                {
                                    if (item.Enabled)
                                    {
                                        selectedIndex = index;
                                    }
                                }
                            }
                        }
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
            }
            finally
            {
                ui.PopId();
            }

            if (selectedIndex >= 0 || closeRequested)
            {
                state.Close();
            }

            return selectedIndex;
        }
    }
}
