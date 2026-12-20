using System;
using ScienceFramework.Core;

namespace ScienceFramework.UI
{
    /// <summary>
    /// 一维顺序堆叠布局。每次 Next 从当前剩余区域切出一个固定尺寸项，并在项之间插入间距。
    /// </summary>
    public struct UiStackLayout
    {
        private RectF remaining;
        private readonly UiAxis axis;
        private readonly float spacing;
        private bool hasItems;

        /// <summary>创建堆叠布局。</summary>
        /// <param name="available">初始可用矩形。</param>
        /// <param name="axis">堆叠方向。</param>
        /// <param name="spacing">项间距。</param>
        /// <exception cref="ArgumentOutOfRangeException">间距非法或轴非法时抛出。</exception>
        public UiStackLayout(RectF available, UiAxis axis, float spacing)
        {
            if (axis != UiAxis.Horizontal && axis != UiAxis.Vertical)
            {
                throw new ArgumentOutOfRangeException(nameof(axis), axis, "未知堆叠方向。");
            }

            if (float.IsFinite(spacing) == false || spacing < 0.0f)
            {
                throw new ArgumentOutOfRangeException(nameof(spacing), spacing, "项间距必须是非负有限值。");
            }

            this.remaining = available;
            this.axis = axis;
            this.spacing = spacing;
            this.hasItems = false;
        }

        /// <summary>当前剩余矩形。</summary>
        public RectF Remaining
        {
            get
            {
                return this.remaining;
            }
        }

        /// <summary>切出下一个固定尺寸项。</summary>
        /// <param name="extent">项尺寸。</param>
        /// <returns>项矩形。</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="extent"/> 非法时抛出。</exception>
        public RectF Next(float extent)
        {
            if (float.IsFinite(extent) == false || extent < 0.0f)
            {
                throw new ArgumentOutOfRangeException(nameof(extent), extent, "项尺寸必须是非负有限值。");
            }

            if (this.hasItems)
            {
                this.ConsumeSpacing();
            }

            RectF source = this.remaining;
            RectF result;
            if (this.axis == UiAxis.Vertical)
            {
                float size = MathF.Min(extent, source.Height);
                result = new RectF(source.X, source.Y, source.Width, size);
                this.remaining = new RectF(source.X, source.Y + size, source.Width, source.Height - size);
            }
            else
            {
                float size = MathF.Min(extent, source.Width);
                result = new RectF(source.X, source.Y, size, source.Height);
                this.remaining = new RectF(source.X + size, source.Y, source.Width - size, source.Height);
            }

            this.hasItems = true;
            return result;
        }

        /// <summary>从剩余区域起点扣除项间距。</summary>
        private void ConsumeSpacing()
        {
            RectF source = this.remaining;
            if (this.axis == UiAxis.Vertical)
            {
                float amount = MathF.Min(this.spacing, source.Height);
                this.remaining = new RectF(source.X, source.Y + amount, source.Width, source.Height - amount);
            }
            else
            {
                float amount = MathF.Min(this.spacing, source.Width);
                this.remaining = new RectF(source.X + amount, source.Y, source.Width - amount, source.Height);
            }
        }
    }
}
