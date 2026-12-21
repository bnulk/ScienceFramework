using System;
using System.Numerics;
using System.Text;
using ScienceFramework.Core;
using ScienceFramework.Graphics;

namespace ScienceFramework.UI
{
    /// <summary>
    /// 单行立即模式文本框：光标、选区、剪贴板、键盘编辑与 IME 预编辑显示。
    /// </summary>
    public static class UiTextBox
    {
        /// <summary>绘制并处理单行文本框。</summary>
        /// <param name="ui">UI 上下文。</param>
        /// <param name="canvas">画布。</param>
        /// <param name="bounds">文本框边界。</param>
        /// <param name="state">跨帧编辑状态。</param>
        /// <param name="font">字体。</param>
        /// <param name="placeholder">空文本占位提示。</param>
        /// <returns>本帧文本是否改变。</returns>
        public static bool Draw(
            UiContext ui,
            Canvas canvas,
            RectF bounds,
            TextBoxState state,
            IFont font,
            string placeholder)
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

            UiInteraction interaction = ui.Interact(bounds, true);
            UiPadding padding = UiPadding.Symmetric(
                ui.Theme.Metrics.ControlPaddingX,
                ui.Theme.Metrics.ControlPaddingY);
            RectF content = padding.Apply(bounds);
            bool changed = false;

            if (interaction.WasPressed)
            {
                int hit = HitTestCaret(ui.Input.MousePosition.X, content, state.ScrollX, state.Text, font);
                state.SetCaret(hit, false);
            }
            else if (interaction.IsActive && ui.Input.IsMouseButtonDown(MouseButton.Left))
            {
                int hit = HitTestCaret(ui.Input.MousePosition.X, content, state.ScrollX, state.Text, font);
                state.SetCaret(hit, true);
            }

            if (interaction.IsFocused)
            {
                changed = ProcessKeyboard(ui, state, font);
            }

            float caretAbsolute = MeasurePrefix(state.Text, state.CaretIndex, font);
            if (caretAbsolute > state.ScrollX + content.Width - 2.0f)
            {
                state.ScrollX = caretAbsolute - content.Width + 2.0f;
            }
            else if (caretAbsolute < state.ScrollX)
            {
                state.ScrollX = caretAbsolute;
            }

            Color fill = interaction.IsActive
                ? ui.Theme.Palette.ControlActive
                : (interaction.IsHot ? ui.Theme.Palette.ControlHovered : ui.Theme.Palette.ControlBackground);
            Color border = interaction.IsFocused ? ui.Theme.Palette.Focus : ui.Theme.Palette.Border;
            UiControlDrawing.DrawFrame(canvas, ui, bounds, fill, border);

            canvas.PushClip(content);
            try
            {
                string composition = interaction.IsFocused ? ui.TextInput.CompositionText : string.Empty;
                string displayText = BuildDisplayText(state, composition);
                float originX = content.X - state.ScrollX;
                float textHeight = font.MeasureText("Ag").Y;
                float textY = content.Y + (content.Height - textHeight) * 0.5f;

                if (state.HasSelection && composition.Length == 0)
                {
                    float startX = MeasurePrefix(state.Text, state.SelectionStart, font);
                    float endX = MeasurePrefix(state.Text, state.SelectionEnd, font);
                    RectF selectionRect = new RectF(
                        originX + startX,
                        textY,
                        MathF.Max(1.0f, endX - startX),
                        MathF.Max(textHeight, ui.Theme.Metrics.NormalLineHeight));
                    canvas.FillRectangle(selectionRect, ui.Theme.Palette.ControlActive);
                }

                if (displayText.Length > 0)
                {
                    canvas.DrawText(displayText, new Vector2(originX, textY), font, ui.Theme.Palette.Text);
                }
                else if (string.IsNullOrEmpty(placeholder) == false)
                {
                    canvas.DrawText(placeholder, new Vector2(originX, textY), font, ui.Theme.Palette.Placeholder);
                }

                if (composition.Length > 0)
                {
                    float compositionX = originX + MeasurePrefix(state.Text, state.SelectionStart, font);
                    float compositionWidth = font.MeasureText(composition).X;
                    canvas.DrawLine(
                        new Vector2(compositionX, textY + textHeight),
                        new Vector2(compositionX + compositionWidth, textY + textHeight),
                        1.0f,
                        ui.Theme.Palette.Focus);
                }

                if (interaction.IsFocused && composition.Length == 0)
                {
                    float caretX = originX + MeasurePrefix(state.Text, state.CaretIndex, font);
                    canvas.DrawLine(
                        new Vector2(caretX, textY),
                        new Vector2(caretX, textY + textHeight),
                        1.0f,
                        ui.Theme.Palette.Text);
                }
            }
            finally
            {
                canvas.PopClip();
            }

