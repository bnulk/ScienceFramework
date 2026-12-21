using System;
using System.Collections.Generic;

namespace ScienceFramework.Plotting
{
    /// <summary>时间轴刻度生成器。刻度值保留在时间轴边界内，不扩展数据范围。</summary>
    public static class TimelineTicks
    {
        /// <summary>
        /// 生成 nice-number 线性时间刻度。
        /// </summary>
        /// <param name="minimum">时间轴最小值。</param>
        /// <param name="maximum">时间轴最大值。</param>
        /// <param name="desiredTickCount">期望主刻度数量，至少为 2。</param>
        /// <returns>以真实时间边界为 range 的刻度集合。</returns>
        /// <exception cref="ArgumentOutOfRangeException">边界或刻度数量非法时抛出。</exception>
        public static AxisTickSet Generate(double minimum, double maximum, int desiredTickCount)
        {
            AxisTickSet baseTicks = NiceNumberTicks.GenerateLinear(minimum, maximum, desiredTickCount);
            List<double> values = new List<double>(baseTicks.Values.Count + 2);
            for (int index = 0; index < baseTicks.Values.Count; index++)
            {
                double value = baseTicks.Values[index];
                if (value >= minimum && value <= maximum)
                {
                    values.Add(value);
                }
            }

            // 极窄范围可能没有任何 nice 刻度落在闭区间内，此时退化为两个边界刻度。
            if (values.Count == 0)
            {
                values.Add(minimum);
                values.Add(maximum);
            }
            else if (values.Count == 1)
            {
                if (values[0] == minimum)
                {
                    values.Add(maximum);
                }
                else
                {
                    values.Insert(0, minimum);
                }
            }

            return new AxisTickSet(minimum, maximum, baseTicks.Step, false, values);
        }
    }
}