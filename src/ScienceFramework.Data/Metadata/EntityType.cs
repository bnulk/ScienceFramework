using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;

namespace ScienceFramework.Data.Metadata
{
    /// <summary>
    /// 一种实体的不可变类型描述：稳定类型 id、显示名和有序字段集合。
    /// <para>
    /// EntityType 是 UI 与 JSON 之间的共享契约。它不包含控件类型、序列化器实例或反射成员，
    /// 因而 Data 层不会依赖 ScienceFramework.UI，也不会绑定到某一种 JSON 实现。
    /// </para>
    /// </summary>
    public sealed class EntityType
    {
        private readonly string id;
        private readonly string displayName;
        private readonly List<EntityFieldDescriptor> fields;
        private readonly ReadOnlyCollection<EntityFieldDescriptor> fieldsView;
        private readonly Dictionary<string, EntityFieldDescriptor> fieldsByName;

        /// <summary>创建实体类型描述。</summary>
        /// <param name="id">稳定类型 id，不能为空。</param>
        /// <param name="displayName">类型显示名，不能为空。</param>
        /// <param name="fields">字段定义；字段名在当前类型内必须唯一。</param>
        /// <exception cref="ArgumentException">类型 id、显示名为空或字段重名时抛出。</exception>
        /// <exception cref="ArgumentNullException"><paramref name="fields"/> 为 null 时抛出。</exception>
        public EntityType(string id, string displayName, IReadOnlyList<EntityFieldDescriptor> fields)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("实体类型 id 不能为空。", nameof(id));
            }

            if (string.IsNullOrWhiteSpace(displayName))
            {
                throw new ArgumentException("实体类型显示名不能为空。", nameof(displayName));
            }

            if (fields == null)
            {
                throw new ArgumentNullException(nameof(fields));
            }

            this.id = id;
            this.displayName = displayName;
            this.fields = new List<EntityFieldDescriptor>(fields.Count);
            this.fieldsByName = new Dictionary<string, EntityFieldDescriptor>(fields.Count, StringComparer.Ordinal);
            for (int index = 0; index < fields.Count; index++)
            {
                EntityFieldDescriptor field = fields[index];
                if (field == null)
                {
                    throw new ArgumentException("字段列表不能包含 null。", nameof(fields));
                }

                if (this.fieldsByName.ContainsKey(field.Name))
                {
                    throw new ArgumentException("字段名重复：" + field.Name, nameof(fields));
                }

                this.fields.Add(field);
                this.fieldsByName.Add(field.Name, field);
            }

            this.fieldsView = new ReadOnlyCollection<EntityFieldDescriptor>(this.fields);
        }

        /// <summary>稳定实体类型 id。</summary>
        public string Id
        {
            get
            {
                return this.id;
            }
        }

        /// <summary>实体类型显示名。</summary>
        public string DisplayName
        {
            get
            {
                return this.displayName;
            }
        }

        /// <summary>按声明顺序暴露的只读字段列表。</summary>
        public IReadOnlyList<EntityFieldDescriptor> Fields
        {
            get
            {
                return this.fieldsView;
            }
        }

        /// <summary>字段数量。</summary>
        public int FieldCount
        {
            get
            {
                return this.fields.Count;
            }
        }

        /// <summary>判断字段是否存在。</summary>
        /// <param name="name">稳定字段名。</param>
        /// <returns>存在时为 true。</returns>
        /// <exception cref="ArgumentException"><paramref name="name"/> 为空时抛出。</exception>
        public bool ContainsField(string name)
        {
            ValidateFieldName(name);
            return this.fieldsByName.ContainsKey(name);
        }

        /// <summary>尝试取得字段描述。</summary>
        /// <param name="name">稳定字段名。</param>
        /// <param name="field">找到时写入字段描述，否则为 null。</param>
        /// <returns>字段存在时为 true。</returns>
        /// <exception cref="ArgumentException"><paramref name="name"/> 为空时抛出。</exception>
        public bool TryGetField(string name, [NotNullWhen(true)] out EntityFieldDescriptor? field)
        {
            ValidateFieldName(name);
            return this.fieldsByName.TryGetValue(name, out field);
        }

        /// <summary>取得字段描述。</summary>
        /// <param name="name">稳定字段名。</param>
        /// <returns>字段描述。</returns>
        /// <exception cref="ArgumentException"><paramref name="name"/> 为空时抛出。</exception>
        /// <exception cref="KeyNotFoundException">字段不存在时抛出。</exception>
        public EntityFieldDescriptor GetField(string name)
        {
            EntityFieldDescriptor? field;
            if (this.TryGetField(name, out field) == false)
            {
                throw new KeyNotFoundException("字段不存在：" + name);
            }

            return field;
        }

        /// <summary>验证稳定字段名。</summary>
        private static void ValidateFieldName(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("字段名称不能为空。", nameof(name));
            }
        }
    }
}
