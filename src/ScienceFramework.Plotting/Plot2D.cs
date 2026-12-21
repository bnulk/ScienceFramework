using System;
using System.Collections.Generic;
using System.Numerics;
using ScienceFramework.Core;
using ScienceFramework.Graphics;

namespace ScienceFramework.Plotting
{
    /// <summary>
    /// 基于 Canvas 的二维科研图表：坐标轴、nice-number 刻度、线性/对数坐标、
    /// 折线、散点与图例。Plot2D 不依赖 UI，可直接用于窗口、离屏或导出后端。
    /// </summary>
    public static class Plot2D
    {
        private const float LeftMargin = 72.0f;
        private const float RightMargin = 18.0f;
        private const float BottomMargin = 52.0f;
        private const float BasicTopMargin = 18.0f;
        private const float TitleMargin = 34.0f;

        /// <summary>绘制二维图表。</summary>
        /// <param name="canvas">画布。</param>
        /// <param name="bounds">图表边界。</param>
        /// <param name="series">数据系列。</param>
        /// <param name="options">坐标轴和视觉选项。</param>
        /// <param name="font">文字字体。</param>
        /// <returns>实际绘图区和刻度。</returns>
        /// <exception cref="ArgumentNullException">引用参数为 null 时抛出。</exception>
        /// <exception cref="ArgumentOutOfRangeException">边界或对数数据非法时抛出。</exception>
        public static PlotRenderResult Draw(
            Canvas canvas,
            RectF bounds,
            IReadOnlyList<PlotSeries> series,
            Plot2DOptions options,
            IFont font)
        {
            if (canvas == null)
            {
                throw new ArgumentNullException(nameof(canvas));
            }

            if (series == null)
            {
                throw new ArgumentNullException(nameof(series));
            }

            if (options == null)
            {
                throw new ArgumentNullException(nameof(options));
            }

            if (font == null)
            {
                throw new ArgumentNullException(nameof(font));
            }

            if (bounds.Width <= 0.0f || bounds.Height <= 0.0f)
            {
                throw new ArgumentOutOfRangeException(nameof(bounds), bounds, "图表宽高必须大于 0。");
            }

            ValidateSeries(series, options);
            double dataXMinimum;
            double dataXMaximum;
            double dataYMinimum;
            double dataYMaximum;
            FindDataBounds(series, out dataXMinimum, out dataXMaximum, out dataYMinimum, out dataYMaximum);

            AxisTickSet xTicks = ResolveTicks(
                options.XMinimum,
                options.XMaximum,
                dataXMinimum,
                dataXMaximum,
                options.XScale,
                options.XTickCount,
                "X");
            AxisTickSet yTicks = ResolveTicks(
                options.YMinimum,
                options.YMaximum,
                dataYMinimum,
                dataYMaximum,
                options.YScale,
                options.YTickCount,
                "Y");

            float topMargin = string.IsNullOrEmpty(options.Title) ? BasicTopMargin : TitleMargin;
            RectF plotArea = new RectF(
                bounds.X + LeftMargin,
                bounds.Y + topMargin,
                MathF.Max(1.0f, bounds.Width - LeftMargin - RightMargin),
                MathF.Max(1.0f, bounds.Height - topMargin - BottomMargin));

            canvas.FillRectangle(bounds, options.Background);
            canvas.FillRectangle(plotArea, options.PlotBackground);
            canvas.DrawRectangle(plotArea, 1.0f, options.AxisColor);
            DrawTitleAndAxisLabels(canvas, bounds, plotArea, options, font);
            DrawTicksAndGrid(canvas, plotArea, xTicks, yTicks, options, font);
            DrawSeries(canvas, plotArea, series, options, xTicks, yTicks);
            canvas.DrawLine(
                new Vector2(plotArea.X, plotArea.Bottom),
                new Vector2(plotArea.Right, plotArea.Bottom),
                1.0f,
                options.AxisColor);
            canvas.DrawLine(
                new Vector2(plotArea.X, plotArea.Y),
                new Vector2(plotArea.X, plotArea.Bottom),
                1.0f,
                options.AxisColor);
            if (options.ShowLegend)
            {
                DrawLegend(canvas, plotArea, series, options, font);
            }

            return new PlotRenderResult(plotArea, xTicks, yTicks);
        }

