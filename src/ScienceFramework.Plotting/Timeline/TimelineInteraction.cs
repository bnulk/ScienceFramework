using System;
using System.Collections.Generic;
using ScienceFramework.Core;

namespace ScienceFramework.Plotting
{
    /// <summary>
    /// 时间轴刷选的纯函数交互层：创建、移动、调整、命中命中和区间筛选。
    /// 不在内部保存拖动状态，方便接入立即模式 UI。
    /// </summary>
    public static class TimelineInteraction
    {
        /// <summary>根据两个屏幕 x 坐标创建钳制在时间轴内的刷选区间。</summary>
        /// <param name="scale">时间轴映射。</param>
        /// <param name="firstX">第一个屏幕 x 坐标。</param>
        /// <param name="secondX">第二个屏幕 x 坐标。</param>
        /// <returns>归一化后的刷选区间。</returns>
        /// <exception cref="ArgumentNullException"><paramref name="scale"/> 为 null 时抛出。</exception>
        public static TimelineBrush CreateBrush(TimelineScale scale, float firstX, float secondX)
        {
            if (scale == null)
            {
                throw new ArgumentNullException(nameof(scale));
            }

            float clampedFirst = scale.ClampX(firstX);
            float clampedSecond = scale.ClampX(secondX);
            return new TimelineBrush(scale.XToTime(clampedFirst), scale.XToTime(clampedSecond));
        }

        /// <summary>按屏幕像素水平移动刷选区间，并在时间轴边界内平移。</summary>
        /// <param name="scale">时间轴映射。</param>
        /// <param name="brush">原刷选区间。</param>
        /// <param name="deltaPixels">水平移动像素，向右为正。</param>
        /// <returns>移动后的刷选区间。</returns>
        /// <exception cref="ArgumentNullException"><paramref name="scale"/> 或 <paramref name="brush"/> 为 null 时抛出。</exception>
        public static TimelineBrush MoveBrush(
            TimelineScale scale,
            TimelineBrush brush,
            float deltaPixels)
        {
            if (scale == null)
            {
                throw new ArgumentNullException(nameof(scale));
            }

            if (brush == null)
            {
                throw new ArgumentNullException(nameof(brush));
            }

            if (float.IsFinite(deltaPixels) == false)
            {
                throw new ArgumentOutOfRangeException(nameof(deltaPixels), deltaPixels, "移动像素必须是有限值。");
            }

            double width = brush.End - brush.Start;
            double totalRange = scale.Maximum - scale.Minimum;
            if (width >= totalRange)
            {
                return new TimelineBrush(scale.Minimum, scale.Maximum);
            }

            double deltaTime = (double)deltaPixels / scale.PixelsPerTimeUnit;
            double start = brush.Start + deltaTime;
            double end = brush.End + deltaTime;
            if (start < scale.Minimum)
            {
                double correction = scale.Minimum - start;
                start = start + correction;
                end = end + correction;
            }

            if (end > scale.Maximum)
            {
                double correction = end - scale.Maximum;
                start = start - correction;
                end = end - correction;
            }

            return new TimelineBrush(start, end);
        }

        /// <summary>调整刷选左边界或右边界；主体和未命中部分返回原刷选。</summary>
        /// <param name="scale">时间轴映射。</param>
        /// <param name="brush">原刷选区间。</param>
        /// <param name="part">被拖动的刷选部分。</param>
        /// <param name="newX">新的屏幕 x 坐标。</param>
        /// <returns>调整后的刷选区间。</returns>
        /// <exception cref="ArgumentNullException"><paramref name="scale"/> 或 <paramref name="brush"/> 为 null 时抛出。</exception>
        public static TimelineBrush ResizeBrush(
            TimelineScale scale,
            TimelineBrush brush,
            TimelineBrushPart part,
            float newX)
        {
            if (scale == null)
            {
                throw new ArgumentNullException(nameof(scale));
            }

            if (brush == null)
            {
                throw new ArgumentNullException(nameof(brush));
            }

            float clampedX = scale.ClampX(newX);
            double time = scale.XToTime(clampedX);
            if (part == TimelineBrushPart.Start)
            {
                return new TimelineBrush(Math.Min(time, brush.End), brush.End);
            }

            if (part == TimelineBrushPart.End)
            {
                return new TimelineBrush(brush.Start, Math.Max(time, brush.Start));
            }

            return brush;
        }

