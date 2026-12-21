using System;
using System.Collections.Generic;
using System.Numerics;
using ScienceFramework.Core;
using ScienceFramework.Graphics;

namespace ScienceFramework.UI
{
    /// <summary>
    /// 由 <see cref="PropertyDescriptor"/> 驱动的属性面板。
    /// <para>
    /// 每个描述符显式提供值访问器，面板只负责选择编辑器、读取和写回文本。
    /// 本类不遍历对象成员、不使用反射，也不依赖运行时代码生成，因此兼容 NativeAOT。
    /// </para>
    /// </summary>
    public static class UiPropertyPanel
    {
        /// <summary>绘制属性面板并写回发生变化的属性值。</summary>
        /// <param name="ui">UI 上下文。</param>
        /// <param name="canvas">画布。</param>
        /// <param name="bounds">面板边界。</param>
        /// <param name="properties">属性描述符列表。</param>
        /// <param name="font">字体。</param>
        /// <returns>本帧至少一个属性值发生变化时为 true。</returns>
        /// <exception cref="ArgumentNullException">任一引用参数为 null 时抛出。</exception>
        public static bool Draw(
            UiContext ui,
            Canvas canvas,
            RectF bounds,
            IReadOnlyList<PropertyDescriptor> properties,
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

            if (properties == null)
            {
                throw new ArgumentNullException(nameof(properties));
            }

            if (font == null)
            {
                throw new ArgumentNullException(nameof(font));
            }

            UiControlDrawing.DrawFrame(
                canvas,
                ui,
                bounds,
                ui.Theme.Palette.PanelBackground,
                ui.Theme.Palette.Border);

            UiPadding padding = UiPadding.Symmetric(
                ui.Theme.Metrics.PanelPaddingX,
                ui.Theme.Metrics.PanelPaddingY);
            RectF content = padding.Apply(bounds);
            float rowHeight = ui.Theme.Metrics.RowHeight;
            float spacing = ui.Theme.Metrics.ItemSpacing;
            float labelWidth = MathF.Min(140.0f, MathF.Max(60.0f, content.Width * 0.4f));
            float rowY = content.Y;
            bool changed = false;

            ui.PushClip(content);
            try
            {
                for (int index = 0; index < properties.Count; index++)
                {
                    PropertyDescriptor property = properties[index];
                    if (rowY >= content.Bottom)
                    {
                        break;
                    }

                    RectF rowBounds = new RectF(content.X, rowY, content.Width, rowHeight);
                    RectF labelBounds = new RectF(rowBounds.X, rowBounds.Y, labelWidth, rowBounds.Height);
                    float editorX = labelBounds.Right + ui.Theme.Metrics.ItemSpacing;
                    float editorWidth = MathF.Max(0.0f, rowBounds.Right - editorX);
                    RectF editorBounds = new RectF(editorX, rowBounds.Y, editorWidth, rowBounds.Height);
                    DrawLabel(ui, canvas, labelBounds, property.Label, font);

                    ui.PushId(property.Id);
                    try
                    {
                        changed = DrawEditor(ui, canvas, editorBounds, property, font) || changed;
                    }
                    finally
                    {
                        ui.PopId();
                    }

                    rowY = rowY + rowHeight + spacing;
                }
            }
            finally
            {
                ui.PopClip();
            }

            for (int index = 0; index < properties.Count; index++)
            {
                PropertyDescriptor property = properties[index];
                if (property.Kind == PropertyEditorKind.Choice && property.ChoiceMenuState.IsOpen)
                {
                    ui.PushId(property.Id);
                    try
                    {
                        int selectedIndex = UiPopupMenu.Draw(
                            ui,
                            canvas,
                            property.ChoiceMenuState,
                            property.ChoiceMenuItems,
                            font);
                        if (selectedIndex >= 0)
                        {
                            property.SetChoiceIndex(selectedIndex);
                            changed = true;
                        }
                    }
                    finally
                    {
                        ui.PopId();
                    }
                }
            }

            return changed;
        }
        /// <summary>按描述符种类绘制编辑器并写回值。</summary>
        private static bool DrawEditor(
            UiContext ui,
            Canvas canvas,
            RectF bounds,
            PropertyDescriptor property,
            IFont font)
        {
            if (property.Kind == PropertyEditorKind.Text)
            {
                property.SyncTextFromAccessor();
                bool changed = UiTextBox.Draw(ui, canvas, bounds, property.TextEditorState, font, string.Empty);
                if (changed)
                {
                    property.Accessor.SetText(property.TextEditorState.Text);
                }

                return changed;
            }

            if (property.Kind == PropertyEditorKind.Boolean)
            {
                bool previous = property.GetBooleanValue();
                bool current = UiToggle.Draw(ui, canvas, bounds, string.Empty, previous, font);
                if (current != previous)
                {
                    if (current)
                    {
                        property.Accessor.SetText("true");
                    }
                    else
                    {
                        property.Accessor.SetText("false");
                    }

                    return true;
                }

                return false;
            }

            if (property.Kind == PropertyEditorKind.Number)
            {
                float previous = property.GetNumberValue();
                float current = UiSlider.Draw(
                    ui,
                    canvas,
                    bounds,
                    previous,
                    property.Minimum,
                    property.Maximum,
                    font);
                if (current != previous)
                {
                    property.SetNumberValue(current);
                    return true;
                }

                return false;
            }

            if (property.Kind == PropertyEditorKind.Choice)
            {
                int choiceIndex = property.GetChoiceIndex();
                string display = property.Choices[choiceIndex];
                ui.PushId("choice-button");
                bool clicked = UiButton.Draw(ui, canvas, bounds, display, font);
                ui.PopId();
                if (clicked)
                {
                    property.ChoiceMenuState.OpenBelow(bounds, bounds.Width, ui.CurrentZ + 1000.0f);
                }

                return false;
            }

            throw new InvalidOperationException("未知属性编辑器种类。");
        }

        /// <summary>在行内垂直居中绘制属性标签。</summary>
        private static void DrawLabel(UiContext ui, Canvas canvas, RectF bounds, string label, IFont font)
        {
            Vector2 size = font.MeasureText(label);
            float textY = bounds.Y + (bounds.Height - size.Y) * 0.5f;
            canvas.DrawText(label, new Vector2(bounds.X, textY), font, ui.Theme.Palette.Text);
        }
    }
}