            return changed;
        }
        /// <summary>处理焦点文本框的键盘编辑与剪贴板操作。</summary>
        /// <param name="ui">UI 上下文。</param>
        /// <param name="state">编辑状态。</param>
        /// <param name="font">字体。</param>
        /// <returns>文本是否改变。</returns>
        private static bool ProcessKeyboard(UiContext ui, TextBoxState state, IFont font)
        {
            bool control = (ui.Input.Modifiers & KeyModifiers.Control) == KeyModifiers.Control;
            bool shift = (ui.Input.Modifiers & KeyModifiers.Shift) == KeyModifiers.Shift;
            bool changed = false;

            if (control && ui.Input.WasKeyPressed(KeyCode.A))
            {
                state.SelectAll();
            }

            if (control && ui.Input.WasKeyPressed(KeyCode.C))
            {
                if (state.HasSelection)
                {
                    ui.Clipboard.SetText(state.SelectedText);
                }
            }

            if (control && ui.Input.WasKeyPressed(KeyCode.X))
            {
                if (state.HasSelection)
                {
                    ui.Clipboard.SetText(state.SelectedText);
                    state.ReplaceSelection(string.Empty);
                    changed = true;
                }
            }

            if (control && ui.Input.WasKeyPressed(KeyCode.V))
            {
                string paste = ui.Clipboard.GetText();
                if (paste.Length > 0)
                {
                    state.ReplaceSelection(paste);
                    changed = true;
                }
            }

            if (ui.Input.WasKeyPressed(KeyCode.Backspace))
            {
                state.Backspace();
                changed = true;
            }

            if (ui.Input.WasKeyPressed(KeyCode.Delete))
            {
                state.DeleteForward();
                changed = true;
            }

            if (ui.Input.WasKeyPressed(KeyCode.Left))
            {
                state.MoveCaret(-1, shift);
            }

            if (ui.Input.WasKeyPressed(KeyCode.Right))
            {
                state.MoveCaret(1, shift);
            }

            if (ui.Input.WasKeyPressed(KeyCode.Home))
            {
                state.SetCaret(0, shift);
            }

            if (ui.Input.WasKeyPressed(KeyCode.End))
            {
                state.SetCaret(state.Text.Length, shift);
            }

            string committed = ui.TextInput.TakeCommittedText();
            if (committed.Length > 0)
            {
                state.ReplaceSelection(committed);
                changed = true;
            }

            return changed;
        }

        /// <summary>按鼠标 x 坐标计算最近字符边界。</summary>
        /// <param name="mouseX">鼠标 x。</param>
        /// <param name="content">内容矩形。</param>
        /// <param name="scrollX">水平滚动。</param>
        /// <param name="text">文本。</param>
        /// <param name="font">字体。</param>
        /// <returns>字符索引。</returns>
        private static int HitTestCaret(float mouseX, RectF content, float scrollX, string text, IFont font)
        {
            float target = mouseX - content.X + scrollX;
            float previous = 0.0f;
            for (int index = 0; index < text.Length; index++)
            {
                float width = font.MeasureText(text.Substring(0, index + 1)).X;
                if (target < (previous + width) * 0.5f)
                {
                    return index;
                }

                previous = width;
            }

            return text.Length;
        }

        /// <summary>测量文本前缀宽度。</summary>
        /// <param name="text">文本。</param>
        /// <param name="count">字符数。</param>
        /// <param name="font">字体。</param>
        /// <returns>逻辑宽度。</returns>
        private static float MeasurePrefix(string text, int count, IFont font)
        {
            if (count <= 0 || text.Length == 0)
            {
                return 0.0f;
            }

            int length = count < text.Length ? count : text.Length;
            return font.MeasureText(text.Substring(0, length)).X;
        }

        /// <summary>构建包含 IME 预编辑串的显示文本。</summary>
        /// <param name="state">编辑状态。</param>
        /// <param name="composition">IME 预编辑串。</param>
        /// <returns>显示文本。</returns>
        private static string BuildDisplayText(TextBoxState state, string composition)
        {
            if (composition.Length == 0)
            {
                return state.Text;
            }

            int start = state.SelectionStart;
            int end = state.SelectionEnd;
            StringBuilder builder = new StringBuilder(state.Text.Length + composition.Length);
            builder.Append(state.Text, 0, start);
            builder.Append(composition);
            builder.Append(state.Text, end, state.Text.Length - end);
            return builder.ToString();
        }
    }
}