        /// <summary>验证对数轴数据全部为正。</summary>
        private static void ValidateSeries(IReadOnlyList<PlotSeries> series, Plot2DOptions options)
        {
            for (int seriesIndex = 0; seriesIndex < series.Count; seriesIndex++)
            {
                PlotSeries current = series[seriesIndex];
                if (current == null)
                {
                    throw new ArgumentException("数据系列不能包含 null。", nameof(series));
                }

                for (int pointIndex = 0; pointIndex < current.Points.Count; pointIndex++)
                {
                    Vector2 point = current.Points[pointIndex];
                    if (options.XScale == PlotScale.Logarithmic && point.X <= 0.0f)
                    {
                        throw new ArgumentOutOfRangeException(nameof(series), point.X, "对数 X 轴数据必须大于 0。");
                    }

                    if (options.YScale == PlotScale.Logarithmic && point.Y <= 0.0f)
                    {
                        throw new ArgumentOutOfRangeException(nameof(series), point.Y, "对数 Y 轴数据必须大于 0。");
                    }
                }
            }
        }

        /// <summary>收集所有系列的数据边界。</summary>
        private static void FindDataBounds(
            IReadOnlyList<PlotSeries> series,
            out double xMinimum,
            out double xMaximum,
            out double yMinimum,
            out double yMaximum)
        {
            xMinimum = double.PositiveInfinity;
            xMaximum = double.NegativeInfinity;
            yMinimum = double.PositiveInfinity;
            yMaximum = double.NegativeInfinity;
            for (int seriesIndex = 0; seriesIndex < series.Count; seriesIndex++)
            {
                PlotSeries current = series[seriesIndex];
                for (int pointIndex = 0; pointIndex < current.Points.Count; pointIndex++)
                {
                    Vector2 point = current.Points[pointIndex];
                    xMinimum = Math.Min(xMinimum, point.X);
                    xMaximum = Math.Max(xMaximum, point.X);
                    yMinimum = Math.Min(yMinimum, point.Y);
                    yMaximum = Math.Max(yMaximum, point.Y);
                }
            }
        }
        /// <summary>解析显式或自动轴范围并生成刻度。</summary>
        private static AxisTickSet ResolveTicks(
            double? explicitMinimum,
            double? explicitMaximum,
            double dataMinimum,
            double dataMaximum,
            PlotScale scale,
            int desiredTickCount,
            string axisName)
        {
            double minimum = explicitMinimum.HasValue ? explicitMinimum.Value : dataMinimum;
            double maximum = explicitMaximum.HasValue ? explicitMaximum.Value : dataMaximum;
            if (double.IsFinite(minimum) == false)
            {
                minimum = scale == PlotScale.Logarithmic ? 1.0 : 0.0;
            }

            if (double.IsFinite(maximum) == false)
            {
                maximum = scale == PlotScale.Logarithmic ? 10.0 : 1.0;
            }

            if (maximum < minimum)
            {
                throw new ArgumentOutOfRangeException(nameof(explicitMaximum), maximum, axisName + " 轴最大值不能小于最小值。");
            }

            if (maximum == minimum)
            {
                if (scale == PlotScale.Logarithmic)
                {
                    if (minimum <= 0.0)
                    {
                        throw new ArgumentOutOfRangeException(nameof(explicitMinimum), minimum, axisName + " 对数轴必须为正值。");
                    }

                    minimum = minimum * 0.5;
                    maximum = maximum * 2.0;
                }
                else
                {
                    double padding = Math.Max(Math.Abs(minimum) * 0.1, 1.0);
                    minimum = minimum - padding;
                    maximum = maximum + padding;
                }
            }

            if (scale == PlotScale.Logarithmic)
            {
                if (minimum <= 0.0)
                {
                    throw new ArgumentOutOfRangeException(nameof(explicitMinimum), minimum, axisName + " 对数轴必须为正值。");
                }

                AxisTickSet logTicks = LogarithmicTicks.Generate(minimum, maximum, desiredTickCount);
                if (explicitMinimum.HasValue || explicitMaximum.HasValue)
                {
                    return FilterExplicitTicks(minimum, maximum, logTicks);
                }

                return logTicks;
            }

            AxisTickSet linearTicks = NiceNumberTicks.GenerateLinear(minimum, maximum, desiredTickCount);
            if (explicitMinimum.HasValue || explicitMaximum.HasValue)
            {
                return FilterExplicitTicks(minimum, maximum, linearTicks);
            }

            return linearTicks;
        }

