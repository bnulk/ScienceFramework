using System;
using ScienceFramework.Core;

namespace ScienceFramework.Plotting
{
    /// <summary>一次 Plot2D 绘制的实际绘图区和坐标轴刻度。</summary>
    public sealed class PlotRenderResult
    {
        private readonly RectF plotArea;
        private readonly AxisTickSet xTicks;
        private readonly AxisTickSet yTicks;

        /// <summary>创建绘制结果。</summary>
        /// <param name="plotArea">数据绘图区。</param>
        /// <param name="xTicks">X 轴刻度。</param>
        /// <param name="yTicks">Y 轴刻度。</param>
        /// <exception cref="ArgumentNullException">刻度为 null 时抛出。</exception>
        public PlotRenderResult(RectF plotArea, AxisTickSet xTicks, AxisTickSet yTicks)
        {
            if (xTicks == null)
            {
                throw new ArgumentNullException(nameof(xTicks));
            }

            if (yTicks == null)
            {
                throw new ArgumentNullException(nameof(yTicks));
            }

            this.plotArea = plotArea;
            this.xTicks = xTicks;
            this.yTicks = yTicks;
        }

        /// <summary>数据绘图区。</summary>
        public RectF PlotArea
        {
            get
            {
                return this.plotArea;
            }
        }

        /// <summary>X 轴刻度。</summary>
        public AxisTickSet XTicks
        {
            get
            {
                return this.xTicks;
            }
        }

        /// <summary>Y 轴刻度。</summary>
        public AxisTickSet YTicks
        {
            get
            {
                return this.yTicks;
            }
        }
    }
}
