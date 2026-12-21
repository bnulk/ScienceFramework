using ScienceFramework.Core;
using ScienceFramework.Graphics;

namespace ScienceFramework.UI
{
    /// <summary>TreeView 行渲染器。</summary>
    /// <typeparam name="T">节点数据。</typeparam>
    public interface ITreeViewItemRenderer<T>
    {
        /// <summary>绘制可见树行。</summary>
        /// <param name="ui">UI 上下文。</param>
        /// <param name="canvas">画布。</param>
        /// <param name="bounds">行边界。</param>
        /// <param name="row">树行。</param>
        /// <param name="selected">是否选中。</param>
        /// <param name="expanded">是否展开。</param>
        /// <param name="font">字体。</param>
        void Draw(UiContext ui, Canvas canvas, RectF bounds, TreeViewRow<T> row, bool selected, bool expanded, IFont font);
    }
}
