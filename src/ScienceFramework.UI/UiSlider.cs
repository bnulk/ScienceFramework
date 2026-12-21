using System;
using System.Numerics;
using ScienceFramework.Core;
using ScienceFramework.Graphics;

namespace ScienceFramework.UI
{
    /// <summary>立即模式水平滑块。</summary>
    public static class UiSlider
    {
        /// <summary>绘制并更新滑块值；默认键盘步长为范围的 1%。</summary>
        /// <param name="ui">UI 上下文。</param>
        /// <param name="canvas">画布。</param>
        /// <param name="bounds">滑块边界。</param>
        /// <param name="value">当前值。</param>
        /// <param name="minimum">最小值。</param>
        /// <param name="maximum">最大值。</param>
        /// <param name="font">字体。</param>
        /// <returns>更新后的值。</returns>
        public static float Draw(UiContext ui, Canvas canvas, RectF bounds, float value, float minimum, float maximum, IFont font)
        {
            if (maximum <= minimum)
            {
                throw new ArgumentOutOfRangeException(nameof(maximum), maximum, "滑块最大值必须大于最小值。");
            }

            float keyboardStep = (maximum - minimum) * 0.01f;
            return Draw(ui, canvas, bounds, value, minimum, maximum, keyboardStep, font);
        }

        /// <summary>绘制并更新滑块值，同时允许方向键调整。</summary>
        /// <param name="ui">UI 上下文。</param>
        /// <param name="canvas">画布。</param>
        /// <param name="bounds">滑块边界。</param>
        /// <param name="value">当前值。</param>
        /// <param name="minimum">最小值。</param>
        /// <param name="maximum">最大值。</param>
        /// <param name="keyboardStep">方向键每次调整量，必须大于 0。</param>
        /// <param name="font">字体。</param>
        /// <returns>更新后的值。</returns>
        public static float Draw(
            UiContext ui,
            Canvas canvas,
            RectF bounds,
            float value,
            float minimum,
            float maximum,
            float keyboardStep,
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

            if (font == null)
            {
                throw new ArgumentNullException(nameof(font));
            }

            if (float.IsFinite(minimum) == false || float.IsFinite(maximum) == false || maximum <= minimum)
            {
                throw new ArgumentOutOfRangeException(nameof(maximum), maximum, "滑块范围必须有限且最大值大于最小值。");
            }

            if (float.IsFinite(keyboardStep) == false || keyboardStep <= 0.0f)
            {
                throw new ArgumentOutOfRangeException(nameof(keyboardStep), keyboardStep, "键盘步长必须是正有限值。");
            }

            if (float.IsFinite(value) == false)
            {
                throw new ArgumentOutOfRangeException(nameof(value), value, "滑块值必须是有限值。");
            }

            if (value < minimum)
            {
                value = minimum;
            }
            else if (value > maximum)
            {
                value = maximum;
            }

            UiInteraction state = ui.Interact(bounds, true);
            if (state.IsFocused && ui.Input.HasKeyboardFocus)
            {
                if (ui.Input.WasKeyPressed(KeyCode.Left) || ui.Input.WasKeyPressed(KeyCode.Down))
                {
                    value = value - keyboardStep;
                }
                else if (ui.Input.WasKeyPressed(KeyCode.Right) || ui.Input.WasKeyPressed(KeyCode.Up))
                {
                    value = value + keyboardStep;
                }
                else if (ui.Input.WasKeyPressed(KeyCode.PageDown))
                {
                    value = value - keyboardStep * 10.0f;
                }
                else if (ui.Input.WasKeyPressed(KeyCode.PageUp))
                {
                    value = value + keyboardStep * 10.0f;
                }
                else if (ui.Input.WasKeyPressed(KeyCode.Home))
                {
                    value = minimum;
                }
                else if (ui.Input.WasKeyPressed(KeyCode.End))
                {
                    value = maximum;
                }

                if (value < minimum)
                {
                    value = minimum;
                }
                else if (value > maximum)
                {
                    value = maximum;
                }
            }

            UiPadding padding = UiPadding.Symmetric(ui.Theme.Metrics.ControlPaddingX, ui.Theme.Metrics.ControlPaddingY);
            RectF content = padding.Apply(bounds);
            float thumbRadius = MathF.Min(content.Height * 0.45f, 8.0f);
            float trackLeft = content.X + thumbRadius;
            float trackRight = content.Right - thumbRadius;
            if (trackRight < trackLeft)
            {
                trackRight = trackLeft;
            }

            if (state.IsActive)
            {
                float parameter = (ui.Input.MousePosition.X - trackLeft) / MathF.Max(1.0f, trackRight - trackLeft);
                if (parameter < 0.0f)
                {
                    parameter = 0.0f;
                }
                else if (parameter > 1.0f)
                {
                    parameter = 1.0f;
                }

                value = minimum + (maximum - minimum) * parameter;
            }

            Color fill = state.IsActive
                ? ui.Theme.Palette.ControlActive
                : (state.IsHot ? ui.Theme.Palette.ControlHovered : ui.Theme.Palette.ControlBackground);
            canvas.FillRectangle(bounds, fill);
            float normalized = (value - minimum) / (maximum - minimum);
            float centerY = content.Y + content.Height * 0.5f;
            float thumbX = trackLeft + (trackRight - trackLeft) * normalized;
            canvas.DrawLine(new Vector2(trackLeft, centerY), new Vector2(trackRight, centerY), MathF.Max(1.0f, thumbRadius * 0.5f), ui.Theme.Palette.Border);
            canvas.DrawLine(new Vector2(trackLeft, centerY), new Vector2(thumbX, centerY), MathF.Max(1.0f, thumbRadius * 0.5f), ui.Theme.Palette.Focus);
            canvas.FillCircle(new Vector2(thumbX, centerY), thumbRadius, ui.Theme.Palette.Focus);

            Color border = state.IsFocused ? ui.Theme.Palette.Focus : ui.Theme.Palette.Border;
            canvas.DrawRectangle(bounds, ui.Theme.Metrics.BorderThickness, border);

            string display = value.ToString("F2", System.Globalization.CultureInfo.InvariantCulture);
            canvas.DrawText(display, new Vector2(content.X, content.Y), font, ui.Theme.Palette.MutedText);
            return value;
        }
    }
}
