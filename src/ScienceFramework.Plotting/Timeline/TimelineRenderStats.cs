namespace ScienceFramework.Plotting
{
    /// <summary>时间轴一帧的绘制统计。</summary>
    public sealed class TimelineRenderStats
    {
        private readonly int ticksDrawn;
        private readonly int intervalsDrawn;
        private readonly int intervalsCulled;
        private readonly int lanesDrawn;
        private readonly bool brushDrawn;

        /// <summary>创建统计快照。</summary>
        internal TimelineRenderStats(
            int ticksDrawn,
            int intervalsDrawn,
            int intervalsCulled,
            int lanesDrawn,
            bool brushDrawn)
        {
            this.ticksDrawn = ticksDrawn;
            this.intervalsDrawn = intervalsDrawn;
            this.intervalsCulled = intervalsCulled;
            this.lanesDrawn = lanesDrawn;
            this.brushDrawn = brushDrawn;
        }

        /// <summary>实际绘制的刻度数量。</summary>
        public int TicksDrawn
        {
            get
            {
                return this.ticksDrawn;
            }
        }

        /// <summary>实际绘制的区间数量。</summary>
        public int IntervalsDrawn
        {
            get
            {
                return this.intervalsDrawn;
            }
        }

        /// <summary>因时间范围或泳道不可见而跳过的区间数量。</summary>
        public int IntervalsCulled
        {
            get
            {
                return this.intervalsCulled;
            }
        }

        /// <summary>可见的最高泳道索引加一；没有可见泳道时为 0。</summary>
        public int LanesDrawn
        {
            get
            {
                return this.lanesDrawn;
            }
        }

        /// <summary>是否绘制了刷选。</summary>
        public bool BrushDrawn
        {
            get
            {
                return this.brushDrawn;
            }
        }
    }
}