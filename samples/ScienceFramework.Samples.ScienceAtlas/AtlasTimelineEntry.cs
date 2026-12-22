using System;
using ScienceFramework.Core;
using ScienceFramework.Plotting;

namespace ScienceFramework.Samples.ScienceAtlas
{
    /// <summary>一个事件在时间轴上的布局结果。</summary>
    internal sealed class AtlasTimelineEntry
    {
        private readonly string eventId;
        private readonly string narrativeTitle;
        private readonly string threadTitle;
        private readonly int lane;
        private readonly TimelineInterval interval;
        private readonly Color color;

        /// <summary>创建时间轴条目。</summary>
        internal AtlasTimelineEntry(
            string eventId,
            string narrativeTitle,
            string threadTitle,
            int lane,
            TimelineInterval interval,
            Color color)
        {
            if (string.IsNullOrWhiteSpace(eventId))
            {
                throw new ArgumentException("事件 id 不能为空。", nameof(eventId));
            }

            if (narrativeTitle == null)
            {
                throw new ArgumentNullException(nameof(narrativeTitle));
            }

            if (threadTitle == null)
            {
                throw new ArgumentNullException(nameof(threadTitle));
            }

            if (interval == null)
            {
                throw new ArgumentNullException(nameof(interval));
            }

            this.eventId = eventId;
            this.narrativeTitle = narrativeTitle;
            this.threadTitle = threadTitle;
            this.lane = lane;
            this.interval = interval;
            this.color = color;
        }

        /// <summary>事件 id。</summary>
        internal string EventId
        {
            get
            {
                return this.eventId;
            }
        }

        /// <summary>叙事标题。</summary>
        internal string NarrativeTitle
        {
            get
            {
                return this.narrativeTitle;
            }
        }

        /// <summary>线程标题。</summary>
        internal string ThreadTitle
        {
            get
            {
                return this.threadTitle;
            }
        }

        /// <summary>泳道索引。</summary>
        internal int Lane
        {
            get
            {
                return this.lane;
            }
        }

        /// <summary>时间轴区间。</summary>
        internal TimelineInterval Interval
        {
            get
            {
                return this.interval;
            }
        }

        /// <summary>条目颜色。</summary>
        internal Color Color
        {
            get
            {
                return this.color;
            }
        }
    }
}
