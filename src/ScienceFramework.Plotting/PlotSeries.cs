using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Numerics;
using ScienceFramework.Core;

namespace ScienceFramework.Plotting
{
    /// <summary>Plot2D 中的一条折线或散点系列。</summary>
    public sealed class PlotSeries
    {
        private readonly string label;
        private readonly Color color;
        private readonly PlotSeriesKind kind;
        private readonly float lineThickness;
        private readonly float markerRadius;
        private readonly ReadOnlyCollection<Vector2> points;

        /// <summary>创建数据系列并复制点列表。</summary>
        /// <param name="label">图例文字，可为空串。</param>
        /// <param name="color">系列颜色。</param>
        /// <param name="kind">折线或散点。</param>
        /// <param name="points">数据点。</param>
        /// <param name="lineThickness">折线宽度。</param>
        /// <param name="markerRadius">散点半径。</param>
        /// <exception cref="ArgumentNullException">标签或点列表为 null 时抛出。</exception>
        /// <exception cref="ArgumentOutOfRangeException">线宽、半径或坐标非法时抛出。</exception>
        public PlotSeries(
            string label,
            Color color,
            PlotSeriesKind kind,
            IReadOnlyList<Vector2> points,
            float lineThickness,
            float markerRadius)
        {
            if (label == null)
            {
                throw new ArgumentNullException(nameof(label));
            }

            if (points == null)
            {
                throw new ArgumentNullException(nameof(points));
            }

            if (float.IsFinite(lineThickness) == false || lineThickness <= 0.0f)
            {
                throw new ArgumentOutOfRangeException(nameof(lineThickness), lineThickness, "折线宽度必须是正有限值。");
            }

            if (float.IsFinite(markerRadius) == false || markerRadius <= 0.0f)
            {
                throw new ArgumentOutOfRangeException(nameof(markerRadius), markerRadius, "散点半径必须是正有限值。");
            }

            if (kind != PlotSeriesKind.Line && kind != PlotSeriesKind.Scatter)
            {
                throw new ArgumentOutOfRangeException(nameof(kind), kind, "未知系列类型。");
            }

            List<Vector2> copied = new List<Vector2>(points.Count);
            for (int index = 0; index < points.Count; index++)
            {
                Vector2 point = points[index];
                if (float.IsFinite(point.X) == false || float.IsFinite(point.Y) == false)
                {
                    throw new ArgumentException("系列坐标必须全部为有限值。", nameof(points));
                }

                copied.Add(point);
            }

            this.label = label;
            this.color = color;
            this.kind = kind;
            this.lineThickness = lineThickness;
            this.markerRadius = markerRadius;
            this.points = new ReadOnlyCollection<Vector2>(copied);
        }

        /// <summary>图例文字。</summary>
        public string Label
        {
            get
            {
                return this.label;
            }
        }

        /// <summary>系列颜色。</summary>
        public Color Color
        {
            get
            {
                return this.color;
            }
        }

        /// <summary>折线或散点。</summary>
        public PlotSeriesKind Kind
        {
            get
            {
                return this.kind;
            }
        }

        /// <summary>折线宽度。</summary>
        public float LineThickness
        {
            get
            {
                return this.lineThickness;
            }
        }

        /// <summary>散点半径。</summary>
        public float MarkerRadius
        {
            get
            {
                return this.markerRadius;
            }
        }

        /// <summary>只读数据点列表。</summary>
        public IReadOnlyList<Vector2> Points
        {
            get
            {
                return this.points;
            }
        }
    }
}
