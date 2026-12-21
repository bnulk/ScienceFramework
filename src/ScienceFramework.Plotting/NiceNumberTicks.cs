using System;
using System.Collections.Generic;

namespace ScienceFramework.Plotting
{
    /// <summary>Heckbert nice-number 线性刻度算法。</summary>
    public static class NiceNumberTicks
    {
        /// <summary>把任意正数范围舍入为 1、2、5 乘以 10 的幂。</summary>
        /// <param name="range">正有限范围。</param>
        /// <param name="round">true 时使用较紧凑的向上舍入阈值。</param>
        /// <returns>nice 数值。</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="range"/> 非正或非有限时抛出。</exception>
        public static double NiceNumber(double range, bool round)
        {
            if (double.IsFinite(range) == false || range <= 0.0)
            {
                throw new ArgumentOutOfRangeException(nameof(range), range, "nice-number 范围必须是正有限值。");
            }

            double exponent = Math.Floor(Math.Log10(range));
            double fraction = range / Math.Pow(10.0, exponent);
            double niceFraction;
            if (round)
            {
                if (fraction < 1.5)
                {
                    niceFraction = 1.0;
                }
                else if (fraction < 3.0)
                {
                    niceFraction = 2.0;
                }
                else if (fraction < 7.0)
                {
                    niceFraction = 5.0;
                }
                else
                {
                    niceFraction = 10.0;
                }
            }
            else
            {
                if (fraction <= 1.0)
                {
                    niceFraction = 1.0;
                }
                else if (fraction <= 2.0)
                {
                    niceFraction = 2.0;
                }
                else if (fraction <= 5.0)
                {
                    niceFraction = 5.0;
                }
                else
                {
                    niceFraction = 10.0;
                }
            }

            return niceFraction * Math.Pow(10.0, exponent);
        }

        /// <summary>生成 nice 线性刻度和扩展后的轴边界。</summary>
        /// <param name="minimum">数据最小值。</param>
        /// <param name="maximum">数据最大值。</param>
        /// <param name="desiredTickCount">期望主刻度数量，至少为 2。</param>
        /// <returns>线性刻度集合。</returns>
        /// <exception cref="ArgumentOutOfRangeException">参数非法时抛出。</exception>
        public static AxisTickSet GenerateLinear(double minimum, double maximum, int desiredTickCount)
        {
            if (double.IsFinite(minimum) == false || double.IsFinite(maximum) == false)
            {
                throw new ArgumentOutOfRangeException(nameof(minimum), minimum, "轴边界必须是有限值。");
            }

            if (desiredTickCount < 2)
            {
                throw new ArgumentOutOfRangeException(nameof(desiredTickCount), desiredTickCount, "期望刻度数至少为 2。");
            }

            if (maximum < minimum)
            {
                throw new ArgumentOutOfRangeException(nameof(maximum), maximum, "轴最大值不能小于最小值。");
            }

            if (maximum == minimum)
            {
                double center = minimum;
                double padding = Math.Max(Math.Abs(center) * 0.1, 1.0);
                minimum = center - padding;
                maximum = center + padding;
            }

            double range = NiceNumber(maximum - minimum, false);
            double step = NiceNumber(range / (desiredTickCount - 1), true);
            double niceMinimum = Math.Floor(minimum / step) * step;
            double niceMaximum = Math.Ceiling(maximum / step) * step;
            if (Math.Abs(niceMinimum) < step * 1.0e-12)
            {
                niceMinimum = 0.0;
            }

            if (Math.Abs(niceMaximum) < step * 1.0e-12)
            {
                niceMaximum = 0.0;
            }

            double estimatedCount = (niceMaximum - niceMinimum) / step + 1.0;
            if (double.IsFinite(estimatedCount) == false || estimatedCount > 10000.0)
            {
                throw new ArgumentOutOfRangeException(nameof(desiredTickCount), desiredTickCount, "刻度数量异常。");
            }

            int count = (int)Math.Round(estimatedCount);
            if (count < 2)
            {
                count = 2;
            }

            List<double> values = new List<double>(count);
            for (int index = 0; index < count; index++)
            {
                double value = niceMinimum + step * index;
                if (Math.Abs(value) < step * 1.0e-12)
                {
                    value = 0.0;
                }

                values.Add(value);
            }

            return new AxisTickSet(niceMinimum, niceMaximum, step, false, values);
        }
    }
}
