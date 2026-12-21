using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace ScienceFramework.Data.Store
{
    /// <summary>
    /// EntityStore 的组合查询条件。非 null 的名称/类型和全部标签必须同时匹配。
    /// 所有字符串比较使用序号大小写敏感规则。
    /// </summary>
    public sealed class EntityStoreQuery
    {
        private readonly string? typeId;
        private readonly string? name;
        private readonly List<string> tags;
        private readonly ReadOnlyCollection<string> tagsView;

        /// <summary>创建查询条件。</summary>
        /// <param name="typeId">实体类型 id；null 表示不限制。</param>
        /// <param name="name">精确名称；null 表示不限制。</param>
        /// <param name="tags">必须同时存在的标签；空列表表示不限制。</param>
        /// <exception cref="ArgumentException">类型/名称为空或标签重复时抛出。</exception>
        /// <exception cref="ArgumentNullException"><paramref name="tags"/> 为 null 时抛出。</exception>
        public EntityStoreQuery(string? typeId, string? name, IReadOnlyList<string> tags)
        {
            if (typeId != null && string.IsNullOrWhiteSpace(typeId))
            {
                throw new ArgumentException("类型过滤条件不能为空串。", nameof(typeId));
            }

            if (name != null && string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("名称过滤条件不能为空串。", nameof(name));
            }

            if (tags == null)
            {
                throw new ArgumentNullException(nameof(tags));
            }

            this.typeId = typeId;
            this.name = name;
            this.tags = new List<string>(tags.Count);
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            for (int index = 0; index < tags.Count; index++)
            {
                string tag = tags[index];
                if (string.IsNullOrWhiteSpace(tag))
                {
                    throw new ArgumentException("标签过滤条件不能为空。", nameof(tags));
                }

                if (seen.Add(tag) == false)
                {
                    throw new ArgumentException("标签过滤条件重复：" + tag, nameof(tags));
                }

                this.tags.Add(tag);
            }

            this.tagsView = new ReadOnlyCollection<string>(this.tags);
        }

        /// <summary>类型过滤条件；null 表示不限制。</summary>
        public string? TypeId
        {
            get
            {
                return this.typeId;
            }
        }

        /// <summary>名称过滤条件；null 表示不限制。</summary>
        public string? Name
        {
            get
            {
                return this.name;
            }
        }

        /// <summary>必须同时存在的标签只读列表。</summary>
        public IReadOnlyList<string> Tags
        {
            get
            {
                return this.tagsView;
            }
        }

        /// <summary>判断存储项是否满足全部条件。</summary>
        /// <param name="item">存储项。</param>
        /// <returns>满足全部条件时为 true。</returns>
        internal bool Matches(EntityStoreItem item)
        {
            if (this.typeId != null && string.Equals(this.typeId, item.TypeId, StringComparison.Ordinal) == false)
            {
                return false;
            }

            if (this.name != null && string.Equals(this.name, item.Entity.Name, StringComparison.Ordinal) == false)
            {
                return false;
            }

            for (int index = 0; index < this.tags.Count; index++)
            {
                if (item.Entity.HasTag(this.tags[index]) == false)
                {
                    return false;
                }
            }

            return true;
        }
    }
}
