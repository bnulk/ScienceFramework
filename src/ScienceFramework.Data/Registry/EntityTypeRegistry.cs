using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using ScienceFramework.Data.Metadata;

namespace ScienceFramework.Data.Registry
{
    /// <summary>
    /// EntityType 的显式注册表，按稳定类型 id 查找。
    /// <para>
    /// 注册表不扫描程序集、不依赖特性、不创建反射类型，也不引用 UI 或 JSON 实现。
    /// 应用在启动阶段显式注册类型，PropertyPanel 适配器和 JSON 校验器随后共享同一份定义。
    /// </para>
    /// <para>本类不是线程安全的；v0.1 约定在主线程配置，并在只读阶段共享。</para>
    /// </summary>
    public sealed class EntityTypeRegistry
    {
        private readonly Dictionary<string, EntityType> typesById;
        private readonly List<EntityType> types;
        private readonly ReadOnlyCollection<EntityType> typesView;

        /// <summary>创建空注册表。</summary>
        public EntityTypeRegistry()
        {
            this.typesById = new Dictionary<string, EntityType>(StringComparer.Ordinal);
            this.types = new List<EntityType>();
            this.typesView = new ReadOnlyCollection<EntityType>(this.types);
        }

        /// <summary>已注册类型数量。</summary>
        public int Count
        {
            get
            {
                return this.types.Count;
            }
        }

        /// <summary>按注册顺序暴露的只读类型列表。</summary>
        public IReadOnlyList<EntityType> Types
        {
            get
            {
                return this.typesView;
            }
        }

        /// <summary>注册一个 EntityType。</summary>
        /// <param name="entityType">实体类型描述。</param>
        /// <exception cref="ArgumentNullException"><paramref name="entityType"/> 为 null 时抛出。</exception>
        /// <exception cref="InvalidOperationException">同一类型 id 已注册时抛出。</exception>
        public void Register(EntityType entityType)
        {
            if (entityType == null)
            {
                throw new ArgumentNullException(nameof(entityType));
            }

            if (this.typesById.ContainsKey(entityType.Id))
            {
                throw new InvalidOperationException("实体类型 id 已注册：" + entityType.Id);
            }

            this.typesById.Add(entityType.Id, entityType);
            this.types.Add(entityType);
        }

        /// <summary>判断类型是否已注册。</summary>
        /// <param name="typeId">稳定类型 id。</param>
        /// <returns>已注册时为 true。</returns>
        /// <exception cref="ArgumentException"><paramref name="typeId"/> 为空时抛出。</exception>
        public bool Contains(string typeId)
        {
            ValidateTypeId(typeId);
            return this.typesById.ContainsKey(typeId);
        }

        /// <summary>尝试取得实体类型。</summary>
        /// <param name="typeId">稳定类型 id。</param>
        /// <param name="entityType">找到时写入实体类型，否则为 null。</param>
        /// <returns>类型存在时为 true。</returns>
        /// <exception cref="ArgumentException"><paramref name="typeId"/> 为空时抛出。</exception>
        public bool TryGet(string typeId, [NotNullWhen(true)] out EntityType? entityType)
        {
            ValidateTypeId(typeId);
            return this.typesById.TryGetValue(typeId, out entityType);
        }

        /// <summary>取得实体类型。</summary>
        /// <param name="typeId">稳定类型 id。</param>
        /// <returns>实体类型。</returns>
        /// <exception cref="ArgumentException"><paramref name="typeId"/> 为空时抛出。</exception>
        /// <exception cref="KeyNotFoundException">类型未注册时抛出。</exception>
        public EntityType Get(string typeId)
        {
            EntityType? entityType;
            if (this.TryGet(typeId, out entityType) == false)
            {
                throw new KeyNotFoundException("实体类型未注册：" + typeId);
            }

            return entityType;
        }

        /// <summary>移除实体类型。</summary>
        /// <param name="typeId">稳定类型 id。</param>
        /// <returns>实际移除时为 true。</returns>
        /// <exception cref="ArgumentException"><paramref name="typeId"/> 为空时抛出。</exception>
        public bool Remove(string typeId)
        {
            ValidateTypeId(typeId);
            EntityType? entityType;
            if (this.typesById.TryGetValue(typeId, out entityType) == false)
            {
                return false;
            }

            this.typesById.Remove(typeId);
            this.types.Remove(entityType);
            return true;
        }

        /// <summary>清空注册表。</summary>
        /// <returns>至少移除一个类型时为 true。</returns>
        public bool Clear()
        {
            if (this.types.Count == 0)
            {
                return false;
            }

            this.typesById.Clear();
            this.types.Clear();
            return true;
        }

        /// <summary>验证稳定类型 id。</summary>
        private static void ValidateTypeId(string typeId)
        {
            if (string.IsNullOrWhiteSpace(typeId))
            {
                throw new ArgumentException("实体类型 id 不能为空。", nameof(typeId));
            }
        }
    }
}
