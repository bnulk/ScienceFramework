using System;

namespace ScienceFramework.Plotting
{
    /// <summary>图的有向边：源节点 id、目标节点 id 和正权重。</summary>
    public sealed class GraphEdge
    {
        private readonly string sourceId;
        private readonly string targetId;
        private readonly float weight;

        /// <summary>创建边。</summary>
        /// <param name="sourceId">源节点 id。</param>
        /// <param name="targetId">目标节点 id。</param>
        /// <param name="weight">正有限权重。</param>
        /// <exception cref="ArgumentException">端点为空或相同、权重非正时抛出。</exception>
        public GraphEdge(string sourceId, string targetId, float weight)
        {
            if (string.IsNullOrWhiteSpace(sourceId))
            {
                throw new ArgumentException("边源节点 id 不能为空。", nameof(sourceId));
            }

            if (string.IsNullOrWhiteSpace(targetId))
            {
                throw new ArgumentException("边目标节点 id 不能为空。", nameof(targetId));
            }

            if (string.Equals(sourceId, targetId, StringComparison.Ordinal))
            {
                throw new ArgumentException("当前 Graph2D 不支持自环。", nameof(targetId));
            }

            if (float.IsFinite(weight) == false || weight <= 0.0f)
            {
                throw new ArgumentOutOfRangeException(nameof(weight), weight, "边权重必须是正有限值。");
            }

            this.sourceId = sourceId;
            this.targetId = targetId;
            this.weight = weight;
        }

        /// <summary>源节点 id。</summary>
        public string SourceId
        {
            get
            {
                return this.sourceId;
            }
        }

        /// <summary>目标节点 id。</summary>
        public string TargetId
        {
            get
            {
                return this.targetId;
            }
        }

        /// <summary>边权重。</summary>
        public float Weight
        {
            get
            {
                return this.weight;
            }
        }
    }
}
