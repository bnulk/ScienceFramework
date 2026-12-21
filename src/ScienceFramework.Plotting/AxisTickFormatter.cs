using System;
using System.Globalization;

namespace ScienceFramework.Plotting
{
    /// <summary>把轴刻度格式化为稳定、紧凑的标签。</summary>
    public static class AxisTickFormatter
    {
        /// <summary>格式化一个刻度值。</summary>
        /// <param name="value">刻度值。</param>
        /// <param name="ticks">所属刻度集合。</param>
        /// <returns>不含区域文化差异的标签。</returns>
        /// <exception cref="ArgumentNullException"><paramref name="ticks"/> 为 null 时抛出。</exception>
        public static string Format(double value, AxisTickSet ticks)
        {
            if (ticks == null)
            {
                throw new ArgumentNullException(nameof(ticks));
            }

            if (ticks.Logarithmic)
            {
                double absolute = Math.Abs(value);
                if (absolute >= 1.0e-4 && absolute < 1.0e6)
                {
                    return value.ToString("G6", CultureInfo.InvariantCulture);
                }

                return value.ToString("0.###E+0", CultureInfo.InvariantCulture);
            }

            double step = ticks.Step;
            if (step <= 0.0)
            {
                return value.ToString("G6", CultureInfo.InvariantCulture);
            }

            double absoluteValue = Math.Abs(value);
            if (absoluteValue >= 1.0e6 || (absoluteValue > 0.0 && absoluteValue < 1.0e-4))
            {
                return value.ToString("0.###E+0", CultureInfo.InvariantCulture);
            }

            if (absoluteValue < step * 1.0e-9)
            {
                value = 0.0;
            }

            int decimals = (int)Math.Ceiling(-Math.Log10(step));
            if (decimals < 0)
            {
                decimals = 0;
            }
            else if (decimals > 8)
            {
                decimals = 8;
            }

            return value.ToString("F" + decimals.ToString(CultureInfo.InvariantCulture), CultureInfo.InvariantCulture);
        }
    }
}
