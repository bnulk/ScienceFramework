using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace ScienceFramework.Data.Store
{
    /// <summary>EntityStore 一次变更通知的参数。</summary>
    public sealed class EntityStoreChangedEventArgs : EventArgs
    {
        private readonly EntityStoreChangeKind kind;
        private readonly ReadOnlyCollection<string> entityIds;

        /// <summary>创建变更通知参数。</summary>
        /// <param name="kind">变更类别。</param>
        /// <param name="entityIds">受影响实体 id。</param>
        /// <exception cref="ArgumentNullException"><paramref name="entityIds"/> 为 null 时抛出。</exception>
        public EntityStoreChangedEventArgs(EntityStoreChangeKind kind, IReadOnlyList<string> entityIds)
        {
            if (entityIds == null)
            {
                throw new ArgumentNullException(nameof(entityIds));
            }

            List<string> copied = new List<string>(entityIds.Count);
            for (int index = 0; index < entityIds.Count; index++)
            {
                copied.Add(entityIds[index]);
            }

            this.kind = kind;
            this.entityIds = new ReadOnlyCollection<string>(copied);
        }

        /// <summary>变更类别。</summary>
        public EntityStoreChangeKind Kind
        {
            get
            {
                return this.kind;
            }
        }

        /// <summary>受影响实体 id 的只读快照。</summary>
        public IReadOnlyList<string> EntityIds
        {
            get
            {
                return this.entityIds;
            }
        }
    }
}
