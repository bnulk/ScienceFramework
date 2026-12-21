using System;
using ScienceFramework.Data.Entities;

namespace ScienceFramework.Data.Store
{
    /// <summary>EntityStore 中的实体与类型 id 组合。</summary>
    public sealed class EntityStoreItem
    {
        private readonly Entity entity;
        private readonly string typeId;

        /// <summary>创建存储项。</summary>
        /// <param name="entity">实体。</param>
        /// <param name="typeId">稳定实体类型 id。</param>
        /// <exception cref="ArgumentNullException"><paramref name="entity"/> 为 null 时抛出。</exception>
        /// <exception cref="ArgumentException"><paramref name="typeId"/> 为空时抛出。</exception>
        public EntityStoreItem(Entity entity, string typeId)
        {
            if (entity == null)
            {
                throw new ArgumentNullException(nameof(entity));
            }

            if (string.IsNullOrWhiteSpace(typeId))
            {
                throw new ArgumentException("实体类型 id 不能为空。", nameof(typeId));
            }

            this.entity = entity;
            this.typeId = typeId;
        }

        /// <summary>实体。</summary>
        public Entity Entity
        {
            get
            {
                return this.entity;
            }
        }

        /// <summary>稳定实体类型 id。</summary>
        public string TypeId
        {
            get
            {
                return this.typeId;
            }
        }
    }
}
