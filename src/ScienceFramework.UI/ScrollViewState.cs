using System;

namespace ScienceFramework.UI
{
    /// <summary>ScrollView 的垂直滚动状态，由应用持有并跨帧复用。</summary>
    public sealed class ScrollViewState
    {
        private float offsetY;

        /// <summary>当前垂直滚动偏移。</summary>
        public float OffsetY
        {
            get
            {
                return this.offsetY;
            }

            set
            {
                if (float.IsFinite(value) == false)
                {
                    throw new ArgumentOutOfRangeException(nameof(this.OffsetY), value, "滚动偏移必须是有限值。");
                }

                this.offsetY = value < 0.0f ? 0.0f : value;
            }
        }

        /// <summary>把偏移钳制到合法内容范围。</summary>
        /// <param name="contentHeight">内容总高度。</param>
        /// <param name="viewportHeight">可见高度。</param>
        public void Clamp(float contentHeight, float viewportHeight)
        {
            float maximum = contentHeight - viewportHeight;
            if (maximum < 0.0f)
            {
                maximum = 0.0f;
            }

            if (this.offsetY > maximum)
            {
                this.offsetY = maximum;
            }

            if (this.offsetY < 0.0f)
            {
                this.offsetY = 0.0f;
            }
        }
    }
}
