using System;
using ScienceFramework.Core;

namespace ScienceFramework.Plotting
{
    /// <summary>
    /// 一维时间轴映射：把 double 时间值线性映射到屏幕 x 坐标。
    /// <para>
    /// 时间值的单位和原点由调用方定义，不使用系统日历、时区或当前时间。
    /// 例如调用方可以把秒、天或任意单调序号作为时间坐标。屏幕边界只使用
    /// 水平 x 方向；y 方向由具体时间轴视图决定。
    /// </para>
    /// </summary>
    public sealed class TimelineScale
    {
        private readonly double minimum;
        private readonly double maximum;
        private readonly RectF screenBounds;

        /// <summary>创建时间轴映射。</summary>
        /// <param name="minimum">时间最小值。</param>
        /// <param name="maximum">时间最大值，必须大于最小值。</param>
        /// <param name="screenBounds">屏幕矩形，宽高必须为正有限值。</param>
        /// <exception cref="ArgumentOutOfRangeException">参数非法时抛出。</exception>
        public TimelineScale(double minimum, double maximum, RectF screenBounds)
        {
            if (double.IsFinite(minimum) == false || double.IsFinite(maximum) == false || maximum <= minimum)
            {
                throw new ArgumentOutOfRangeException(nameof(maximum), maximum, "时间轴边界必须是有限值且最大值大于最小值。");
            }

            if (float.IsFinite(screenBounds.X) == false
                || float.IsFinite(screenBounds.Y) == false
                || float.IsFinite(screenBounds.Width) == false
                || float.IsFinite(screenBounds.Height) == false
                || screenBounds.Width <= 0.0f
                || screenBounds.Height <= 0.0f)
            {
                throw new ArgumentOutOfRangeException(nameof(screenBounds), screenBounds, "时间轴屏幕矩形必须是正有限尺寸。");
            }

            this.minimum = minimum;
            this.maximum = maximum;
            this.screenBounds = screenBounds;
        }

        /// <summary>时间最小值。</summary>
        public double Minimum
        {
            get
            {
                return this.minimum;
            }
        }

        /// <summary>时间最大值。</summary>
        public double Maximum
        {
            get
            {
                return this.maximum;
            }
        }

        /// <summary>屏幕矩形。</summary>
        public RectF ScreenBounds
        {
            get
            {
                return this.screenBounds;
            }
        }

        /// <summary>每个时间单位对应的屏幕像素数。</summary>
        public double PixelsPerTimeUnit
        {
            get
            {
                return (double)this.screenBounds.Width / (this.maximum - this.minimum);
            }
        }

        /// <summary>
        /// 把时间值映射到屏幕 x 坐标。返回值可以超出屏幕矩形，便于先裁剪再绘制。
        /// </summary>
        /// <param name="time">时间值。</param>
        /// <returns>屏幕 x 坐标。</returns>
        /// <exception cref="ArgumentOutOfRangeException">时间值非有限时抛出。</exception>
        public float TimeToX(double time)
        {
            if (double.IsFinite(time) == false)
            {
                throw new ArgumentOutOfRangeException(nameof(time), time, "时间值必须是有限值。");
            }

            double parameter = (time - this.minimum) / (this.maximum - this.minimum);
            return (float)((double)this.screenBounds.X + parameter * (double)this.screenBounds.Width);
        }

        /// <summary>
        /// 把屏幕 x 坐标映射为时间值。返回值可以超出时间范围，便于交互层先裁剪。
        /// </summary>
        /// <param name="x">屏幕 x 坐标。</param>
        /// <returns>时间值。</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="x"/> 非有限时抛出。</exception>
        public double XToTime(float x)
        {
            if (float.IsFinite(x) == false)
            {
                throw new ArgumentOutOfRangeException(nameof(x), x, "屏幕 x 坐标必须是有限值。");
            }

            double parameter = ((double)x - (double)this.screenBounds.X) / (double)this.screenBounds.Width;
            return this.minimum + parameter * (this.maximum - this.minimum);
        }

        /// <summary>把屏幕 x 坐标钳制到时间轴水平边界内。</summary>
        /// <param name="x">屏幕 x 坐标。</param>
        /// <returns>钳制后的 x 坐标。</returns>
        public float ClampX(float x)
        {
            if (float.IsFinite(x) == false)
            {
                throw new ArgumentOutOfRangeException(nameof(x), x, "屏幕 x 坐标必须是有限值。");
            }

            if (x < this.screenBounds.X)
            {
                return this.screenBounds.X;
            }

            if (x > this.screenBounds.Right)
            {
                return this.screenBounds.Right;
            }

            return x;
        }

        /// <summary>把时间值钳制到时间轴范围内。</summary>
        /// <param name="time">时间值。</param>
        /// <returns>钳制后的时间值。</returns>
        public double ClampTime(double time)
        {
            if (double.IsFinite(time) == false)
            {
                throw new ArgumentOutOfRangeException(nameof(time), time, "时间值必须是有限值。");
            }

            if (time < this.minimum)
            {
                return this.minimum;
            }

            if (time > this.maximum)
            {
                return this.maximum;
            }

            return time;
        }
    }
}