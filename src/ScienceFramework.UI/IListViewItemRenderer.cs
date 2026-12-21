using ScienceFramework.Core;
using ScienceFramework.Graphics;

namespace ScienceFramework.UI
{
    /// <summary>ListView 行渲染器。GetKey 必须返回稳定业务键。</summary>
    /// <typeparam name="T">行数据类型。</typeparam>
    public interface IListViewItemRenderer<T>
    {
        /// <summary>取得稳定行键。</summary>
        /// <param name="item">行数据。</param>
        /// <returns>稳定键。</returns>
        string GetKey(T item);

        /// <summary>绘制可见行。</summary>
        /// <param name="ui">UI 上下文。</param>
        /// <param name="canvas">画布。</param>
        /// <param name="bounds">行边界。</param>
        /// <param name="index">数据索引。</param>
        /// <param name="item">行数据。</param>
        /// <param name="selected">是否选中。</param>
        /// <param name="font">字体。</param>
        void Draw(UiContext ui, Canvas canvas, RectF bounds, int index, T item, bool selected, IFont font);
    }
}
