using System;

namespace ScienceFramework.UI
{
    /// <summary>分隔条的归一化位置与允许范围。</summary>
    public sealed class SplitterState
    {
        private float ratio;
        private readonly float minimumRatio;
        private readonly float maximumRatio;

        /// <summary>创建位于 50% 的默认分隔条状态。</summary>
        public SplitterState()
            : this(0.5f, 0.1f, 0.9f)
        {
        }

        /// <summary>创建指定位置和范围的分隔条状态。</summary>
        /// <param name="initialRatio">初始归一化位置，范围 [0, 1]。</param>
        /// <param name="minimumRatio">允许的最小位置，范围 [0, 1)。</param>
        /// <param name="maximumRatio">允许的最大位置，范围 (0, 1]。</param>
        /// <exception cref="ArgumentOutOfRangeException">参数非法时抛出。</exception>
        public SplitterState(float initialRatio, float minimumRatio, float maximumRatio)
        {
            if (float.IsFinite(minimumRatio) == false || minimumRatio < 0.0f || minimumRatio >= 1.0f)
            {
                throw new ArgumentOutOfRangeException(nameof(minimumRatio), minimumRatio, "最小比例必须在 [0, 1) 内。");
            }

            if (float.IsFinite(maximumRatio) == false || maximumRatio <= 0.0f || maximumRatio > 1.0f)
            {
                throw new ArgumentOutOfRangeException(nameof(maximumRatio), maximumRatio, "最大比例必须在 (0, 1] 内。");
            }

            if (maximumRatio <= minimumRatio)
            {
                throw new ArgumentOutOfRangeException(nameof(maximumRatio), maximumRatio, "最大比例必须大于最小比例。");
            }

            this.minimumRatio = minimumRatio;
            this.maximumRatio = maximumRatio;
            this.ratio = initialRatio;
            this.SetRatio(initialRatio);
        }

        /// <summary>当前归一化位置。</summary>
        public float Ratio
        {
            get
            {
                return this.ratio;
            }
        }

        /// <summary>允许的最小比例。</summary>
        public float MinimumRatio
        {
            get
            {
                return this.minimumRatio;
            }
        }

        /// <summary>允许的最大比例。</summary>
        public float MaximumRatio
        {
            get
            {
                return this.maximumRatio;
            }
        }

        /// <summary>设置归一化位置并钳制到允许范围。</summary>
        /// <param name="value">新位置。</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="value"/> 非有限值时抛出。</exception>
        public void SetRatio(float value)
        {
            if (float.IsFinite(value) == false)
            {
                throw new ArgumentOutOfRangeException(nameof(value), value, "分隔比例必须是有限值。");
            }

            if (value < this.minimumRatio)
            {
                value = this.minimumRatio;
            }
            else if (value > this.maximumRatio)
            {
                value = this.maximumRatio;
            }

            this.ratio = value;
        }
    }
}
