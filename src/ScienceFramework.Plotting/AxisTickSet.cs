using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace ScienceFramework.Plotting
{
    /// <summary>一次坐标轴刻度和有效值域的计算结果。</summary>
    public sealed class AxisTickSet
    {
        private readonly double minimum;
        private readonly double maximum;
        private readonly double step;
        private readonly bool logarithmic;
        private readonly ReadOnlyCollection<double> values;

        /// <summary>创建刻度集合。</summary>
        /// <param name="minimum">轴最小值。</param>
        /// <param name="maximum">轴最大值。</param>
        /// <param name="step">线性步长；对数轴为 0。</param>
        /// <param name="logarithmic">是否为对数轴。</param>
        /// <param name="values">刻度值。</param>
        /// <exception cref="ArgumentException">边界或刻度非法时抛出。</exception>
        public AxisTickSet(
            double minimum,
            double maximum,
            double step,
            bool logarithmic,
            IReadOnlyList<double> values)
        {
            if (double.IsFinite(minimum) == false || double.IsFinite(maximum) == false || maximum <= minimum)
            {
                throw new ArgumentException("刻度轴边界必须是有限值且最大值大于最小值。", nameof(maximum));
            }

            if (double.IsFinite(step) == false || step < 0.0)
            {
                throw new ArgumentOutOfRangeException(nameof(step), step, "刻度步长必须是非负有限值。");
            }

            if (values == null)
            {
                throw new ArgumentNullException(nameof(values));
            }

            List<double> copied = new List<double>(values.Count);
            for (int index = 0; index < values.Count; index++)
            {
                double value = values[index];
                if (double.IsFinite(value) == false)
                {
                    throw new ArgumentException("刻度值必须全部为有限值。", nameof(values));
                }

                copied.Add(value);
            }

            this.minimum = minimum;
            this.maximum = maximum;
            this.step = step;
            this.logarithmic = logarithmic;
            this.values = new ReadOnlyCollection<double>(copied);
        }

        /// <summary>坐标轴最小值。</summary>
        public double Minimum
        {
            get
            {
                return this.minimum;
            }
        }

        /// <summary>坐标轴最大值。</summary>
        public double Maximum
        {
            get
            {
                return this.maximum;
            }
        }

        /// <summary>线性刻度步长；对数轴为 0。</summary>
        public double Step
        {
            get
            {
                return this.step;
            }
        }

        /// <summary>是否为对数轴。</summary>
        public bool Logarithmic
        {
            get
            {
                return this.logarithmic;
            }
        }

        /// <summary>主刻度值。</summary>
        public IReadOnlyList<double> Values
        {
            get
            {
                return this.values;
            }
        }
    }
}
