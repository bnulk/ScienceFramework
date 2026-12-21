namespace ScienceFramework.Plotting
{
    /// <summary>地图绘制结果。</summary>
    public sealed class MapRenderResult
    {
        private readonly MapViewport viewport;
        private readonly MapRenderStats stats;

        /// <summary>创建绘制结果。</summary>
        internal MapRenderResult(MapViewport viewport, MapRenderStats stats)
        {
            this.viewport = viewport;
            this.stats = stats;
        }

        /// <summary>本次绘制使用的视口。</summary>
        public MapViewport Viewport
        {
            get
            {
                return this.viewport;
            }
        }

        /// <summary>本次绘制的统计。</summary>
        public MapRenderStats Stats
        {
            get
            {
                return this.stats;
            }
        }
    }
}