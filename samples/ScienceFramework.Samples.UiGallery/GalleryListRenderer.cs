using System.Numerics;
using ScienceFramework.Core;
using ScienceFramework.Graphics;
using ScienceFramework.UI;

namespace ScienceFramework.Samples.UiGallery
{
    /// <summary>UiGallery 的字符串列表行渲染器。</summary>
    internal sealed class GalleryListRenderer : IListViewItemRenderer<string>
    {
        /// <summary>字符串本身作为稳定业务键。</summary>
        /// <param name="item">行文本。</param>
        /// <returns>稳定键。</returns>
        public string GetKey(string item)
        {
            return item;
        }

        /// <summary>绘制列表行。</summary>
        /// <param name="ui">UI 上下文。</param>
        /// <param name="canvas">画布。</param>
        /// <param name="bounds">行边界。</param>
        /// <param name="index">数据索引。</param>
        /// <param name="item">行文本。</param>
        /// <param name="selected">是否选中。</param>
        /// <param name="font">字体。</param>
        public void Draw(
            UiContext ui,
            Canvas canvas,
            RectF bounds,
            int index,
            string item,
            bool selected,
            IFont font)
        {
            if (selected)
            {
                canvas.FillRectangle(bounds, ui.Theme.Palette.ControlActive);
            }

            Vector2 size = font.MeasureText(item);
            Vector2 position = new Vector2(
                bounds.X + ui.Theme.Metrics.ControlPaddingX,
                bounds.Y + (bounds.Height - size.Y) * 0.5f);
            canvas.DrawText(item, position, font, ui.Theme.Palette.Text);
        }
    }
}
