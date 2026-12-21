using System;
using System.Numerics;
using ScienceFramework.Core;
using ScienceFramework.Graphics;

namespace ScienceFramework.UI
{
    /// <summary>
    /// 可拖动分隔条。
    /// <para>
    /// <see cref="UiAxis.Vertical"/> 表示竖直分隔条，左右排列面板；
    /// <see cref="UiAxis.Horizontal"/> 表示水平分隔条，上下排列面板。
    /// 拖动值保存在调用方提供的 <see cref="SplitterState"/> 中。
    /// </para>
    /// </summary>
    public static class UiSplitter
    {
        /// <summary>绘制分隔条并返回两个面板布局。</summary>
        /// <param name="ui">UI 上下文。</param>
        /// <param name="canvas">画布。</param>
        /// <param name="bounds">分隔区域总边界。</param>
        /// <param name="state">归一化分隔位置。</param>
        /// <param name="axis">分隔方向。</param>
        /// <param name="thickness">分隔条厚度。</param>
        /// <returns>两个面板与分隔条矩形。</returns>
        /// <exception cref="ArgumentNullException">任一引用参数为 null 时抛出。</exception>
        /// <exception cref="ArgumentOutOfRangeException">尺寸非法时抛出。</exception>
        public static SplitterLayout Draw(
            UiContext ui,
            Canvas canvas,
            RectF bounds,
            SplitterState state,
            UiAxis axis,
            float thickness)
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

            if (bounds.Width <= 0.0f || bounds.Height <= 0.0f)
            {
                throw new ArgumentOutOfRangeException(nameof(bounds), bounds, "分隔区域宽高必须大于 0。");
            }

            if (float.IsFinite(thickness) == false || thickness <= 0.0f)
            {
                throw new ArgumentOutOfRangeException(nameof(thickness), thickness, "分隔条厚度必须是正有限值。");
            }

            if (axis != UiAxis.Vertical && axis != UiAxis.Horizontal)
            {
                throw new ArgumentOutOfRangeException(nameof(axis), axis, "未知分隔方向。");
            }

            SplitterLayout initialLayout = CalculateLayout(bounds, state.Ratio, axis, thickness);
            UiInteraction interaction = ui.Interact(initialLayout.Divider, true);
            if (interaction.IsActive && ui.Input.IsMouseButtonDown(MouseButton.Left))
            {
                float extent = axis == UiAxis.Vertical ? bounds.Width : bounds.Height;
                float delta = axis == UiAxis.Vertical ? ui.Input.MouseDelta.X : ui.Input.MouseDelta.Y;
                state.SetRatio(state.Ratio + delta / extent);
            }

            if (interaction.IsFocused && ui.Input.HasKeyboardFocus)
            {
                float keyboardStep = 0.02f;
                if (axis == UiAxis.Vertical)
                {
                    if (ui.Input.WasKeyPressed(KeyCode.Left))
                    {
                        state.SetRatio(state.Ratio - keyboardStep);
                    }
                    else if (ui.Input.WasKeyPressed(KeyCode.Right))
                    {
                        state.SetRatio(state.Ratio + keyboardStep);
                    }
                }
                else
                {
                    if (ui.Input.WasKeyPressed(KeyCode.Up))
                    {
                        state.SetRatio(state.Ratio - keyboardStep);
                    }
                    else if (ui.Input.WasKeyPressed(KeyCode.Down))
                    {
                        state.SetRatio(state.Ratio + keyboardStep);
                    }
                }

                if (ui.Input.WasKeyPressed(KeyCode.Home))
                {
                    state.SetRatio(state.MinimumRatio);
                }
                else if (ui.Input.WasKeyPressed(KeyCode.End))
                {
                    state.SetRatio(state.MaximumRatio);
                }
            }

            SplitterLayout layout = CalculateLayout(bounds, state.Ratio, axis, thickness);
            Color fill = ui.Theme.Palette.ControlBackground;
            if (interaction.IsActive)
            {
                fill = ui.Theme.Palette.ControlActive;
            }
            else if (interaction.IsHot)
            {
                fill = ui.Theme.Palette.ControlHovered;
            }

            canvas.FillRectangle(layout.Divider, fill);
            canvas.DrawRectangle(layout.Divider, ui.Theme.Metrics.BorderThickness, ui.Theme.Palette.Border);
            DrawGrip(ui, canvas, layout.Divider, axis);
            return layout;
        }

        /// <summary>按归一化位置计算面板和分隔条。</summary>
        private static SplitterLayout CalculateLayout(RectF bounds, float ratio, UiAxis axis, float thickness)
        {
            float safeThickness = MathF.Min(thickness, MathF.Min(bounds.Width, bounds.Height));
            float half = safeThickness * 0.5f;
            if (axis == UiAxis.Vertical)
            {
                float span = MathF.Max(0.0f, bounds.Width - safeThickness);
                float dividerX = bounds.X + half + span * ratio;
                float firstWidth = MathF.Max(0.0f, dividerX - half - bounds.X);
                float secondX = dividerX + half;
                float secondWidth = MathF.Max(0.0f, bounds.Right - secondX);
                RectF divider = new RectF(dividerX - half, bounds.Y, safeThickness, bounds.Height);
                RectF first = new RectF(bounds.X, bounds.Y, firstWidth, bounds.Height);
                RectF second = new RectF(secondX, bounds.Y, secondWidth, bounds.Height);
                return new SplitterLayout(first, second, divider);
            }

            float verticalSpan = MathF.Max(0.0f, bounds.Height - safeThickness);
            float dividerY = bounds.Y + half + verticalSpan * ratio;
            float firstHeight = MathF.Max(0.0f, dividerY - half - bounds.Y);
            float secondY = dividerY + half;
            float secondHeight = MathF.Max(0.0f, bounds.Bottom - secondY);
            RectF horizontalDivider = new RectF(bounds.X, dividerY - half, bounds.Width, safeThickness);
            RectF top = new RectF(bounds.X, bounds.Y, bounds.Width, firstHeight);
            RectF bottom = new RectF(bounds.X, secondY, bounds.Width, secondHeight);
            return new SplitterLayout(top, bottom, horizontalDivider);
        }

        /// <summary>在分隔条中央绘制三个短握把点。</summary>
        private static void DrawGrip(UiContext ui, Canvas canvas, RectF divider, UiAxis axis)
        {
            Color color = ui.Theme.Palette.MutedText;
            float centerX = divider.X + divider.Width * 0.5f;
            float centerY = divider.Y + divider.Height * 0.5f;
            if (axis == UiAxis.Vertical)
            {
                for (int index = -1; index <= 1; index++)
                {
                    float y = centerY + index * 5.0f;
                    canvas.DrawLine(
                        new Vector2(divider.X + 2.0f, y),
                        new Vector2(divider.Right - 2.0f, y),
                        1.0f,
                        color);
                }

                return;
            }

            for (int index = -1; index <= 1; index++)
            {
                float x = centerX + index * 5.0f;
                canvas.DrawLine(
                    new Vector2(x, divider.Y + 2.0f),
                    new Vector2(x, divider.Bottom - 2.0f),
                    1.0f,
                    color);
            }
        }
    }
}
