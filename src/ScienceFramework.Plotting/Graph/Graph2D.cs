using System;
using System.Collections.Generic;
using System.Numerics;
using ScienceFramework.Core;
using ScienceFramework.Graphics;

namespace ScienceFramework.Plotting
{
    /// <summary>
    /// 基于 Canvas 的图渲染器。根据节点规模自动选择 Full、Reduced 或 Aggregated LOD；
    /// 大图聚合只改变绘制表示，不修改原始节点和边。
    /// </summary>
    public static class Graph2D
    {
        /// <summary>绘制图并返回拟合视口和 LOD 统计。</summary>
        /// <param name="canvas">画布。</param>
        /// <param name="bounds">屏幕边界。</param>
        /// <param name="graph">图。</param>
        /// <param name="options">颜色、尺寸和 LOD 阈值。</param>
        /// <param name="font">标签字体。</param>
        /// <returns>绘制结果。</returns>
        /// <exception cref="ArgumentNullException">引用参数为 null 时抛出。</exception>
        /// <exception cref="ArgumentOutOfRangeException">边界非法时抛出。</exception>
        public static GraphRenderResult Draw(
            Canvas canvas,
            RectF bounds,
            Graph graph,
            Graph2DOptions options,
            IFont font)
        {
            if (canvas == null)
            {
                throw new ArgumentNullException(nameof(canvas));
            }

            if (graph == null)
            {
                throw new ArgumentNullException(nameof(graph));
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
                throw new ArgumentOutOfRangeException(nameof(bounds), bounds, "图边界宽高必须大于 0。");
            }

            GraphViewport viewport = GraphViewport.Fit(graph, bounds, options.Padding);
            GraphLevelOfDetail level;
            if (graph.NodeCount <= options.FullDetailNodeLimit)
            {
                level = GraphLevelOfDetail.Full;
            }
            else if (graph.NodeCount <= options.NodeRenderingBudget)
            {
                level = GraphLevelOfDetail.Reduced;
            }
            else
            {
                level = GraphLevelOfDetail.Aggregated;
            }

            canvas.FillRectangle(bounds, options.BackgroundColor);
            canvas.PushClip(bounds);
            int edgesDrawn;
            int nodesDrawn;
            try
            {
                edgesDrawn = DrawEdges(canvas, graph, viewport, options);
                if (level == GraphLevelOfDetail.Aggregated)
                {
                    nodesDrawn = DrawAggregatedNodes(canvas, graph, viewport, options);
                }
                else
                {
                    nodesDrawn = DrawStandardNodes(canvas, graph, viewport, options, font, level);
                }
            }
            finally
            {
                canvas.PopClip();
            }

            GraphRenderStats stats = new GraphRenderStats(level, nodesDrawn, edgesDrawn);
            return new GraphRenderResult(viewport, stats);
        }

        /// <summary>按边预算等间隔抽样绘制边。</summary>
        private static int DrawEdges(Canvas canvas, Graph graph, GraphViewport viewport, Graph2DOptions options)
        {
            if (graph.EdgeCount == 0 || options.EdgeRenderingBudget <= 0)
            {
                return 0;
            }

            int stride = 1;
            if (graph.EdgeCount > options.EdgeRenderingBudget)
            {
                stride = (int)Math.Ceiling((double)graph.EdgeCount / options.EdgeRenderingBudget);
            }

            int drawn = 0;
            for (int index = 0; index < graph.Edges.Count; index += stride)
            {
                GraphEdge edge = graph.Edges[index];
                GraphNode source = graph.GetNode(edge.SourceId);
                GraphNode target = graph.GetNode(edge.TargetId);
                Vector2 sourceScreen = viewport.ToScreen(source);
                Vector2 targetScreen = viewport.ToScreen(target);
                canvas.DrawLine(sourceScreen, targetScreen, options.EdgeThickness, options.EdgeColor);
                drawn = drawn + 1;
            }

            return drawn;
        }
        /// <summary>Full/Reduced LOD 下逐节点绘制。</summary>
        private static int DrawStandardNodes(
            Canvas canvas,
            Graph graph,
            GraphViewport viewport,
            Graph2DOptions options,
            IFont font,
            GraphLevelOfDetail level)
        {
            bool drawLabels = level == GraphLevelOfDetail.Full &&
                options.ShowLabels &&
                graph.NodeCount <= options.LabelNodeLimit;
            for (int index = 0; index < graph.Nodes.Count; index++)
            {
                GraphNode node = graph.Nodes[index];
                Vector2 screen = viewport.ToScreen(node);
                canvas.FillCircle(screen, options.NodeRadius, options.NodeColor);
                if (drawLabels && string.IsNullOrEmpty(node.Label) == false)
                {
                    canvas.DrawText(
                        node.Label,
                        new Vector2(screen.X + options.NodeRadius + 3.0f, screen.Y - options.NodeRadius),
                        font,
                        options.LabelColor);
                }
            }

            return graph.NodeCount;
        }

        /// <summary>把屏幕位置落入同一网格的节点聚合成一个标记。</summary>
        private static int DrawAggregatedNodes(
            Canvas canvas,
            Graph graph,
            GraphViewport viewport,
            Graph2DOptions options)
        {
            Dictionary<long, NodeCell> cellByKey = new Dictionary<long, NodeCell>();
            List<NodeCell> cells = new List<NodeCell>();
            for (int index = 0; index < graph.Nodes.Count; index++)
            {
                Vector2 screen = viewport.ToScreen(graph.Nodes[index]);
                int cellX = (int)MathF.Floor(screen.X / options.AggregationCellSize);
                int cellY = (int)MathF.Floor(screen.Y / options.AggregationCellSize);
                long key = ((long)cellX << 32) ^ (uint)cellY;
                NodeCell? cell;
                if (cellByKey.TryGetValue(key, out cell) == false)
                {
                    cell = new NodeCell();
                    cellByKey.Add(key, cell);
                    cells.Add(cell);
                }

                cell.Add(screen.X, screen.Y);
            }

            for (int index = 0; index < cells.Count; index++)
            {
                NodeCell cell = cells[index];
                float radius = options.NodeRadius * (1.0f + MathF.Min(1.5f, MathF.Log10(cell.Count + 1.0f)));
                canvas.FillCircle(new Vector2(cell.AverageX, cell.AverageY), radius, options.AggregatedNodeColor);
            }

            return cells.Count;
        }

        /// <summary>聚合网格中的节点中心和计数。</summary>
        private sealed class NodeCell
        {
            private float sumX;
            private float sumY;
            private int count;

            /// <summary>节点数量。</summary>
            public int Count
            {
                get
                {
                    return this.count;
                }
            }

            /// <summary>平均 X。</summary>
            public float AverageX
            {
                get
                {
                    return this.sumX / this.count;
                }
            }

            /// <summary>平均 Y。</summary>
            public float AverageY
            {
                get
                {
                    return this.sumY / this.count;
                }
            }

            /// <summary>加入一个屏幕坐标。</summary>
            public void Add(float x, float y)
            {
                this.sumX = this.sumX + x;
                this.sumY = this.sumY + y;
                this.count = this.count + 1;
            }
        }
    }
}
