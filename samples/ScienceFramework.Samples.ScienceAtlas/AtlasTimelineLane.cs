using System;
using ScienceFramework.Core;

namespace ScienceFramework.Samples.ScienceAtlas
{
    /// <summary>时间轴泳道的叙事标签和颜色。</summary>
    internal sealed class AtlasTimelineLane
    {
        private readonly int lane;
        private readonly string narrativeTitle;
        private readonly string threadTitle;
        private readonly Color color;

        /// <summary>创建泳道标签。</summary>
        internal AtlasTimelineLane(int lane, string narrativeTitle, string threadTitle, Color color)
        {
            if (lane < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(lane), lane, "泳道索引不能为负数。");
            }

            if (narrativeTitle == null)
            {
                throw new ArgumentNullException(nameof(narrativeTitle));
            }

            if (threadTitle == null)
            {
                throw new ArgumentNullException(nameof(threadTitle));
            }

            this.lane = lane;
            this.narrativeTitle = narrativeTitle;
            this.threadTitle = threadTitle;
            this.color = color;
        }

        /// <summary>从 0 开始的泳道索引。</summary>
        internal int Lane
        {
            get
            {
                return this.lane;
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

        /// <summary>泳道颜色。</summary>
        internal Color Color
        {
            get
            {
                return this.color;
            }
        }
    }
}
