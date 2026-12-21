using System;

namespace ScienceFramework.Plotting
{
    /// <summary>
    /// 时间轴刷选区间。构造时会自动把两个端点排序，因此允许从右向左拖动。
    /// 只表示选择范围，不保存拖动状态；交互状态由调用方的立即模式状态管理。
    /// </summary>
    public sealed class TimelineBrush
    {
        private readonly double start;
        private readonly double end;

        /// <summary>创建刷选区间。</summary>
        /// <param name="first">第一个端点时间。</param>
        /// <param name="second">第二个端点时间。</param>
        /// <exception cref="ArgumentOutOfRangeException">端点非有限时抛出。</exception>
        public TimelineBrush(double first, double second)
        {
            if (double.IsFinite(first) == false || double.IsFinite(second) == false)
            {
                throw new ArgumentOutOfRangeException(nameof(first), first, "刷选端点必须是有限值。");
            }

            if (first <= second)
            {
                this.start = first;
                this.end = second;
            }
            else
            {
                this.start = second;
                this.end = first;
            }
        }

        /// <summary>刷选左端点时间。</summary>
        public double Start
        {
            get
            {
                return this.start;
            }
        }

        /// <summary>刷选右端点时间。</summary>
        public double End
        {
            get
            {
                return this.end;
            }
        }

        /// <summary>刷选持续时间。</summary>
        public double Duration
        {
            get
            {
                return this.end - this.start;
            }
        }

        /// <summary>是否为零宽度刷选。</summary>
        public bool IsEmpty
        {
            get
            {
                return this.start == this.end;
            }
        }

        /// <summary>判断时间点是否位于刷选范围内（包含边界）。</summary>
        /// <param name="time">时间点。</param>
        /// <returns>位于范围内时为 true。</returns>
        public bool Contains(double time)
        {
            if (double.IsFinite(time) == false)
            {
                return false;
            }

            return time >= this.start && time <= this.end;
        }

        /// <summary>判断一个时间区间是否与刷选范围相交（包含端点接触）。</summary>
        /// <param name="intervalStart">区间开始时间。</param>
        /// <param name="intervalEnd">区间结束时间。</param>
        /// <returns>相交时为 true。</returns>
        public bool Intersects(double intervalStart, double intervalEnd)
        {
            if (double.IsFinite(intervalStart) == false || double.IsFinite(intervalEnd) == false)
            {
                return false;
            }

            double low = intervalStart;
            double high = intervalEnd;
            if (low > high)
            {
                double temporary = low;
                low = high;
                high = temporary;
            }

            return high >= this.start && low <= this.end;
        }
    }
}