namespace ScienceFramework.Plotting
{
    /// <summary>一次图渲染实际使用的 LOD 和绘制图元数量。</summary>
    public sealed class GraphRenderStats
    {
        private readonly GraphLevelOfDetail levelOfDetail;
        private readonly int nodesDrawn;
        private readonly int edgesDrawn;

        /// <summary>创建渲染统计。</summary>
        /// <param name="levelOfDetail">LOD 级别。</param>
        /// <param name="nodesDrawn">实际节点或聚合格数量。</param>
        /// <param name="edgesDrawn">实际边数量。</param>
        public GraphRenderStats(GraphLevelOfDetail levelOfDetail, int nodesDrawn, int edgesDrawn)
        {
            this.levelOfDetail = levelOfDetail;
            this.nodesDrawn = nodesDrawn;
            this.edgesDrawn = edgesDrawn;
        }

        /// <summary>采用的 LOD。</summary>
        public GraphLevelOfDetail LevelOfDetail
        {
            get
            {
                return this.levelOfDetail;
            }
        }

        /// <summary>实际绘制的节点或聚合格数量。</summary>
        public int NodesDrawn
        {
            get
            {
                return this.nodesDrawn;
            }
        }

        /// <summary>实际绘制的边数量。</summary>
        public int EdgesDrawn
        {
            get
            {
                return this.edgesDrawn;
            }
        }
    }
}
