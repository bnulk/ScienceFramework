using System;
using System.Collections.Generic;

namespace ScienceFramework.Plotting
{
    /// <summary>按根节点广度优先层级排列的树形布局。根位于顶部，子层级向下展开。</summary>
    public static class TreeLayout
    {
        /// <summary>计算树形布局并写入节点坐标，结果位于 0 到 1。</summary>
        /// <param name="graph">图。</param>
        /// <param name="rootId">根节点 id。</param>
        /// <exception cref="ArgumentNullException"><paramref name="graph"/> 为 null 时抛出。</exception>
        /// <exception cref="ArgumentException">根 id 为空时抛出。</exception>
        /// <exception cref="InvalidOperationException">根不存在或图不连通时抛出。</exception>
        public static void Apply(Graph graph, string rootId)
        {
            if (graph == null)
            {
                throw new ArgumentNullException(nameof(graph));
            }

            if (string.IsNullOrWhiteSpace(rootId))
            {
                throw new ArgumentException("树形布局根节点 id 不能为空。", nameof(rootId));
            }

            if (graph.NodeCount == 0)
            {
                return;
            }

            graph.GetNode(rootId);
            Dictionary<string, int> depths = new Dictionary<string, int>(graph.NodeCount, StringComparer.Ordinal);
            List<List<string>> levels = new List<List<string>>();
            Queue<string> queue = new Queue<string>();
            depths.Add(rootId, 0);
            queue.Enqueue(rootId);
            while (queue.Count > 0)
            {
                string id = queue.Dequeue();
                int depth = depths[id];
                while (levels.Count <= depth)
                {
                    levels.Add(new List<string>());
                }

                levels[depth].Add(id);
                IReadOnlyList<GraphEdge> incident = graph.GetIncidentEdgesInternal(id);
                for (int index = 0; index < incident.Count; index++)
                {
                    GraphEdge edge = incident[index];
                    string other = string.Equals(edge.SourceId, id, StringComparison.Ordinal) ? edge.TargetId : edge.SourceId;
                    if (depths.ContainsKey(other) == false)
                    {
                        depths.Add(other, depth + 1);
                        queue.Enqueue(other);
                    }
                }
            }

            if (depths.Count != graph.NodeCount)
            {
                throw new InvalidOperationException("树形布局要求图从根节点可达全部节点。");
            }

            int maximumDepth = levels.Count - 1;
            for (int depth = 0; depth < levels.Count; depth++)
            {
                List<string> level = levels[depth];
                float y = maximumDepth == 0 ? 0.5f : 0.05f + 0.9f * depth / maximumDepth;
                for (int index = 0; index < level.Count; index++)
                {
                    float x = (index + 1.0f) / (level.Count + 1.0f);
                    graph.GetNode(level[index]).SetPosition(x, y);
                }
            }
        }
    }
}
