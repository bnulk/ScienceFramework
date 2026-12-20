using System;
using ScienceFramework.Core;

namespace ScienceFramework.UI
{
    /// <summary>四边内边距，单位是逻辑像素。</summary>
    public readonly struct UiPadding
    {
        /// <summary>左边距。</summary>
        public readonly float Left;

        /// <summary>上边距。</summary>
        public readonly float Top;

        /// <summary>右边距。</summary>
        public readonly float Right;

        /// <summary>下边距。</summary>
        public readonly float Bottom;

        /// <summary>
        /// 创建四边内边距。
        /// </summary>
        /// <param name="left">左边距。</param>
        /// <param name="top">上边距。</param>
        /// <param name="right">右边距。</param>
        /// <param name="bottom">下边距。</param>
        /// <exception cref="ArgumentOutOfRangeException">任一边距为负数或非有限值时抛出。</exception>
        public UiPadding(float left, float top, float right, float bottom)
        {
            Validate(left, nameof(left));
            Validate(top, nameof(top));
            Validate(right, nameof(right));
            Validate(bottom, nameof(bottom));
            this.Left = left;
            this.Top = top;
            this.Right = right;
            this.Bottom = bottom;
        }

        /// <summary>四边相同的内边距。</summary>
        /// <param name="value">边距。</param>
        /// <returns>内边距。</returns>
        public static UiPadding All(float value)
        {
            return new UiPadding(value, value, value, value);
        }

        /// <summary>水平和垂直内边距。</summary>
        /// <param name="horizontal">左右边距。</param>
        /// <param name="vertical">上下边距。</param>
        /// <returns>内边距。</returns>
        public static UiPadding Symmetric(float horizontal, float vertical)
        {
            return new UiPadding(horizontal, vertical, horizontal, vertical);
        }

        /// <summary>水平边距总和。</summary>
        public float Horizontal
        {
            get
            {
                return this.Left + this.Right;
            }
        }

        /// <summary>垂直边距总和。</summary>
        public float Vertical
        {
            get
            {
                return this.Top + this.Bottom;
            }
        }

        /// <summary>从矩形中扣除内边距；边距过大时结果宽高为 0。</summary>
        /// <param name="rectangle">外部矩形。</param>
        /// <returns>内容矩形。</returns>
        public RectF Apply(RectF rectangle)
        {
            float left = MathF.Min(this.Left, rectangle.Width);
            float top = MathF.Min(this.Top, rectangle.Height);
            float right = MathF.Min(this.Right, rectangle.Width - left);
            float bottom = MathF.Min(this.Bottom, rectangle.Height - top);
            return new RectF(
                rectangle.X + left,
                rectangle.Y + top,
                rectangle.Width - left - right,
                rectangle.Height - top - bottom);
        }

        /// <summary>检查边距合法。</summary>
        /// <param name="value">边距。</param>
        /// <param name="parameterName">参数名。</param>
        private static void Validate(float value, string parameterName)
        {
            if (float.IsFinite(value) == false || value < 0.0f)
            {
                throw new ArgumentOutOfRangeException(parameterName, value, "内边距必须是非负有限值。");
            }
        }
    }
}
