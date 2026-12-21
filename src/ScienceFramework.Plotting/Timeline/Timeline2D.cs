using System;
using System.Collections.Generic;
using System.Numerics;
using ScienceFramework.Core;
using ScienceFramework.Graphics;

namespace ScienceFramework.Plotting
{
    /// <summary>
    /// 基于 Canvas 的单维时间轴渲染器。
    /// <para>
    /// 时间轴分为顶部刻度区和下方泳道区；区间按时间范围裁剪到可见窗口。
    /// 刷选只是绘制层的一个可选矩形，拖动和状态管理由调用方通过
    /// <see cref="TimelineInteraction"/> 的纯函数完成。
    /// </para>
    /// </summary>
    public static class Timeline2D
    {
        /// <summary>
        /// 绘制时间轴。
        /// </summary>
        /// <param name="canvas">画布。</param>
        /// <param name="scale">时间轴映射，屏幕边界同时作为绘制边界。</param>
        /// <param name="intervals">时间区间集合。</param>
        /// <param name="options">颜色、排版和刻度选项。</param>
        /// <param name="font">刻度与区间标签字体。</param>
        /// <param name="brush">可选刷选区间；null 表示不绘制刷选。</param>
        /// <returns>时间轴绘制结果。</returns>
        /// <exception cref="ArgumentNullException">引用参数为 null 或区间元素为 null 时抛出。</exception>
        /// <exception cref="ArgumentOutOfRangeException">布局或字体参数非法时抛出。</exception>
        public static TimelineRenderResult Draw(
            Canvas canvas,
            TimelineScale scale,
            IReadOnlyList<TimelineInterval> intervals,
            Timeline2DOptions options,
            IFont font,
            TimelineBrush? brush)
        {
            if (canvas == null)
            {
                throw new ArgumentNullException(nameof(canvas));
            }

            if (scale == null)
            {
                throw new ArgumentNullException(nameof(scale));
            }

            if (intervals == null)
            {
                throw new ArgumentNullException(nameof(intervals));
            }

            if (options == null)
            {
                throw new ArgumentNullException(nameof(options));
            }

            if (font == null)
            {
                throw new ArgumentNullException(nameof(font));
            }

            for (int index = 0; index < intervals.Count; index++)
            {
                if (intervals[index] == null)
                {
                    throw new ArgumentNullException(nameof(intervals), "时间区间集合不能包含 null。");
                }
            }

            RectF bounds = scale.ScreenBounds;
            if (options.HeaderHeight >= bounds.Height)
            {
                throw new ArgumentOutOfRangeException(nameof(options), options.HeaderHeight, "时间轴标题区高度必须小于总高度。");
            }

            RectF plotArea = new RectF(
                bounds.X,
                bounds.Y + options.HeaderHeight,
                bounds.Width,
                bounds.Height - options.HeaderHeight);
            AxisTickSet ticks = TimelineTicks.Generate(scale.Minimum, scale.Maximum, options.TickCount);

            canvas.FillRectangle(bounds, options.BackgroundColor);
            canvas.FillRectangle(new RectF(bounds.X, bounds.Y, bounds.Width, options.HeaderHeight), options.HeaderBackgroundColor);
            canvas.FillRectangle(plotArea, options.PlotBackgroundColor);

            int ticksDrawn = 0;
            int intervalsDrawn = 0;
            int intervalsCulled = 0;
            int visibleLaneMaximum = -1;
            bool brushDrawn = false;
            RectF? brushRectangle = null;

            canvas.PushClip(bounds);
            try
            {
                DrawTicks(canvas, bounds, plotArea, scale, ticks, options, font);
                ticksDrawn = ticks.Values.Count;

                for (int index = 0; index < intervals.Count; index++)
                {
                    TimelineInterval interval = intervals[index];
                    if (DrawInterval(canvas, plotArea, scale, interval, options, font))
                    {
                        intervalsDrawn = intervalsDrawn + 1;
                        if (interval.Lane > visibleLaneMaximum)
                        {
                            visibleLaneMaximum = interval.Lane;
                        }
                    }
                    else
                    {
                        intervalsCulled = intervalsCulled + 1;
                    }
                }

                canvas.DrawLine(
                    new Vector2(bounds.X, plotArea.Y),
                    new Vector2(bounds.Right, plotArea.Y),
                    options.IntervalBorderThickness > 0.0f ? options.IntervalBorderThickness : 1.0f,
                    options.AxisColor);
                canvas.DrawLine(
                    new Vector2(bounds.X, bounds.Bottom),
                    new Vector2(bounds.Right, bounds.Bottom),
                    1.0f,
                    options.AxisColor);

                if (brush != null)
                {
                    brushRectangle = DrawBrush(canvas, scale, brush, plotArea, options);
                    brushDrawn = true;
                }
            }
            finally
            {
                canvas.PopClip();
            }

            TimelineRenderStats stats = new TimelineRenderStats(
                ticksDrawn,
                intervalsDrawn,
                intervalsCulled,
                visibleLaneMaximum + 1,
                brushDrawn);
            return new TimelineRenderResult(scale, ticks, plotArea, brushRectangle, stats);
        }

