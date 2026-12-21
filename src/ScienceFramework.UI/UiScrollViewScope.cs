using System.Numerics;
using ScienceFramework.Core;
using ScienceFramework.Graphics;

namespace ScienceFramework.UI
{
    /// <summary>ScrollView 的 Begin/End 作用域，负责恢复 Canvas 裁剪栈。</summary>
    public readonly struct UiScrollViewScope
    {
        /// <summary>可见视口。</summary>
        public readonly RectF Viewport;

        /// <summary>内容区起点（已应用滚动偏移）。</summary>
        public readonly Vector2 ContentOrigin;

        /// <summary>当前垂直偏移。</summary>
        public readonly float OffsetY;

        private readonly Canvas canvas;
        private readonly bool active;

        /// <summary>创建滚动视图作用域。</summary>
        /// <param name="canvas">画布。</param>
        /// <param name="viewport">可见视口。</param>
        /// <param name="contentOrigin">内容起点。</param>
        /// <param name="offsetY">滚动偏移。</param>
        public UiScrollViewScope(Canvas canvas, RectF viewport, Vector2 contentOrigin, float offsetY)
        {
            this.canvas = canvas;
            this.Viewport = viewport;
            this.ContentOrigin = contentOrigin;
            this.OffsetY = offsetY;
            this.active = true;
        }

        /// <summary>结束 ScrollView 并恢复裁剪。</summary>
        public void End()
        {
            if (this.active)
            {
                this.canvas.PopClip();
            }
        }
    }
}
