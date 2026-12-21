using System;
using ScienceFramework.Core;
using ScienceFramework.Graphics;

namespace ScienceFramework.UI
{
    /// <summary>立即模式按钮。</summary>
    public static class UiButton
    {
        /// <summary>绘制按钮并返回本帧是否点击或键盘激活。</summary>
        /// <param name="ui">UI 上下文。</param>
        /// <param name="canvas">画布。</param>
        /// <param name="bounds">按钮边界。</param>
        /// <param name="text">按钮文字。</param>
        /// <param name="font">字体。</param>
        /// <returns>完成点击或激活时为 true。</returns>
        public static bool Draw(UiContext ui, Canvas canvas, RectF bounds, string text, IFont font)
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
            Color fill = ui.Theme.Palette.ControlBackground;
            if (state.IsActive)
            {
                fill = ui.Theme.Palette.ControlActive;
            }
            else if (state.IsHot)
            {
                fill = ui.Theme.Palette.ControlHovered;
            }

            Color border = state.IsFocused ? ui.Theme.Palette.Focus : ui.Theme.Palette.Border;
            UiControlDrawing.DrawFrame(canvas, ui, bounds, fill, border);
            UiControlDrawing.DrawCenteredText(canvas, bounds, text, font, ui.Theme.Palette.Text);
            return state.WasClicked || state.WasActivated;
        }
    }
}
