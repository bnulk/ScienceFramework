using System;

namespace ScienceFramework.Plotting
{
    /// <summary>图节点：稳定 id、显示标签和布局坐标。坐标范围为应用自定义，渲染时自动拟合。</summary>
    public sealed class GraphNode
    {
        private readonly string id;
        private readonly string label;
        private float x;
        private float y;

        /// <summary>创建节点。</summary>
        /// <param name="id">稳定节点 id，不能为空。</param>
        /// <param name="label">显示标签，可为空串。</param>
        /// <exception cref="ArgumentException"><paramref name="id"/> 为空时抛出。</exception>
        /// <exception cref="ArgumentNullException"><paramref name="label"/> 为 null 时抛出。</exception>
        public GraphNode(string id, string label)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("图节点 id 不能为空。", nameof(id));
            }

            if (label == null)
            {
                throw new ArgumentNullException(nameof(label));
            }

            this.id = id;
            this.label = label;
            this.x = 0.0f;
            this.y = 0.0f;
        }

        /// <summary>稳定节点 id。</summary>
        public string Id
        {
            get
            {
                return this.id;
            }
        }

        /// <summary>节点显示标签。</summary>
        public string Label
        {
            get
            {
                return this.label;
            }
        }

        /// <summary>布局 X 坐标。</summary>
        public float X
        {
            get
            {
                return this.x;
            }
        }

        /// <summary>布局 Y 坐标。</summary>
        public float Y
        {
            get
            {
                return this.y;
            }
        }

        /// <summary>设置布局坐标。</summary>
        /// <param name="x">有限 X。</param>
        /// <param name="y">有限 Y。</param>
        /// <exception cref="ArgumentOutOfRangeException">坐标非有限时抛出。</exception>
        public void SetPosition(float x, float y)
        {
            if (float.IsFinite(x) == false || float.IsFinite(y) == false)
            {
                throw new ArgumentOutOfRangeException(nameof(x), x, "图节点坐标必须为有限值。");
            }

            this.x = x;
            this.y = y;
        }
    }
}
