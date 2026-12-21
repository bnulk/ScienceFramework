using System;

namespace ScienceFramework.Plotting
{
    /// <summary>线性与对数坐标的归一化数学。</summary>
    public static class PlotScaleMath
    {
        /// <summary>把数据值转换为 0 到 1 的轴参数。</summary>
        /// <param name="value">数据值。</param>
        /// <param name="ticks">轴刻度和边界。</param>
        /// <param name="scale">轴类型。</param>
        /// <returns>轴参数。</returns>
        /// <exception cref="ArgumentNullException"><paramref name="ticks"/> 为 null 时抛出。</exception>
        /// <exception cref="ArgumentOutOfRangeException">值或边界非法时抛出。</exception>
        public static double Normalize(double value, AxisTickSet ticks, PlotScale scale)
        {
            if (ticks == null)
            {
                throw new ArgumentNullException(nameof(ticks));
            }

            if (double.IsFinite(value) == false)
            {
                throw new ArgumentOutOfRangeException(nameof(value), value, "坐标值必须是有限值。");
            }

            if (scale == PlotScale.Linear)
            {
                return (value - ticks.Minimum) / (ticks.Maximum - ticks.Minimum);
            }

            if (scale == PlotScale.Logarithmic)
            {
                if (value <= 0.0)
                {
                    throw new ArgumentOutOfRangeException(nameof(value), value, "对数坐标值必须大于 0。");
                }

                double logMinimum = Math.Log10(ticks.Minimum);
                double logMaximum = Math.Log10(ticks.Maximum);
                return (Math.Log10(value) - logMinimum) / (logMaximum - logMinimum);
            }

            throw new ArgumentOutOfRangeException(nameof(scale), scale, "未知坐标轴类型。");
        }

        /// <summary>把 0 到 1 的轴参数还原为数据值。</summary>
        /// <param name="parameter">轴参数。</param>
        /// <param name="ticks">轴刻度和边界。</param>
        /// <param name="scale">轴类型。</param>
        /// <returns>数据值。</returns>
        /// <exception cref="ArgumentNullException"><paramref name="ticks"/> 为 null 时抛出。</exception>
        /// <exception cref="ArgumentOutOfRangeException">参数非法时抛出。</exception>
        public static double Denormalize(double parameter, AxisTickSet ticks, PlotScale scale)
        {
            if (ticks == null)
            {
                throw new ArgumentNullException(nameof(ticks));
            }

            if (double.IsFinite(parameter) == false)
            {
                throw new ArgumentOutOfRangeException(nameof(parameter), parameter, "轴参数必须是有限值。");
            }

            if (scale == PlotScale.Linear)
            {
                return ticks.Minimum + (ticks.Maximum - ticks.Minimum) * parameter;
            }

            if (scale == PlotScale.Logarithmic)
            {
                double logMinimum = Math.Log10(ticks.Minimum);
                double logMaximum = Math.Log10(ticks.Maximum);
                return Math.Pow(10.0, logMinimum + (logMaximum - logMinimum) * parameter);
            }

            throw new ArgumentOutOfRangeException(nameof(scale), scale, "未知坐标轴类型。");
        }
    }
}
