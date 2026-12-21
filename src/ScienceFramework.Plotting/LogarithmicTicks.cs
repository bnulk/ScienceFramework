using System;
using System.Collections.Generic;

namespace ScienceFramework.Plotting
{
    /// <summary>以 10 为底的对数轴主刻度生成器。</summary>
    public static class LogarithmicTicks
    {
        /// <summary>生成位于正数区间内的对数刻度。</summary>
        /// <param name="minimum">数据最小正值。</param>
        /// <param name="maximum">数据最大正值。</param>
        /// <param name="desiredTickCount">期望主刻度数量，至少为 2。</param>
        /// <returns>对数刻度集合。</returns>
        /// <exception cref="ArgumentOutOfRangeException">边界非正、非有限或刻度数不足时抛出。</exception>
        public static AxisTickSet Generate(double minimum, double maximum, int desiredTickCount)
        {
            if (double.IsFinite(minimum) == false || minimum <= 0.0)
            {
                throw new ArgumentOutOfRangeException(nameof(minimum), minimum, "对数轴最小值必须是正有限值。");
            }

            if (double.IsFinite(maximum) == false || maximum <= 0.0)
            {
                throw new ArgumentOutOfRangeException(nameof(maximum), maximum, "对数轴最大值必须是正有限值。");
            }

            if (maximum < minimum)
            {
                throw new ArgumentOutOfRangeException(nameof(maximum), maximum, "对数轴最大值不能小于最小值。");
            }

            if (desiredTickCount < 2)
            {
                throw new ArgumentOutOfRangeException(nameof(desiredTickCount), desiredTickCount, "期望刻度数至少为 2。");
            }

            if (maximum == minimum)
            {
                minimum = minimum * 0.5;
                maximum = maximum * 2.0;
            }

            int startExponent = (int)Math.Floor(Math.Log10(minimum));
            int endExponent = (int)Math.Ceiling(Math.Log10(maximum));
            double axisMinimum = Math.Pow(10.0, startExponent);
            double axisMaximum = Math.Pow(10.0, endExponent);
            if (double.IsFinite(axisMinimum) == false || double.IsFinite(axisMaximum) == false || axisMaximum <= axisMinimum)
            {
                throw new ArgumentOutOfRangeException(nameof(maximum), maximum, "对数轴跨度超出可表示范围。");
            }

            int decadeSpan = endExponent - startExponent;
            int[] multipliers;
            if (decadeSpan <= 1)
            {
                multipliers = new int[] { 1, 2, 3, 4, 5, 6, 7, 8, 9 };
            }
            else if (desiredTickCount >= (decadeSpan + 1) * 2)
            {
                multipliers = new int[] { 1, 2, 5 };
            }
            else
            {
                multipliers = new int[] { 1 };
            }

            List<double> values = new List<double>(desiredTickCount * 2);
            for (int exponent = startExponent; exponent <= endExponent; exponent++)
            {
                double decade = Math.Pow(10.0, exponent);
                for (int index = 0; index < multipliers.Length; index++)
                {
                    double value = decade * multipliers[index];
                    if (double.IsFinite(value) == false)
                    {
                        continue;
                    }

                    if (value < axisMinimum * (1.0 - 1.0e-12) || value > axisMaximum * (1.0 + 1.0e-12))
                    {
                        continue;
                    }

                    if (values.Count > 0 && Math.Abs(values[values.Count - 1] - value) <= axisMaximum * 1.0e-12)
                    {
                        continue;
                    }

                    values.Add(value);
                }
            }

            if (values.Count == 0)
            {
                values.Add(axisMinimum);
                values.Add(axisMaximum);
            }

            return new AxisTickSet(axisMinimum, axisMaximum, 0.0, true, values);
        }
    }
}
