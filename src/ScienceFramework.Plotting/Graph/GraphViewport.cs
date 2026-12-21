using System;
using System.Numerics;
using ScienceFramework.Core;

namespace ScienceFramework.Plotting
{
    /// <summary>图布局坐标到屏幕矩形的最小-最大拟合变换。</summary>
    public sealed class GraphViewport
    {
        private readonly float minimumX;
        private readonly float maximumX;
        private readonly float minimumY;
        private readonly float maximumY;
        private readonly RectF screenBounds;

        /// <summary>创建视口变换。</summary>
        /// <param name="minimumX">布局最小 X。</param>
        /// <param name="maximumX">布局最大 X。</param>
        /// <param name="minimumY">布局最小 Y。</param>
        /// <param name="maximumY">布局最大 Y。</param>
        /// <param name="screenBounds">目标屏幕矩形。</param>
        public GraphViewport(
            float minimumX,
            float maximumX,
            float minimumY,
            float maximumY,
            RectF screenBounds)
        {
            if (float.IsFinite(minimumX) == false || float.IsFinite(maximumX) == false || maximumX <= minimumX)
            {
                throw new ArgumentException("视口 X 范围必须有限且最大值大于最小值。", nameof(maximumX));
            }

            if (float.IsFinite(minimumY) == false || float.IsFinite(maximumY) == false || maximumY <= minimumY)
            {
                throw new ArgumentException("视口 Y 范围必须有限且最大值大于最小值。", nameof(maximumY));
            }

            if (screenBounds.Width <= 0.0f || screenBounds.Height <= 0.0f)
            {
                throw new ArgumentOutOfRangeException(nameof(screenBounds), screenBounds, "视口屏幕矩形宽高必须大于 0。");
            }

            this.minimumX = minimumX;
            this.maximumX = maximumX;
            this.minimumY = minimumY;
            this.maximumY = maximumY;
            this.screenBounds = screenBounds;
        }

        /// <summary>布局最小 X。</summary>
        public float MinimumX
        {
            get
            {
                return this.minimumX;
            }
        }

        /// <summary>布局最大 X。</summary>
        public float MaximumX
        {
            get
            {
                return this.maximumX;
            }
        }

        /// <summary>布局最小 Y。</summary>
        public float MinimumY
        {
            get
            {
                return this.minimumY;
            }
        }

        /// <summary>布局最大 Y。</summary>
        public float MaximumY
        {
            get
            {
                return this.maximumY;
            }
        }

        /// <summary>目标屏幕矩形。</summary>
        public RectF ScreenBounds
        {
            get
            {
                return this.screenBounds;
            }
        }

        /// <summary>把节点布局坐标转换为屏幕坐标。</summary>
        /// <param name="node">节点。</param>
        /// <returns>屏幕坐标。</returns>
        /// <exception cref="ArgumentNullException"><paramref name="node"/> 为 null 时抛出。</exception>
        public Vector2 ToScreen(GraphNode node)
        {
            if (node == null)
            {
                throw new ArgumentNullException(nameof(node));
            }

            float normalizedX = (node.X - this.minimumX) / (this.maximumX - this.minimumX);
            float normalizedY = (node.Y - this.minimumY) / (this.maximumY - this.minimumY);
            return new Vector2(
                this.screenBounds.X + normalizedX * this.screenBounds.Width,
                this.screenBounds.Y + normalizedY * this.screenBounds.Height);
        }

        /// <summary>按节点坐标范围创建带内边距的视口。</summary>
        /// <param name="graph">图。</param>
        /// <param name="bounds">屏幕边界。</param>
        /// <param name="padding">内边距。</param>
        /// <returns>视口。</returns>
        public static GraphViewport Fit(Graph graph, RectF bounds, float padding)
        {
            if (graph == null)
            {
                throw new ArgumentNullException(nameof(graph));
            }

            if (graph.NodeCount == 0)
            {
                return new GraphViewport(0.0f, 1.0f, 0.0f, 1.0f, bounds);
            }

            float minimumX = float.PositiveInfinity;
            float maximumX = float.NegativeInfinity;
            float minimumY = float.PositiveInfinity;
            float maximumY = float.NegativeInfinity;
            for (int index = 0; index < graph.Nodes.Count; index++)
            {
                GraphNode node = graph.Nodes[index];
                minimumX = MathF.Min(minimumX, node.X);
                maximumX = MathF.Max(maximumX, node.X);
                minimumY = MathF.Min(minimumY, node.Y);
                maximumY = MathF.Max(maximumY, node.Y);
            }

            if (maximumX == minimumX)
            {
                minimumX = minimumX - 0.5f;
                maximumX = maximumX + 0.5f;
            }

            if (maximumY == minimumY)
            {
                minimumY = minimumY - 0.5f;
                maximumY = maximumY + 0.5f;
            }

            float effectivePadding = MathF.Min(padding, MathF.Min(bounds.Width, bounds.Height) * 0.45f);
            RectF screen = new RectF(
                bounds.X + effectivePadding,
                bounds.Y + effectivePadding,
                MathF.Max(1.0f, bounds.Width - effectivePadding * 2.0f),
                MathF.Max(1.0f, bounds.Height - effectivePadding * 2.0f));
            return new GraphViewport(minimumX, maximumX, minimumY, maximumY, screen);
        }
    }
}
