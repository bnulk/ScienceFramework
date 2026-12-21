using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace ScienceFramework.Plotting
{
    /// <summary>稳定 id 的节点和边集合，维护无向邻接表供布局使用。</summary>
    public sealed class Graph
    {
        private readonly Dictionary<string, GraphNode> nodesById;
        private readonly List<GraphNode> nodes;
        private readonly List<GraphEdge> edges;
        private readonly Dictionary<string, List<GraphEdge>> incidentEdges;
        private readonly ReadOnlyCollection<GraphNode> nodesView;
        private readonly ReadOnlyCollection<GraphEdge> edgesView;

        /// <summary>创建空图。</summary>
        public Graph()
        {
            this.nodesById = new Dictionary<string, GraphNode>(StringComparer.Ordinal);
            this.nodes = new List<GraphNode>();
            this.edges = new List<GraphEdge>();
            this.incidentEdges = new Dictionary<string, List<GraphEdge>>(StringComparer.Ordinal);
            this.nodesView = new ReadOnlyCollection<GraphNode>(this.nodes);
            this.edgesView = new ReadOnlyCollection<GraphEdge>(this.edges);
        }

        /// <summary>节点数量。</summary>
        public int NodeCount
        {
            get
            {
                return this.nodes.Count;
            }
        }

        /// <summary>边数量。</summary>
        public int EdgeCount
        {
            get
            {
                return this.edges.Count;
            }
        }

        /// <summary>按插入顺序暴露的节点。</summary>
        public IReadOnlyList<GraphNode> Nodes
        {
            get
            {
                return this.nodesView;
            }
        }

        /// <summary>按插入顺序暴露的边。</summary>
        public IReadOnlyList<GraphEdge> Edges
        {
            get
            {
                return this.edgesView;
            }
        }

        /// <summary>添加节点。</summary>
        /// <param name="node">节点。</param>
        /// <exception cref="ArgumentNullException"><paramref name="node"/> 为 null 时抛出。</exception>
        /// <exception cref="InvalidOperationException">节点 id 重复时抛出。</exception>
        public void AddNode(GraphNode node)
        {
            if (node == null)
            {
                throw new ArgumentNullException(nameof(node));
            }

            if (this.nodesById.ContainsKey(node.Id))
            {
                throw new InvalidOperationException("图节点 id 已存在：" + node.Id);
            }

            this.nodesById.Add(node.Id, node);
            this.nodes.Add(node);
            this.incidentEdges.Add(node.Id, new List<GraphEdge>());
        }

        /// <summary>添加边；两个端点必须已经存在。</summary>
        /// <param name="edge">边。</param>
        /// <exception cref="ArgumentNullException"><paramref name="edge"/> 为 null 时抛出。</exception>
        /// <exception cref="InvalidOperationException">任一端点不存在时抛出。</exception>
        public void AddEdge(GraphEdge edge)
        {
            if (edge == null)
            {
                throw new ArgumentNullException(nameof(edge));
            }

            if (this.nodesById.ContainsKey(edge.SourceId) == false)
            {
                throw new InvalidOperationException("边源节点不存在：" + edge.SourceId);
            }

            if (this.nodesById.ContainsKey(edge.TargetId) == false)
            {
                throw new InvalidOperationException("边目标节点不存在：" + edge.TargetId);
            }

            this.edges.Add(edge);
            this.incidentEdges[edge.SourceId].Add(edge);
            this.incidentEdges[edge.TargetId].Add(edge);
        }

        /// <summary>按 id 取得节点。</summary>
        /// <param name="id">稳定节点 id。</param>
        /// <returns>节点。</returns>
        /// <exception cref="ArgumentException"><paramref name="id"/> 为空时抛出。</exception>
        /// <exception cref="KeyNotFoundException">节点不存在时抛出。</exception>
        public GraphNode GetNode(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("图节点 id 不能为空。", nameof(id));
            }

            GraphNode? node;
            if (this.nodesById.TryGetValue(id, out node) == false)
            {
                throw new KeyNotFoundException("图节点不存在：" + id);
            }

            return node;
        }

        /// <summary>尝试按 id 取得节点。</summary>
        /// <param name="id">稳定节点 id。</param>
        /// <param name="node">找到的节点。</param>
        /// <returns>存在时为 true。</returns>
        public bool TryGetNode(string id, out GraphNode? node)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("图节点 id 不能为空。", nameof(id));
            }

            return this.nodesById.TryGetValue(id, out node);
        }

        /// <summary>取得节点的全部关联边快照。</summary>
        /// <param name="id">节点 id。</param>
        /// <returns>关联边列表。</returns>
        public IReadOnlyList<GraphEdge> GetIncidentEdges(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("图节点 id 不能为空。", nameof(id));
            }

            List<GraphEdge>? edgesForNode;
            if (this.incidentEdges.TryGetValue(id, out edgesForNode) == false)
            {
                throw new KeyNotFoundException("图节点不存在：" + id);
            }

            return new List<GraphEdge>(edgesForNode);
        }

        /// <summary>布局内部使用：直接读取邻接表。</summary>
        internal IReadOnlyList<GraphEdge> GetIncidentEdgesInternal(string id)
        {
            return this.incidentEdges[id];
        }
    }
}
