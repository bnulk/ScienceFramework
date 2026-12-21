using ScienceFramework.Core;

namespace ScienceFramework.Plotting
{
    /// <summary>时间轴绘制结果，供交互层复用刻度、绘图区和刷选矩形。</summary>
    public sealed class TimelineRenderResult
    {
        private readonly TimelineScale scale;
        private readonly AxisTickSet ticks;
        private readonly RectF plotArea;
        private readonly RectF? brushRectangle;
        private readonly TimelineRenderStats stats;

        /// <summary>创建时间轴绘制结果。</summary>
        internal TimelineRenderResult(
            TimelineScale scale,
            AxisTickSet ticks,
            RectF plotArea,
            RectF? brushRectangle,
            TimelineRenderStats stats)
        {
            this.scale = scale;
            this.ticks = ticks;
            this.plotArea = plotArea;
            this.brushRectangle = brushRectangle;
            this.stats = stats;
        }

        /// <summary>本次绘制使用的时间轴映射。</summary>
        public TimelineScale Scale
        {
            get
            {
                return this.scale;
            }
        }

        /// <summary>本次绘制生成的刻度集合。</summary>
        public AxisTickSet Ticks
        {
            get
            {
                return this.ticks;
            }
        }

        /// <summary>区间主体绘图区。</summary>
        public RectF PlotArea
        {
            get
            {
                return this.plotArea;
            }
        }

        /// <summary>刷选矩形；没有刷选时为 null。</summary>
        public RectF? BrushRectangle
        {
            get
            {
                return this.brushRectangle;
            }
        }

        /// <summary>本次绘制统计。</summary>
        public TimelineRenderStats Stats
        {
            get
            {
                return this.stats;
            }
        }
    }
}