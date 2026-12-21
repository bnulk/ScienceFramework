using System;
using System.Collections.Generic;
using System.Numerics;
using ScienceFramework.Core;

namespace ScienceFramework.Plotting
{
    /// <summary>
    /// 多边形图层的归一化投影空间网格索引。
    /// <para>
    /// 每个多边形按其投影包围盒插入网格；视口查询只遍历相交网格并通过访问标记
    /// 去重。索引只缓存投影后的包围盒，不复制原始地理坐标。
    /// </para>
    /// </summary>
    internal sealed class MapPolygonSpatialIndex
    {
        private readonly IReadOnlyList<MapPolygonFeature> features;
        private readonly IMapProjection projection;
        private readonly int cellsPerAxis;
        private readonly List<int>[] cells;
        private readonly float[] minimumX;
        private readonly float[] maximumX;
        private readonly float[] minimumY;
        private readonly float[] maximumY;
        private readonly int[] visitMarks;
        private int querySerial;

        /// <summary>创建并构建多边形空间索引。</summary>
        /// <param name="features">多边形要素。</param>
        /// <param name="projection">用于投影包围盒的投影。</param>
        /// <param name="cellsPerAxis">每轴网格数量。</param>
        /// <exception cref="ArgumentNullException">引用参数为 null 时抛出。</exception>
        /// <exception cref="ArgumentOutOfRangeException">网格数量非法时抛出。</exception>
        public MapPolygonSpatialIndex(
            IReadOnlyList<MapPolygonFeature> features,
            IMapProjection projection,
            int cellsPerAxis)
        {
            if (features == null)
            {
                throw new ArgumentNullException(nameof(features));
            }

            if (projection == null)
            {
                throw new ArgumentNullException(nameof(projection));
            }

            if (cellsPerAxis < 1 || cellsPerAxis > 512)
            {
                throw new ArgumentOutOfRangeException(nameof(cellsPerAxis), cellsPerAxis, "空间索引网格数量必须在 1 到 512 之间。");
            }

            this.features = features;
            this.projection = projection;
            this.cellsPerAxis = cellsPerAxis;
            this.cells = new List<int>[cellsPerAxis * cellsPerAxis];
            for (int index = 0; index < this.cells.Length; index++)
            {
                this.cells[index] = new List<int>();
            }

            this.minimumX = new float[features.Count];
            this.maximumX = new float[features.Count];
            this.minimumY = new float[features.Count];
            this.maximumY = new float[features.Count];
            this.visitMarks = new int[features.Count];
            this.querySerial = 0;
            this.Build();
        }

        /// <summary>索引使用的投影。</summary>
        public IMapProjection Projection
        {
            get
            {
                return this.projection;
            }
        }

