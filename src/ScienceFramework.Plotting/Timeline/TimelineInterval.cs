using System;
using ScienceFramework.Core;

namespace ScienceFramework.Plotting
{
    /// <summary>时间轴上的一个区间，包含稳定 id、起止时间、泳道和显示颜色。</summary>
    public sealed class TimelineInterval
    {
        private readonly string id;
        private readonly double start;
        private readonly double end;
        private readonly int lane;
        private readonly string label;
        private readonly Color color;

        /// <summary>创建区间，并使用默认颜色。</summary>
        /// <param name="id">稳定区间 id。</param>
        /// <param name="start">开始时间。</param>
        /// <param name="end">结束时间，必须大于等于开始时间。</param>
        /// <param name="lane">从 0 开始的泳道索引。</param>
        /// <param name="label">显示标签。</param>
        public TimelineInterval(string id, double start, double end, int lane, string label)
            : this(id, start, end, lane, label, Color.FromRgb(90, 160, 230))
        {
        }

        /// <summary>创建带颜色的区间。</summary>
        /// <param name="id">稳定区间 id。</param>
        /// <param name="start">开始时间。</param>
        /// <param name="end">结束时间，必须大于等于开始时间。</param>
        /// <param name="lane">从 0 开始的泳道索引。</param>
        /// <param name="label">显示标签。</param>
        /// <param name="color">区间填充颜色。</param>
        /// <exception cref="ArgumentException"><paramref name="id"/> 或 <paramref name="label"/> 非法时抛出。</exception>
        /// <exception cref="ArgumentOutOfRangeException">时间或泳道非法时抛出。</exception>
        public TimelineInterval(string id, double start, double end, int lane, string label, Color color)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("时间区间 id 不能为空。", nameof(id));
            }

            if (label == null)
            {
                throw new ArgumentNullException(nameof(label));
            }

            if (double.IsFinite(start) == false || double.IsFinite(end) == false || end < start)
            {
                throw new ArgumentOutOfRangeException(nameof(end), end, "区间起止时间必须有限且结束时间不能早于开始时间。");
            }

            if (lane < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(lane), lane, "区间泳道索引不能为负数。");
            }

            this.id = id;
            this.start = start;
            this.end = end;
            this.lane = lane;
            this.label = label;
            this.color = color;
        }

        /// <summary>稳定区间 id。</summary>
        public string Id
        {
            get
            {
                return this.id;
            }
        }

        /// <summary>开始时间。</summary>
        public double Start
        {
            get
            {
                return this.start;
            }
        }

        /// <summary>结束时间。</summary>
        public double End
        {
            get
            {
                return this.end;
            }
        }

        /// <summary>持续时间。</summary>
        public double Duration
        {
            get
            {
                return this.end - this.start;
            }
        }

        /// <summary>从 0 开始的泳道索引。</summary>
        public int Lane
        {
            get
            {
                return this.lane;
            }
        }

        /// <summary>显示标签。</summary>
        public string Label
        {
            get
            {
                return this.label;
            }
        }

        /// <summary>区间颜色。</summary>
        public Color Color
        {
            get
            {
                return this.color;
            }
        }
    }
}