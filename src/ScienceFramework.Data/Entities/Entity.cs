using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace ScienceFramework.Data.Entities
{
    /// <summary>
    /// 通用实体：稳定标识、名称、说明、标签、UTC 时间戳和类型化属性袋。
    /// <para>
    /// Id 是业务身份，创建后不可修改。框架不强制 GUID 格式；应用可以使用 UUID、
    /// 命名空间 id 或其他稳定方案，但必须保证同一数据集合中唯一且长期不变。
    /// </para>
    /// <para>
    /// CreatedAt 与 UpdatedAt 在构造时统一转换为 UTC。普通字段修改不会隐式读取系统时钟；
    /// 应用应在完成一次业务更新后显式调用 <see cref="Touch"/>，以便导入、批处理和测试
    /// 都能精确控制时间戳。
    /// </para>
    /// </summary>
    public sealed class Entity
    {
        private readonly string id;
        private readonly DateTimeOffset createdAt;
        private readonly List<string> tagItems;
        private readonly HashSet<string> tagLookup;
        private readonly ReadOnlyCollection<string> tags;
        private readonly EntityPropertyBag properties;
        private string name;
        private string description;
        private DateTimeOffset updatedAt;

        /// <summary>创建使用当前 UTC 时间的实体。</summary>
        /// <param name="id">稳定业务 id。</param>
        /// <param name="name">实体名称。</param>
        /// <exception cref="ArgumentException"><paramref name="id"/> 或 <paramref name="name"/> 为空时抛出。</exception>
        public Entity(string id, string name)
            : this(id, name, string.Empty, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow)
        {
        }

        /// <summary>创建使用当前 UTC 时间和指定说明的实体。</summary>
        /// <param name="id">稳定业务 id。</param>
        /// <param name="name">实体名称。</param>
        /// <param name="description">实体说明；可为空串。</param>
        /// <exception cref="ArgumentException"><paramref name="id"/> 或 <paramref name="name"/> 为空时抛出。</exception>
        /// <exception cref="ArgumentNullException"><paramref name="description"/> 为 null 时抛出。</exception>
        public Entity(string id, string name, string description)
            : this(id, name, description, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow)
        {
        }

        /// <summary>创建保留既有时间戳的实体，适用于从持久化数据恢复。</summary>
        /// <param name="id">稳定业务 id。</param>
        /// <param name="name">实体名称。</param>
        /// <param name="description">实体说明；可为空串。</param>
        /// <param name="createdAt">创建时间；保存时转换为 UTC。</param>
        /// <param name="updatedAt">最后更新时间；保存时转换为 UTC，且不得早于创建时间。</param>
        /// <exception cref="ArgumentException"><paramref name="id"/> 或 <paramref name="name"/> 为空时抛出。</exception>
        /// <exception cref="ArgumentNullException"><paramref name="description"/> 为 null 时抛出。</exception>
        /// <exception cref="ArgumentOutOfRangeException">更新时间早于创建时间时抛出。</exception>
        public Entity(
            string id,
            string name,
            string description,
            DateTimeOffset createdAt,
            DateTimeOffset updatedAt)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("实体 id 不能为空。", nameof(id));
            }

            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("实体名称不能为空。", nameof(name));
            }

            if (description == null)
            {
                throw new ArgumentNullException(nameof(description));
            }

            DateTimeOffset createdUtc = createdAt.ToUniversalTime();
            DateTimeOffset updatedUtc = updatedAt.ToUniversalTime();
            if (updatedUtc < createdUtc)
            {
                throw new ArgumentOutOfRangeException(nameof(updatedAt), updatedAt, "更新时间不能早于创建时间。");
            }

            this.id = id;
            this.name = name;
            this.description = description;
            this.createdAt = createdUtc;
            this.updatedAt = updatedUtc;
            this.tagItems = new List<string>();
            this.tagLookup = new HashSet<string>(StringComparer.Ordinal);
            this.tags = new ReadOnlyCollection<string>(this.tagItems);
            this.properties = new EntityPropertyBag();
        }
        /// <summary>稳定业务 id，创建后不可修改。</summary>
        public string Id
        {
            get
            {
                return this.id;
            }
        }

        /// <summary>实体名称。</summary>
        /// <exception cref="ArgumentException">赋值为空时抛出。</exception>
        public string Name
        {
            get
            {
                return this.name;
            }

            set
            {
                if (string.IsNullOrWhiteSpace(value))
                {
                    throw new ArgumentException("实体名称不能为空。", nameof(this.Name));
                }

                this.name = value;
            }
        }

        /// <summary>实体说明；允许空串，但不允许 null。</summary>
        /// <exception cref="ArgumentNullException">赋值为 null 时抛出。</exception>
        public string Description
        {
            get
            {
                return this.description;
            }

            set
            {
                if (value == null)
                {
                    throw new ArgumentNullException(nameof(this.Description));
                }

                this.description = value;
            }
        }

        /// <summary>创建时间的 UTC 值。</summary>
        public DateTimeOffset CreatedAt
        {
            get
            {
                return this.createdAt;
            }
        }

        /// <summary>最后更新时间的 UTC 值。</summary>
        public DateTimeOffset UpdatedAt
        {
            get
            {
                return this.updatedAt;
            }
        }

        /// <summary>按插入顺序暴露的只读标签列表。</summary>
        public IReadOnlyList<string> Tags
        {
            get
            {
                return this.tags;
            }
        }

        /// <summary>类型化属性袋。</summary>
        public EntityPropertyBag Properties
        {
            get
            {
                return this.properties;
            }
        }
        /// <summary>添加唯一标签；比较使用序号大小写敏感规则。</summary>
        /// <param name="tag">标签，不能为空。</param>
        /// <returns>标签实际被添加时为 true。</returns>
        /// <exception cref="ArgumentException"><paramref name="tag"/> 为空时抛出。</exception>
        public bool AddTag(string tag)
        {
            if (string.IsNullOrWhiteSpace(tag))
            {
                throw new ArgumentException("标签不能为空。", nameof(tag));
            }

            if (this.tagLookup.Add(tag) == false)
            {
                return false;
            }

            this.tagItems.Add(tag);
            return true;
        }

        /// <summary>移除标签。</summary>
        /// <param name="tag">标签，不能为空。</param>
        /// <returns>标签实际被移除时为 true。</returns>
        /// <exception cref="ArgumentException"><paramref name="tag"/> 为空时抛出。</exception>
        public bool RemoveTag(string tag)
        {
            if (string.IsNullOrWhiteSpace(tag))
            {
                throw new ArgumentException("标签不能为空。", nameof(tag));
            }

            if (this.tagLookup.Remove(tag) == false)
            {
                return false;
            }

            this.tagItems.Remove(tag);
            return true;
        }

        /// <summary>判断标签是否存在。</summary>
        /// <param name="tag">标签，不能为空。</param>
        /// <returns>存在时为 true。</returns>
        /// <exception cref="ArgumentException"><paramref name="tag"/> 为空时抛出。</exception>
        public bool HasTag(string tag)
        {
            if (string.IsNullOrWhiteSpace(tag))
            {
                throw new ArgumentException("标签不能为空。", nameof(tag));
            }

            return this.tagLookup.Contains(tag);
        }

        /// <summary>显式推进最后更新时间。</summary>
        /// <param name="value">新的更新时间；保存时转换为 UTC。</param>
        /// <exception cref="ArgumentOutOfRangeException">新时间早于创建时间或当前更新时间时抛出。</exception>
        public void Touch(DateTimeOffset value)
        {
            DateTimeOffset updatedUtc = value.ToUniversalTime();
            if (updatedUtc < this.createdAt)
            {
                throw new ArgumentOutOfRangeException(nameof(value), value, "更新时间不能早于创建时间。");
            }

            if (updatedUtc < this.updatedAt)
            {
                throw new ArgumentOutOfRangeException(nameof(value), value, "更新时间不能倒退。");
            }

            this.updatedAt = updatedUtc;
        }
    }
}
