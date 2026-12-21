using System;

namespace ScienceFramework.Plotting
{
    /// <summary>Graph2D 绘制结果。</summary>
    public sealed class GraphRenderResult
    {
        private readonly GraphViewport viewport;
        private readonly GraphRenderStats stats;

        /// <summary>创建绘制结果。</summary>
        /// <param name="viewport">坐标拟合视口。</param>
        /// <param name="stats">LOD 与绘制统计。</param>
        /// <exception cref="ArgumentNullException">参数为 null 时抛出。</exception>
        public GraphRenderResult(GraphViewport viewport, GraphRenderStats stats)
        {
            if (viewport == null)
            {
                throw new ArgumentNullException(nameof(viewport));
            }

            if (stats == null)
            {
                throw new ArgumentNullException(nameof(stats));
            }

            this.viewport = viewport;
            this.stats = stats;
        }

        /// <summary>坐标拟合视口。</summary>
        public GraphViewport Viewport
        {
            get
            {
                return this.viewport;
            }
        }

        /// <summary>LOD 与绘制统计。</summary>
        public GraphRenderStats Stats
        {
            get
            {
                return this.stats;
            }
        }
    }
}
