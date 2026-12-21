using System;
using System.Collections.Generic;

namespace ScienceFramework.UI
{
    /// <summary>虚拟化 TreeView 的滚动、选择和展开状态。</summary>
    public sealed class TreeViewState
    {
        private readonly HashSet<string> expandedIds;
        private float offsetY;
        private string selectedId;
        private int expansionVersion;

        /// <summary>创建空树状态。</summary>
        public TreeViewState()
        {
            this.expandedIds = new HashSet<string>(StringComparer.Ordinal);
            this.offsetY = 0.0f;
            this.selectedId = string.Empty;
            this.expansionVersion = 0;
        }

        /// <summary>垂直滚动偏移。</summary>
        public float OffsetY
        {
            get
            {
                return this.offsetY;
            }
        }

        /// <summary>展开集合版本号；每次切换后递增，供应用决定是否重建可见行。</summary>
        public int ExpansionVersion
        {
            get
            {
                return this.expansionVersion;
            }
        }

        /// <summary>当前选中节点 id。</summary>
        public string SelectedId
        {
            get
            {
                return this.selectedId;
            }
        }

        /// <summary>节点是否展开。</summary>
        /// <param name="id">节点 id。</param>
        /// <returns>展开时为 true。</returns>
        /// <exception cref="ArgumentNullException"><paramref name="id"/> 为 null 时抛出。</exception>
        public bool IsExpanded(string id)
        {
            if (id == null)
            {
                throw new ArgumentNullException(nameof(id));
            }

            return this.expandedIds.Contains(id);
        }

        /// <summary>切换节点展开状态。</summary>
        /// <param name="id">节点 id。</param>
        /// <exception cref="ArgumentNullException"><paramref name="id"/> 为 null 时抛出。</exception>
        public void ToggleExpanded(string id)
        {
            if (id == null)
            {
                throw new ArgumentNullException(nameof(id));
            }

            if (this.expandedIds.Contains(id))
            {
                this.expandedIds.Remove(id);
                this.expansionVersion = this.expansionVersion + 1;
            }
            else
            {
                this.expandedIds.Add(id);
                this.expansionVersion = this.expansionVersion + 1;
            }
        }

        /// <summary>选择节点。</summary>
        /// <param name="id">节点 id。</param>
        /// <exception cref="ArgumentNullException"><paramref name="id"/> 为 null 时抛出。</exception>
        public void Select(string id)
        {
            if (id == null)
            {
                throw new ArgumentNullException(nameof(id));
            }

            this.selectedId = id;
        }

        /// <summary>设置并钳制滚动偏移。</summary>
        /// <param name="value">偏移。</param>
        /// <param name="contentHeight">内容高度。</param>
        /// <param name="viewportHeight">视口高度。</param>
        public void SetOffsetY(float value, float contentHeight, float viewportHeight)
        {
            if (float.IsFinite(value) == false)
            {
                throw new ArgumentOutOfRangeException(nameof(value), value, "滚动偏移必须是有限值。");
            }

            float maximum = MathF.Max(0.0f, contentHeight - viewportHeight);
            this.offsetY = MathF.Max(0.0f, MathF.Min(value, maximum));
        }
    }
}