        /// <summary>命中刷选边界手柄或主体。</summary>
        /// <param name="scale">时间轴映射。</param>
        /// <param name="brush">刷选区间。</param>
        /// <param name="screenX">屏幕 x 坐标。</param>
        /// <param name="tolerancePixels">边界手柄容差。</param>
        /// <returns>命中的刷选部分。</returns>
        /// <exception cref="ArgumentNullException"><paramref name="scale"/> 或 <paramref name="brush"/> 为 null 时抛出。</exception>
        public static TimelineBrushPart HitTestBrush(
            TimelineScale scale,
            TimelineBrush brush,
            float screenX,
            float tolerancePixels)
        {
            if (scale == null)
            {
                throw new ArgumentNullException(nameof(scale));
            }

            if (brush == null)
            {
                throw new ArgumentNullException(nameof(brush));
            }

            if (float.IsFinite(screenX) == false || float.IsFinite(tolerancePixels) == false || tolerancePixels < 0.0f)
            {
                throw new ArgumentOutOfRangeException(nameof(screenX), screenX, "屏幕坐标和容差必须是有限值，容差不能为负。");
            }

            float startX = scale.TimeToX(brush.Start);
            float endX = scale.TimeToX(brush.End);
            if (MathF.Abs(screenX - startX) <= tolerancePixels)
            {
                return TimelineBrushPart.Start;
            }

            if (MathF.Abs(screenX - endX) <= tolerancePixels)
            {
                return TimelineBrushPart.End;
            }

            if (screenX >= startX - tolerancePixels && screenX <= endX + tolerancePixels)
            {
                return TimelineBrushPart.Body;
            }

            return TimelineBrushPart.None;
        }

        /// <summary>把刷选区间转换为绘图区内的像素矩形。</summary>
        /// <param name="scale">时间轴映射。</param>
        /// <param name="brush">刷选区间。</param>
        /// <param name="plotArea">时间轴主体区域。</param>
        /// <returns>刷选矩形；零宽刷选至少保留一个像素宽。</returns>
        /// <exception cref="ArgumentNullException"><paramref name="scale"/> 或 <paramref name="brush"/> 为 null 时抛出。</exception>
        /// <exception cref="ArgumentOutOfRangeException">绘图区宽高非法时抛出。</exception>
        public static RectF BrushToRectangle(
            TimelineScale scale,
            TimelineBrush brush,
            RectF plotArea)
        {
            if (scale == null)
            {
                throw new ArgumentNullException(nameof(scale));
            }

            if (brush == null)
            {
                throw new ArgumentNullException(nameof(brush));
            }

            if (plotArea.Width <= 0.0f || plotArea.Height <= 0.0f)
            {
                throw new ArgumentOutOfRangeException(nameof(plotArea), plotArea, "时间轴绘图区宽高必须大于 0。");
            }

            float startX = ClampToRectangle(scale.TimeToX(brush.Start), plotArea);
            float endX = ClampToRectangle(scale.TimeToX(brush.End), plotArea);
            if (endX < startX)
            {
                float temporary = startX;
                startX = endX;
                endX = temporary;
            }

            float width = endX - startX;
            if (width < 1.0f)
            {
                width = 1.0f;
                if (startX + width > plotArea.Right)
                {
                    startX = plotArea.Right - width;
                }
            }

            return new RectF(startX, plotArea.Y, width, plotArea.Height);
        }

        /// <summary>选出与刷选范围相交的区间，保持原列表顺序。</summary>
        /// <param name="intervals">全部时间区间。</param>
        /// <param name="brush">刷选范围。</param>
        /// <returns>相交区间的新列表。</returns>
        /// <exception cref="ArgumentNullException">引用参数为 null 或列表元素为 null 时抛出。</exception>
        public static List<TimelineInterval> SelectIntervals(
            IReadOnlyList<TimelineInterval> intervals,
            TimelineBrush brush)
        {
            if (intervals == null)
            {
                throw new ArgumentNullException(nameof(intervals));
            }

            if (brush == null)
            {
                throw new ArgumentNullException(nameof(brush));
            }

            List<TimelineInterval> selected = new List<TimelineInterval>(intervals.Count);
            for (int index = 0; index < intervals.Count; index++)
            {
                TimelineInterval interval = intervals[index];
                if (interval == null)
                {
                    throw new ArgumentNullException(nameof(intervals), "时间区间列表不能包含 null。");
                }

                if (brush.Intersects(interval.Start, interval.End))
                {
                    selected.Add(interval);
                }
            }

            return selected;
        }

        /// <summary>把屏幕 x 坐标钳制到绘图区水平范围。</summary>
        private static float ClampToRectangle(float x, RectF rectangle)
        {
            if (x < rectangle.X)
            {
                return rectangle.X;
            }

            if (x > rectangle.Right)
            {
                return rectangle.Right;
            }

            return x;
        }
    }
}