        /// <summary>显式边界时只保留范围内的 nice 刻度。</summary>
        private static AxisTickSet FilterExplicitTicks(double minimum, double maximum, AxisTickSet baseTicks)
        {
            List<double> values = new List<double>(baseTicks.Values.Count + 2);
            for (int index = 0; index < baseTicks.Values.Count; index++)
            {
                double value = baseTicks.Values[index];
                if (value >= minimum && value <= maximum)
                {
                    values.Add(value);
                }
            }

            if (values.Count < 2)
            {
                values.Clear();
                values.Add(minimum);
                values.Add(maximum);
            }

            return new AxisTickSet(minimum, maximum, baseTicks.Step, baseTicks.Logarithmic, values);
        }
        /// <summary>绘制标题和轴标题。</summary>
        private static void DrawTitleAndAxisLabels(
            Canvas canvas,
            RectF bounds,
            RectF plotArea,
            Plot2DOptions options,
            IFont font)
        {
            if (string.IsNullOrEmpty(options.Title) == false)
            {
                Vector2 size = font.MeasureText(options.Title);
                float x = bounds.X + (bounds.Width - size.X) * 0.5f;
                canvas.DrawText(options.Title, new Vector2(x, bounds.Y + 8.0f), font, options.TextColor);
            }

            if (string.IsNullOrEmpty(options.XAxisTitle) == false)
            {
                Vector2 size = font.MeasureText(options.XAxisTitle);
                float x = plotArea.X + (plotArea.Width - size.X) * 0.5f;
                float y = bounds.Bottom - size.Y - 4.0f;
                canvas.DrawText(options.XAxisTitle, new Vector2(x, y), font, options.TextColor);
            }

            if (string.IsNullOrEmpty(options.YAxisTitle) == false)
            {
                canvas.DrawText(options.YAxisTitle, new Vector2(bounds.X + 4.0f, bounds.Y + 4.0f), font, options.TextColor);
            }
        }

        /// <summary>绘制刻度、网格和刻度文字。</summary>
        private static void DrawTicksAndGrid(
            Canvas canvas,
            RectF plotArea,
            AxisTickSet xTicks,
            AxisTickSet yTicks,
            Plot2DOptions options,
            IFont font)
        {
            for (int index = 0; index < xTicks.Values.Count; index++)
            {
                double value = xTicks.Values[index];
                float x = MapX(value, plotArea, xTicks, options.XScale);
                if (options.ShowGrid)
                {
                    canvas.DrawLine(
                        new Vector2(x, plotArea.Y),
                        new Vector2(x, plotArea.Bottom),
                        1.0f,
                        options.GridColor);
                }

                canvas.DrawLine(
                    new Vector2(x, plotArea.Bottom),
                    new Vector2(x, plotArea.Bottom + 4.0f),
                    1.0f,
                    options.AxisColor);
                string label = AxisTickFormatter.Format(value, xTicks);
                Vector2 size = font.MeasureText(label);
                canvas.DrawText(
                    label,
                    new Vector2(x - size.X * 0.5f, plotArea.Bottom + 7.0f),
                    font,
                    options.TextColor);
            }

            for (int index = 0; index < yTicks.Values.Count; index++)
            {
                double value = yTicks.Values[index];
                float y = MapY(value, plotArea, yTicks, options.YScale);
                if (options.ShowGrid)
                {
                    canvas.DrawLine(
                        new Vector2(plotArea.X, y),
                        new Vector2(plotArea.Right, y),
                        1.0f,
                        options.GridColor);
                }

                canvas.DrawLine(
                    new Vector2(plotArea.X - 4.0f, y),
                    new Vector2(plotArea.X, y),
                    1.0f,
                    options.AxisColor);
                string label = AxisTickFormatter.Format(value, yTicks);
                Vector2 size = font.MeasureText(label);
                canvas.DrawText(
                    label,
                    new Vector2(plotArea.X - size.X - 7.0f, y - size.Y * 0.5f),
                    font,
                    options.TextColor);
            }
        }
        /// <summary>绘制全部数据系列。</summary>
        private static void DrawSeries(
            Canvas canvas,
            RectF plotArea,
            IReadOnlyList<PlotSeries> series,
            Plot2DOptions options,
            AxisTickSet xTicks,
            AxisTickSet yTicks)
        {
            canvas.PushClip(plotArea);
            try
            {
                for (int seriesIndex = 0; seriesIndex < series.Count; seriesIndex++)
                {
                    PlotSeries current = series[seriesIndex];
                    if (current.Kind == PlotSeriesKind.Line)
                    {
                        DrawLineSeries(canvas, plotArea, current, options, xTicks, yTicks);
                    }
                    else
                    {
                        for (int pointIndex = 0; pointIndex < current.Points.Count; pointIndex++)
                        {
                            Vector2 screen = MapPoint(current.Points[pointIndex], plotArea, xTicks, yTicks, options);
                            canvas.FillCircle(screen, current.MarkerRadius, current.Color);
                        }
                    }
                }
            }
            finally
            {
                canvas.PopClip();
            }
        }

