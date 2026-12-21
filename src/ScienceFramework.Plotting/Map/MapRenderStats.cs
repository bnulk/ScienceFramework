namespace ScienceFramework.Plotting
{
    /// <summary>地图一帧的 LOD、绘制和裁剪统计。</summary>
    public sealed class MapRenderStats
    {
        private readonly int layersDrawn;
        private readonly int layersSkippedByLod;
        private readonly int featuresSkippedByLod;
        private readonly int featuresCulled;
        private readonly int featuresSkippedByBudget;
        private readonly int pointsDrawn;
        private readonly int linesDrawn;
        private readonly int polygonsDrawn;
        private readonly int lineSegmentsDrawn;

        /// <summary>创建统计快照。</summary>
        internal MapRenderStats(
            int layersDrawn,
            int layersSkippedByLod,
            int featuresSkippedByLod,
            int featuresCulled,
            int featuresSkippedByBudget,
            int pointsDrawn,
            int linesDrawn,
            int polygonsDrawn,
            int lineSegmentsDrawn)
        {
            this.layersDrawn = layersDrawn;
            this.layersSkippedByLod = layersSkippedByLod;
            this.featuresSkippedByLod = featuresSkippedByLod;
            this.featuresCulled = featuresCulled;
            this.featuresSkippedByBudget = featuresSkippedByBudget;
            this.pointsDrawn = pointsDrawn;
            this.linesDrawn = linesDrawn;
            this.polygonsDrawn = polygonsDrawn;
            this.lineSegmentsDrawn = lineSegmentsDrawn;
        }

        /// <summary>因缩放范围不可见而被跳过的图层数量。</summary>
        public int LayersSkippedByLod
        {
            get
            {
                return this.layersSkippedByLod;
            }
        }

        /// <summary>因缩放范围不可见而被跳过的要素数量。</summary>
        public int FeaturesSkippedByLod
        {
            get
            {
                return this.featuresSkippedByLod;
            }
        }

        /// <summary>因视口裁剪而未绘制的要素数量。</summary>
        public int FeaturesCulled
        {
            get
            {
                return this.featuresCulled;
            }
        }

        /// <summary>因多边形渲染预算而被跳过的候选要素数量。</summary>
        public int FeaturesSkippedByBudget
        {
            get
            {
                return this.featuresSkippedByBudget;
            }
        }

        /// <summary>实际绘制的点要素数量。</summary>
        public int PointsDrawn
        {
            get
            {
                return this.pointsDrawn;
            }
        }

        /// <summary>实际绘制的线要素数量。</summary>
        public int LinesDrawn
        {
            get
            {
                return this.linesDrawn;
            }
        }

        /// <summary>实际绘制的多边形要素数量。</summary>
        public int PolygonsDrawn
        {
            get
            {
                return this.polygonsDrawn;
            }
        }

        /// <summary>实际提交的可见线片段数量。</summary>
        public int LineSegmentsDrawn
        {
            get
            {
                return this.lineSegmentsDrawn;
            }
        }

        /// <summary>实际绘制的图层数量。</summary>
        public int LayersDrawn
        {
            get
            {
                return this.layersDrawn;
            }
        }

        /// <summary>实际绘制的要素总数。</summary>
        public int FeaturesDrawn
        {
            get
            {
                return this.pointsDrawn + this.linesDrawn + this.polygonsDrawn;
            }
        }
    }
}