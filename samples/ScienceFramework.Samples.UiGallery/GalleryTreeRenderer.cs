using System.Numerics;
using ScienceFramework.Core;
using ScienceFramework.Graphics;
using ScienceFramework.UI;

namespace ScienceFramework.Samples.UiGallery
{
    /// <summary>UiGallery 的十万行树渲染器，只绘制传入的可见行。</summary>
    internal sealed class GalleryTreeRenderer : ITreeViewItemRenderer<string>
    {
        /// <summary>绘制树行、展开标记和节点文字。</summary>
        /// <param name="ui">UI 上下文。</param>
        /// <param name="canvas">画布。</param>
        /// <param name="bounds">行边界。</param>
        /// <param name="row">树行。</param>
        /// <param name="selected">是否选中。</param>
        /// <param name="expanded">是否展开。</param>
        /// <param name="font">字体。</param>
        public void Draw(
            UiContext ui,
            Canvas canvas,
            RectF bounds,
            TreeViewRow<string> row,
            bool selected,
            bool expanded,
            IFont font)
        {
            if (selected)
            {
                canvas.FillRectangle(bounds, ui.Theme.Palette.ControlActive);
            }

            float x = bounds.X + ui.Theme.Metrics.ControlPaddingX + row.Depth * 16.0f;
            if (row.HasChildren)
            {
                string glyph = expanded ? "-" : "+";
                Vector2 glyphSize = font.MeasureText(glyph);
                canvas.DrawText(
                    glyph,
                    new Vector2(x, bounds.Y + (bounds.Height - glyphSize.Y) * 0.5f),
                    font,
                    ui.Theme.Palette.Focus);
            }

            Vector2 textSize = font.MeasureText(row.Value);
            Vector2 textPosition = new Vector2(
                x + 18.0f,
                bounds.Y + (bounds.Height - textSize.Y) * 0.5f);
            canvas.DrawText(row.Value, textPosition, font, ui.Theme.Palette.Text);
        }
    }
}
