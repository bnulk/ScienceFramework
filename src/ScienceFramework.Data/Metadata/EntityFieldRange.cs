using System;

namespace ScienceFramework.Data.Metadata
{
    /// <summary>
    /// 数值字段的闭区间范围。上下界可选，但存在时必须为有限值且下界不大于上界。
    /// <para>
    /// 范围只描述数值约束，不包含单位转换、错误文本或 UI 提示。PropertyPanel 与 JSON
    /// 校验器应读取同一份边界信息，但各自负责表现层语义。
    /// </para>
    /// </summary>
    public readonly struct EntityFieldRange
    {
        private readonly bool hasMinimum;
        private readonly bool hasMaximum;
        private readonly double minimum;
        private readonly double maximum;

        /// <summary>创建内部范围值。</summary>
        private EntityFieldRange(bool hasMinimum, double minimum, bool hasMaximum, double maximum)
        {
            this.hasMinimum = hasMinimum;
            this.minimum = minimum;
            this.hasMaximum = hasMaximum;
            this.maximum = maximum;
        }

        /// <summary>没有最小值和最大值的范围。</summary>
        public static EntityFieldRange Unbounded
        {
            get
            {
                return new EntityFieldRange(false, 0.0, false, 0.0);
            }
        }

        /// <summary>是否设置了最小值。</summary>
        public bool HasMinimum
        {
            get
            {
                return this.hasMinimum;
            }
        }

        /// <summary>是否设置了最大值。</summary>
        public bool HasMaximum
        {
            get
            {
                return this.hasMaximum;
            }
        }

        /// <summary>最小值；仅在 <see cref="HasMinimum"/> 为 true 时有业务意义。</summary>
        public double Minimum
        {
            get
            {
                return this.minimum;
            }
        }

        /// <summary>最大值；仅在 <see cref="HasMaximum"/> 为 true 时有业务意义。</summary>
        public double Maximum
        {
            get
            {
                return this.maximum;
            }
        }

        /// <summary>是否至少设置了一个边界。</summary>
        public bool HasBounds
        {
            get
            {
                return this.hasMinimum || this.hasMaximum;
            }
        }

        /// <summary>创建同时具有上下界的闭区间。</summary>
        /// <param name="minimum">最小有限值。</param>
        /// <param name="maximum">最大有限值，不得小于最小值。</param>
        /// <returns>闭区间范围。</returns>
        /// <exception cref="ArgumentOutOfRangeException">边界非有限或顺序非法时抛出。</exception>
        public static EntityFieldRange Inclusive(double minimum, double maximum)
        {
            ValidateFinite(minimum, nameof(minimum));
            ValidateFinite(maximum, nameof(maximum));
            if (maximum < minimum)
            {
                throw new ArgumentOutOfRangeException(nameof(maximum), maximum, "范围最大值不能小于最小值。");
            }

            return new EntityFieldRange(true, minimum, true, maximum);
        }

        /// <summary>创建只有最小值的范围。</summary>
        /// <param name="minimum">最小有限值。</param>
        /// <returns>下界范围。</returns>
        /// <exception cref="ArgumentOutOfRangeException">边界非有限时抛出。</exception>
        public static EntityFieldRange AtLeast(double minimum)
        {
            ValidateFinite(minimum, nameof(minimum));
            return new EntityFieldRange(true, minimum, false, 0.0);
        }

        /// <summary>创建只有最大值的范围。</summary>
        /// <param name="maximum">最大有限值。</param>
        /// <returns>上界范围。</returns>
        /// <exception cref="ArgumentOutOfRangeException">边界非有限时抛出。</exception>
        public static EntityFieldRange AtMost(double maximum)
        {
            ValidateFinite(maximum, nameof(maximum));
            return new EntityFieldRange(false, 0.0, true, maximum);
        }

        /// <summary>判断数值是否位于闭区间内。</summary>
        /// <param name="value">待检查数值。</param>
        /// <returns>位于范围内时为 true；无边界时任何有限值都返回 true。</returns>
        public bool Contains(double value)
        {
            if (double.IsFinite(value) == false)
            {
                return false;
            }

            if (this.hasMinimum && value < this.minimum)
            {
                return false;
            }

            if (this.hasMaximum && value > this.maximum)
            {
                return false;
            }

            return true;
        }

        /// <summary>检查边界为有限值。</summary>
        private static void ValidateFinite(double value, string parameterName)
        {
            if (double.IsFinite(value) == false)
            {
                throw new ArgumentOutOfRangeException(parameterName, value, "范围边界必须是有限值。");
            }
        }
    }
}
