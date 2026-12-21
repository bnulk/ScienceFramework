using System;

namespace ScienceFramework.UI
{
    /// <summary>虚拟化 ListView 的滚动与选择状态。</summary>
    public sealed class ListViewState
    {
        private float offsetY;
        private string selectedKey;

        /// <summary>创建空列表状态。</summary>
        public ListViewState()
        {
            this.offsetY = 0.0f;
            this.selectedKey = string.Empty;
        }

        /// <summary>垂直滚动偏移。</summary>
        public float OffsetY
        {
            get
            {
                return this.offsetY;
            }
        }

        /// <summary>当前选中项稳定键；没有选择时为空串。</summary>
        public string SelectedKey
        {
            get
            {
                return this.selectedKey;
            }
        }

        /// <summary>设置滚动偏移并钳制到合法范围。</summary>
        /// <param name="value">偏移。</param>
        /// <param name="contentHeight">内容总高度。</param>
        /// <param name="viewportHeight">可见高度。</param>
        public void SetOffsetY(float value, float contentHeight, float viewportHeight)
        {
            if (float.IsFinite(value) == false)
            {
                throw new ArgumentOutOfRangeException(nameof(value), value, "滚动偏移必须是有限值。");
            }

            float maximum = contentHeight - viewportHeight;
            if (maximum < 0.0f)
            {
                maximum = 0.0f;
            }

            if (value < 0.0f)
            {
                value = 0.0f;
            }
            else if (value > maximum)
            {
                value = maximum;
            }

            this.offsetY = value;
        }

        /// <summary>设置选中稳定键。</summary>
        /// <param name="key">稳定键。</param>
        public void Select(string key)
        {
            if (key == null)
            {
                throw new ArgumentNullException(nameof(key));
            }

            this.selectedKey = key;
        }
    }
}
