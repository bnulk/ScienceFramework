using System;

namespace ScienceFramework.UI
{
    /// <summary>已展平的 TreeView 可见行。</summary>
    /// <typeparam name="T">节点数据。</typeparam>
    public sealed class TreeViewRow<T>
    {
        private readonly string id;
        private readonly T value;
        private readonly int depth;
        private readonly bool hasChildren;

        /// <summary>创建可见树行。</summary>
        /// <param name="id">稳定节点 id。</param>
        /// <param name="value">节点数据。</param>
        /// <param name="depth">缩进深度，不能为负数。</param>
        /// <param name="hasChildren">是否有子节点。</param>
        /// <exception cref="ArgumentException"><paramref name="id"/> 为空时抛出。</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="depth"/> 为负数时抛出。</exception>
        public TreeViewRow(string id, T value, int depth, bool hasChildren)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("树行 id 不能为空。", nameof(id));
            }

            if (depth < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(depth), depth, "树行深度不能为负数。");
            }

            this.id = id;
            this.value = value;
            this.depth = depth;
            this.hasChildren = hasChildren;
        }

        /// <summary>稳定节点 id。</summary>
        public string Id
        {
            get
            {
                return this.id;
            }
        }

        /// <summary>节点数据。</summary>
        public T Value
        {
            get
            {
                return this.value;
            }
        }

        /// <summary>缩进深度。</summary>
        public int Depth
        {
            get
            {
                return this.depth;
            }
        }

        /// <summary>是否有子节点。</summary>
        public bool HasChildren
        {
            get
            {
                return this.hasChildren;
            }
        }
    }
}
