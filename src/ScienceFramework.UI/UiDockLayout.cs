using System;
using ScienceFramework.Core;

namespace ScienceFramework.UI
{
    /// <summary>
    /// 顺序 Dock 布局：每次从可用矩形的一条边切出固定尺寸区域，剩余矩形继续供后续 Dock 或 Fill 使用。
    /// 不包含比例、最小/最大约束或布局树。
    /// </summary>
    public struct UiDockLayout
    {
        private RectF remaining;

        /// <summary>创建 Dock 布局。</summary>
        /// <param name="available">初始可用矩形。</param>
        public UiDockLayout(RectF available)
        {
            this.remaining = available;
        }

        /// <summary>当前剩余矩形。</summary>
        public RectF Remaining
        {
            get
            {
                return this.remaining;
            }
        }

        /// <summary>
        /// 从指定边切出一块区域。尺寸超过当前可用尺寸时会收缩到可用尺寸。
        /// </summary>
        /// <param name="side">切边方向。</param>
        /// <param name="extent">区域尺寸（逻辑像素）。</param>
        /// <param name="spacing">切出后与剩余区域之间的间距。</param>
        /// <returns>切出的区域。</returns>
        /// <exception cref="ArgumentOutOfRangeException">尺寸或间距非法时抛出。</exception>
        public RectF Dock(DockSide side, float extent, float spacing)
        {
            Validate(extent, nameof(extent));
            Validate(spacing, nameof(spacing));
            RectF source = this.remaining;
            RectF result;
            float consumed;
            if (side == DockSide.Top)
            {
                float size = MathF.Min(extent, source.Height);
                result = new RectF(source.X, source.Y, source.Width, size);
                consumed = size + MathF.Min(spacing, source.Height - size);
                this.remaining = new RectF(source.X, source.Y + consumed, source.Width, source.Height - consumed);
            }
            else if (side == DockSide.Bottom)
            {
                float size = MathF.Min(extent, source.Height);
                result = new RectF(source.X, source.Bottom - size, source.Width, size);
                consumed = size + MathF.Min(spacing, source.Height - size);
                this.remaining = new RectF(source.X, source.Y, source.Width, source.Height - consumed);
            }
            else if (side == DockSide.Left)
            {
                float size = MathF.Min(extent, source.Width);
                result = new RectF(source.X, source.Y, size, source.Height);
                consumed = size + MathF.Min(spacing, source.Width - size);
                this.remaining = new RectF(source.X + consumed, source.Y, source.Width - consumed, source.Height);
            }
            else if (side == DockSide.Right)
            {
                float size = MathF.Min(extent, source.Width);
                result = new RectF(source.Right - size, source.Y, size, source.Height);
                consumed = size + MathF.Min(spacing, source.Width - size);
                this.remaining = new RectF(source.X, source.Y, source.Width - consumed, source.Height);
            }
            else
            {
                throw new ArgumentOutOfRangeException(nameof(side), side, "未知 Dock 方向。");
            }

            return result;
        }

        /// <summary>检查非负有限尺寸。</summary>
        /// <param name="value">值。</param>
        /// <param name="parameterName">参数名。</param>
        private static void Validate(float value, string parameterName)
        {
            if (float.IsFinite(value) == false || value < 0.0f)
            {
                throw new ArgumentOutOfRangeException(parameterName, value, "尺寸必须是非负有限值。");
            }
        }
    }
}