        /// <summary>绘制时间刻度和网格。</summary>
        private static void DrawTicks(
            Canvas canvas,
            RectF bounds,
            RectF plotArea,
            TimelineScale scale,
            AxisTickSet ticks,
            Timeline2DOptions options,
            IFont font)
        {
            for (int index = 0; index < ticks.Values.Count; index++)
            {
                double value = ticks.Values[index];
                float x = scale.TimeToX(value);
                if (options.ShowGrid)
                {
                    canvas.DrawLine(
                        new Vector2(x, plotArea.Y),
                        new Vector2(x, plotArea.Bottom),
                        1.0f,
                        options.GridColor);
                }

                canvas.DrawLine(
                    new Vector2(x, plotArea.Y - 6.0f),
                    new Vector2(x, plotArea.Y),
                    1.0f,
                    options.AxisColor);
                string label = AxisTickFormatter.Format(value, ticks);
                Vector2 size = font.MeasureText(label);
                float labelX = x - size.X * 0.5f;
                if (labelX < bounds.X)
                {
                    labelX = bounds.X;
                }
                else if (labelX + size.X > bounds.Right)
                {
                    labelX = bounds.Right - size.X;
                }

                canvas.DrawText(label, new Vector2(labelX, bounds.Y + 5.0f), font, options.TextColor);
            }
        }

        /// <summary>绘制一个时间区间，返回是否实际可见。</summary>
        private static bool DrawInterval(
            Canvas canvas,
            RectF plotArea,
            TimelineScale scale,
            TimelineInterval interval,
            Timeline2DOptions options,
            IFont font)
        {
            if (interval.End < scale.Minimum || interval.Start > scale.Maximum)
            {
                return false;
            }

            float laneTop = plotArea.Y + interval.Lane * options.LaneHeight;
            if (laneTop >= plotArea.Bottom)
            {
                return false;
            }

            double visibleStart = Math.Max(interval.Start, scale.Minimum);
            double visibleEnd = Math.Min(interval.End, scale.Maximum);
            float left = scale.TimeToX(visibleStart);
            float right = scale.TimeToX(visibleEnd);
            if (right < left)
            {
                float temporary = left;
                left = right;
                right = temporary;
            }

            if (left < plotArea.X)
            {
                left = plotArea.X;
            }

            if (right > plotArea.Right)
            {
                right = plotArea.Right;
            }

            if (right < plotArea.X || left > plotArea.Right)
            {
                return false;
            }

            float width = right - left;
            if (width < 1.0f)
            {
                width = 1.0f;
                if (left + width > plotArea.Right)
                {
                    left = plotArea.Right - width;
                }
            }

            float gap = MathF.Min(options.LaneGap, options.LaneHeight * 0.5f);
            float top = laneTop + gap * 0.5f;
            float height = MathF.Min(options.LaneHeight - gap, plotArea.Bottom - top);
            if (width <= 0.0f || height <= 0.0f)
            {
                return false;
            }

            RectF rectangle = new RectF(left, top, width, height);
            canvas.FillRectangle(rectangle, interval.Color);
            if (options.IntervalBorderThickness > 0.0f)
            {
                canvas.DrawRectangle(rectangle, options.IntervalBorderThickness, options.IntervalBorderColor);
            }

            if (options.ShowLabels && string.IsNullOrEmpty(interval.Label) == false)
            {
                Vector2 textSize = font.MeasureText(interval.Label);
                if (textSize.X + 8.0f <= rectangle.Width)
                {
                    canvas.DrawText(
                        interval.Label,
                        new Vector2(rectangle.X + 4.0f, rectangle.Y + (rectangle.Height - textSize.Y) * 0.5f),
                        font,
                        options.TextColor);
                }
            }

            return true;
        }

        /// <summary>绘制刷选填充、边框和两侧手柄。</summary>
        private static RectF DrawBrush(
            Canvas canvas,
            TimelineScale scale,
            TimelineBrush brush,
            RectF plotArea,
            Timeline2DOptions options)
        {
            RectF rectangle = TimelineInteraction.BrushToRectangle(scale, brush, plotArea);
            canvas.FillRectangle(rectangle, options.BrushFillColor);
            if (options.BrushBorderThickness > 0.0f)
            {
                canvas.DrawRectangle(rectangle, options.BrushBorderThickness, options.BrushBorderColor);
            }

            float handleWidth = MathF.Min(options.BrushHandleWidth, rectangle.Width * 0.5f);
            if (handleWidth > 0.0f)
            {
                RectF leftHandle = new RectF(rectangle.X, rectangle.Y, handleWidth, rectangle.Height);
                RectF rightHandle = new RectF(rectangle.Right - handleWidth, rectangle.Y, handleWidth, rectangle.Height);
                canvas.FillRectangle(leftHandle, options.BrushBorderColor);
                canvas.FillRectangle(rightHandle, options.BrushBorderColor);
            }

            return rectangle;
        }
    }
}