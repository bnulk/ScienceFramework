using System;
using System.Numerics;

namespace ScienceFramework.Core
{
    /// <summary>
    /// 二维矩形：左上角坐标加宽高，使用单精度浮点。
    /// <para>
    /// 约定与屏幕坐标一致：<see cref="X"/>、<see cref="Y"/> 是左上角，y 轴向下。
    /// 宽高不允许为负数（构造时抛异常）；宽或高为 0 表示空矩形。
    /// </para>
    /// <para>
    /// 命中测试使用半开区间：[X, Right) 与 [Y, Bottom)。
    /// 也就是说右边界与下边界不属于矩形，相邻矩形拼在一起时不会重复命中同一点。
    /// </para>
    /// </summary>
    public readonly struct RectF : IEquatable<RectF>
    {
        /// <summary>左上角 x 坐标。</summary>
        public readonly float X;

        /// <summary>左上角 y 坐标。</summary>
        public readonly float Y;

        /// <summary>宽度，必须为非负数。</summary>
        public readonly float Width;

        /// <summary>高度，必须为非负数。</summary>
        public readonly float Height;

        /// <summary>
        /// 构造矩形。
        /// </summary>
        /// <param name="x">左上角 x 坐标。</param>
        /// <param name="y">左上角 y 坐标。</param>
        /// <param name="width">宽度，不能为负数。</param>
        /// <param name="height">高度，不能为负数。</param>
        /// <exception cref="ArgumentOutOfRangeException">宽或高为负数时抛出。</exception>
        public RectF(float x, float y, float width, float height)
        {
            if (width < 0.0f)
            {
                throw new ArgumentOutOfRangeException(nameof(width), width, "矩形宽度不能为负数。");
            }

            if (height < 0.0f)
            {
                throw new ArgumentOutOfRangeException(nameof(height), height, "矩形高度不能为负数。");
            }

            this.X = x;
            this.Y = y;
            this.Width = width;
            this.Height = height;
        }

        /// <summary>右边界坐标（不包含在矩形内）。</summary>
        public float Right
        {
            get
            {
                return this.X + this.Width;
            }
        }

        /// <summary>下边界坐标（不包含在矩形内）。</summary>
        public float Bottom
        {
            get
            {
                return this.Y + this.Height;
            }
        }

        /// <summary>是否为空矩形（宽或高为 0）。</summary>
        public bool IsEmpty
        {
            get
            {
                return this.Width <= 0.0f || this.Height <= 0.0f;
            }
        }

        /// <summary>中心点。</summary>
        public Vector2 Center
        {
            get
            {
                return new Vector2(this.X + this.Width * 0.5f, this.Y + this.Height * 0.5f);
            }
        }

        /// <summary>
        /// 判断一个点是否落在矩形内。使用半开区间：右边界与下边界不算。
        /// </summary>
        /// <param name="point">待判断的点。</param>
        /// <returns>点在矩形内时为 true；空矩形始终返回 false。</returns>
        public bool Contains(Vector2 point)
        {
            if (this.IsEmpty)
            {
                return false;
            }

            bool insideX = point.X >= this.X && point.X < this.Right;
            bool insideY = point.Y >= this.Y && point.Y < this.Bottom;
            return insideX && insideY;
        }

        /// <summary>
        /// 以原点为左上角创建矩形。
        /// </summary>
        /// <param name="width">宽度。</param>
        /// <param name="height">高度。</param>
        /// <returns>位于原点的矩形。</returns>
        public static RectF FromSize(float width, float height)
        {
            return new RectF(0.0f, 0.0f, width, height);
        }

        /// <summary>
        /// 判断两个矩形是否完全相等。
        /// </summary>
        /// <param name="other">另一个矩形。</param>
        /// <returns>四个分量都相等时为 true。</returns>
        public bool Equals(RectF other)
        {
            return this.X == other.X
                && this.Y == other.Y
                && this.Width == other.Width
                && this.Height == other.Height;
        }

        /// <summary>
        /// 判断与任意对象是否相等。
        /// </summary>
        /// <param name="obj">待比较对象。</param>
        /// <returns>类型与分量都相等时为 true。</returns>
        public override bool Equals(object? obj)
        {
            if (obj == null)
            {
                return false;
            }

            if (obj.GetType() != typeof(RectF))
            {
                return false;
            }

            RectF other = (RectF)obj;
            return this.Equals(other);
        }

        /// <summary>
        /// 计算哈希值。
        /// </summary>
        /// <returns>由四个分量组合而成的哈希值。</returns>
        public override int GetHashCode()
        {
            return HashCode.Combine(this.X, this.Y, this.Width, this.Height);
        }

        /// <summary>
        /// 返回便于调试的文本表示。
        /// </summary>
        /// <returns>形如 RectF(1, 2, 3, 4) 的字符串。</returns>
        public override string ToString()
        {
            return "RectF(" + this.X.ToString("F2", System.Globalization.CultureInfo.InvariantCulture)
                + ", " + this.Y.ToString("F2", System.Globalization.CultureInfo.InvariantCulture)
                + ", " + this.Width.ToString("F2", System.Globalization.CultureInfo.InvariantCulture)
                + ", " + this.Height.ToString("F2", System.Globalization.CultureInfo.InvariantCulture) + ")";
        }
    }
}