        /// <summary>查询与视口相交的多边形，清空并填充目标列表。</summary>
        /// <param name="viewport">地图视口。</param>
        /// <param name="output">查询结果列表。</param>
        /// <exception cref="ArgumentNullException">引用参数为 null 时抛出。</exception>
        public void QueryVisibleFeatures(MapViewport viewport, List<MapPolygonFeature> output)
        {
            if (viewport == null)
            {
                throw new ArgumentNullException(nameof(viewport));
            }

            if (output == null)
            {
                throw new ArgumentNullException(nameof(output));
            }

            output.Clear();
            if (this.features.Count == 0)
            {
                return;
            }

            RectF screenBounds = viewport.ScreenBounds;
            Vector2 first = viewport.ScreenToProjected(new Vector2(screenBounds.X, screenBounds.Y));
            Vector2 second = viewport.ScreenToProjected(new Vector2(screenBounds.Right, screenBounds.Bottom));
            float queryMinimumX = MathF.Min(first.X, second.X);
            float queryMaximumX = MathF.Max(first.X, second.X);
            float queryMinimumY = MathF.Min(first.Y, second.Y);
            float queryMaximumY = MathF.Max(first.Y, second.Y);
            if (queryMaximumX < -1.0f || queryMinimumX > 1.0f || queryMaximumY < -1.0f || queryMinimumY > 1.0f)
            {
                return;
            }

            if (queryMinimumX < -1.0f)
            {
                queryMinimumX = -1.0f;
            }

            if (queryMaximumX > 1.0f)
            {
                queryMaximumX = 1.0f;
            }

            if (queryMinimumY < -1.0f)
            {
                queryMinimumY = -1.0f;
            }

            if (queryMaximumY > 1.0f)
            {
                queryMaximumY = 1.0f;
            }

            int minimumCellX = this.ToCell(queryMinimumX);
            int maximumCellX = this.ToCell(queryMaximumX);
            int minimumCellY = this.ToCell(queryMinimumY);
            int maximumCellY = this.ToCell(queryMaximumY);
            this.querySerial = this.querySerial + 1;
            if (this.querySerial == int.MaxValue)
            {
                for (int index = 0; index < this.visitMarks.Length; index++)
                {
                    this.visitMarks[index] = 0;
                }

                this.querySerial = 1;
            }

            for (int cellY = minimumCellY; cellY <= maximumCellY; cellY++)
            {
                for (int cellX = minimumCellX; cellX <= maximumCellX; cellX++)
                {
                    int cellIndex = cellY * this.cellsPerAxis + cellX;
                    List<int> bucket = this.cells[cellIndex];
                    for (int bucketIndex = 0; bucketIndex < bucket.Count; bucketIndex++)
                    {
                        int featureIndex = bucket[bucketIndex];
                        if (this.visitMarks[featureIndex] == this.querySerial)
                        {
                            continue;
                        }

                        this.visitMarks[featureIndex] = this.querySerial;
                        if (this.maximumX[featureIndex] < queryMinimumX
                            || this.minimumX[featureIndex] > queryMaximumX
                            || this.maximumY[featureIndex] < queryMinimumY
                            || this.minimumY[featureIndex] > queryMaximumY)
                        {
                            continue;
                        }

                        output.Add(this.features[featureIndex]);
                    }
                }
            }
        }

        /// <summary>计算所有多边形的投影包围盒并插入网格。</summary>
        private void Build()
        {
            for (int featureIndex = 0; featureIndex < this.features.Count; featureIndex++)
            {
                MapPolygonFeature feature = this.features[featureIndex];
                float featureMinimumX = float.PositiveInfinity;
                float featureMaximumX = float.NegativeInfinity;
                float featureMinimumY = float.PositiveInfinity;
                float featureMaximumY = float.NegativeInfinity;
                for (int pointIndex = 0; pointIndex < feature.Ring.Count; pointIndex++)
                {
                    Vector2 point = this.projection.Project(feature.Ring[pointIndex]);
                    if (point.X < featureMinimumX)
                    {
                        featureMinimumX = point.X;
                    }

                    if (point.X > featureMaximumX)
                    {
                        featureMaximumX = point.X;
                    }

                    if (point.Y < featureMinimumY)
                    {
                        featureMinimumY = point.Y;
                    }

                    if (point.Y > featureMaximumY)
                    {
                        featureMaximumY = point.Y;
                    }
                }

                this.minimumX[featureIndex] = featureMinimumX;
                this.maximumX[featureIndex] = featureMaximumX;
                this.minimumY[featureIndex] = featureMinimumY;
                this.maximumY[featureIndex] = featureMaximumY;
                int minimumCellX = this.ToCell(featureMinimumX);
                int maximumCellX = this.ToCell(featureMaximumX);
                int minimumCellY = this.ToCell(featureMinimumY);
                int maximumCellY = this.ToCell(featureMaximumY);
                for (int cellY = minimumCellY; cellY <= maximumCellY; cellY++)
                {
                    for (int cellX = minimumCellX; cellX <= maximumCellX; cellX++)
                    {
                        int cellIndex = cellY * this.cellsPerAxis + cellX;
                        this.cells[cellIndex].Add(featureIndex);
                    }
                }
            }
        }

        /// <summary>把归一化坐标转换为网格索引。</summary>
        private int ToCell(float value)
        {
            double normalized = ((double)value + 1.0) * 0.5;
            int cell = (int)Math.Floor(normalized * this.cellsPerAxis);
            if (cell < 0)
            {
                return 0;
            }

            if (cell >= this.cellsPerAxis)
            {
                return this.cellsPerAxis - 1;
            }

            return cell;
        }
    }
}