        /// <summary>绘制一条折线；单点系列用标记显示。</summary>
        private static void DrawLineSeries(
            Canvas canvas,
            RectF plotArea,
            PlotSeries series,
            Plot2DOptions options,
            AxisTickSet xTicks,
            AxisTickSet yTicks)
        {
            if (series.Points.Count == 0)
            {
                return;
            }

            if (series.Points.Count == 1)
            {
                Vector2 only = MapPoint(series.Points[0], plotArea, xTicks, yTicks, options);
                canvas.FillCircle(only, series.MarkerRadius, series.Color);
                return;
            }

            Vector2[] points = new Vector2[series.Points.Count];
            for (int index = 0; index < series.Points.Count; index++)
            {
                points[index] = MapPoint(series.Points[index], plotArea, xTicks, yTicks, options);
            }

            canvas.DrawPolyline(points, series.LineThickness, series.Color, false);
        }

        /// <summary>把数据点转换为屏幕坐标。</summary>
        private static Vector2 MapPoint(
            Vector2 point,
            RectF plotArea,
            AxisTickSet xTicks,
            AxisTickSet yTicks,
            Plot2DOptions options)
        {
            float x = MapX(point.X, plotArea, xTicks, options.XScale);
            float y = MapY(point.Y, plotArea, yTicks, options.YScale);
            return new Vector2(x, y);
        }

        /// <summary>把 X 数据值转换为屏幕 X。</summary>
        private static float MapX(double value, RectF plotArea, AxisTickSet ticks, PlotScale scale)
        {
            double parameter = PlotScaleMath.Normalize(value, ticks, scale);
            return plotArea.X + (float)parameter * plotArea.Width;
        }

        /// <summary>把 Y 数据值转换为屏幕 Y。</summary>
        private static float MapY(double value, RectF plotArea, AxisTickSet ticks, PlotScale scale)
        {
            double parameter = PlotScaleMath.Normalize(value, ticks, scale);
            return plotArea.Bottom - (float)parameter * plotArea.Height;
        }

        /// <summary>在绘图区右上角绘制图例。</summary>
        private static void DrawLegend(
            Canvas canvas,
            RectF plotArea,
            IReadOnlyList<PlotSeries> series,
            Plot2DOptions options,
            IFont font)
        {
            int labeledCount = 0;
            float maximumTextWidth = 0.0f;
            for (int index = 0; index < series.Count; index++)
            {
                if (string.IsNullOrEmpty(series[index].Label) == false)
                {
                    labeledCount = labeledCount + 1;
                    maximumTextWidth = MathF.Max(maximumTextWidth, font.MeasureText(series[index].Label).X);
                }
            }

            if (labeledCount == 0)
            {
                return;
            }

            float rowHeight = MathF.Max(font.MeasureText("Ag").Y + 4.0f, 18.0f);
            float padding = 8.0f;
            float width = MathF.Min(plotArea.Width - 16.0f, maximumTextWidth + 50.0f);
            float height = labeledCount * rowHeight + padding * 2.0f;
            if (width < 60.0f || height > plotArea.Height - 16.0f)
            {
                return;
            }

            RectF legend = new RectF(
                plotArea.Right - width - 8.0f,
                plotArea.Y + 8.0f,
                width,
                height);
            canvas.FillRectangle(legend, options.LegendBackground);
            canvas.DrawRectangle(legend, 1.0f, options.AxisColor);
            float rowY = legend.Y + padding;
            for (int index = 0; index < series.Count; index++)
            {
                PlotSeries current = series[index];
                if (string.IsNullOrEmpty(current.Label))
                {
                    continue;
                }

                float centerY = rowY + rowHeight * 0.5f;
                float sampleStart = legend.X + padding;
                float sampleEnd = sampleStart + 20.0f;
                if (current.Kind == PlotSeriesKind.Line)
                {
                    canvas.DrawLine(
                        new Vector2(sampleStart, centerY),
                        new Vector2(sampleEnd, centerY),
                        current.LineThickness,
                        current.Color);
                }
                else
                {
                    canvas.FillCircle(
                        new Vector2((sampleStart + sampleEnd) * 0.5f, centerY),
                        MathF.Min(current.MarkerRadius, rowHeight * 0.4f),
                        current.Color);
                }

                Vector2 textSize = font.MeasureText(current.Label);
                canvas.DrawText(
                    current.Label,
                    new Vector2(sampleEnd + 6.0f, rowY + (rowHeight - textSize.Y) * 0.5f),
                    font,
                    options.TextColor);
                rowY = rowY + rowHeight;
            }
        }
    }
}
