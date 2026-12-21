using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using ScienceFramework.Data.Entities;

namespace ScienceFramework.Data.Store
{
    /// <summary>
    /// 内存实体存储：按 Id、Name、Tag、Type 建立显式索引，并提供查询、变更通知和批量导入导出。
    /// <para>
    /// Entity 自身可变。若业务代码直接修改 Name/Tags，必须调用 <see cref="Refresh"/> 重建该实体
    /// 的索引；Store 不会每帧扫描所有实体来猜测变化。变更事件只表示 Store 已接受的变化，
    /// 供 UI 标记刷新，不携带 UI 类型。
    /// </para>
    /// <para>本类不是线程安全的，约定在应用主线程使用。</para>
    /// </summary>
    public sealed class EntityStore
    {
        private readonly Dictionary<string, Entry> entriesById;
        private readonly IndexBucket allIds;
        private readonly Dictionary<string, IndexBucket> names;
        private readonly Dictionary<string, IndexBucket> tags;
        private readonly Dictionary<string, IndexBucket> types;

        /// <summary>创建空实体存储。</summary>
        public EntityStore()
        {
            this.entriesById = new Dictionary<string, Entry>(StringComparer.Ordinal);
            this.allIds = new IndexBucket();
            this.names = new Dictionary<string, IndexBucket>(StringComparer.Ordinal);
            this.tags = new Dictionary<string, IndexBucket>(StringComparer.Ordinal);
            this.types = new Dictionary<string, IndexBucket>(StringComparer.Ordinal);
        }

        /// <summary>Store 已接受一次变化后触发。UI 可订阅并标记列表/树需要刷新。</summary>
        public event EventHandler<EntityStoreChangedEventArgs>? Changed;

        /// <summary>当前实体数量。</summary>
        public int Count
        {
            get
            {
                return this.entriesById.Count;
            }
        }

        /// <summary>尝试按 Id 取得实体。</summary>
        /// <param name="id">稳定实体 id。</param>
        /// <param name="item">找到时写入存储项，否则为 null。</param>
        /// <returns>存在时为 true。</returns>
        /// <exception cref="ArgumentException"><paramref name="id"/> 为空时抛出。</exception>
        public bool TryGet(string id, [NotNullWhen(true)] out EntityStoreItem? item)
        {
            ValidateId(id);
            Entry? entry;
            if (this.entriesById.TryGetValue(id, out entry) == false)
            {
                item = null;
                return false;
            }

            item = entry.ToItem();
            return true;
        }

        /// <summary>按 Id 取得实体。</summary>
        /// <param name="id">稳定实体 id。</param>
        /// <returns>存储项。</returns>
        /// <exception cref="ArgumentException"><paramref name="id"/> 为空时抛出。</exception>
        /// <exception cref="KeyNotFoundException">实体不存在时抛出。</exception>
        public EntityStoreItem Get(string id)
        {
            EntityStoreItem? item;
            if (this.TryGet(id, out item) == false)
            {
                throw new KeyNotFoundException("实体不存在：" + id);
            }

            return item;
        }

        /// <summary>添加实体。</summary>
        /// <param name="entity">实体。</param>
        /// <param name="typeId">稳定实体类型 id。</param>
        /// <exception cref="ArgumentNullException"><paramref name="entity"/> 为 null 时抛出。</exception>
        /// <exception cref="ArgumentException">类型 id 为空时抛出。</exception>
        /// <exception cref="InvalidOperationException">实体 Id 已存在时抛出。</exception>
        public void Add(Entity entity, string typeId)
        {
            EntityStoreItem item = new EntityStoreItem(entity, typeId);
            if (this.entriesById.ContainsKey(item.Entity.Id))
            {
                throw new InvalidOperationException("实体 Id 已存在：" + item.Entity.Id);
            }

            this.AddEntry(item);
            this.RaiseChanged(EntityStoreChangeKind.Added, new string[] { item.Entity.Id });
        }

        /// <summary>移除实体。</summary>
        /// <param name="id">稳定实体 id。</param>
        /// <returns>实际移除时为 true。</returns>
        /// <exception cref="ArgumentException"><paramref name="id"/> 为空时抛出。</exception>
        public bool Remove(string id)
        {
            ValidateId(id);
            Entry? entry;
            if (this.entriesById.TryGetValue(id, out entry) == false)
            {
                return false;
            }

            this.RemoveEntry(entry);
            this.RaiseChanged(EntityStoreChangeKind.Removed, new string[] { id });
            return true;
        }

        /// <summary>清空全部实体。</summary>
        /// <returns>至少移除一个实体时为 true。</returns>
        public bool Clear()
        {
            if (this.entriesById.Count == 0)
            {
                return false;
            }

            List<string> removedIds = new List<string>(this.entriesById.Count);
            foreach (string id in this.allIds.Snapshot())
            {
                removedIds.Add(id);
            }

            this.entriesById.Clear();
            this.allIds.Clear();
            this.names.Clear();
            this.tags.Clear();
            this.types.Clear();
            this.RaiseChanged(EntityStoreChangeKind.Cleared, removedIds);
            return true;
        }
        /// <summary>刷新指定实体在 Name/Tag/Type 索引中的位置，并发出 Updated 通知。</summary>
        /// <param name="id">稳定实体 id。</param>
        /// <returns>实体存在并完成刷新时为 true。</returns>
        /// <exception cref="ArgumentException"><paramref name="id"/> 为空时抛出。</exception>
        public bool Refresh(string id)
        {
            ValidateId(id);
            Entry? entry;
            if (this.entriesById.TryGetValue(id, out entry) == false)
            {
                return false;
            }

            this.RemoveIndexes(entry);
            this.AddIndexes(entry);
            this.RaiseChanged(EntityStoreChangeKind.Updated, new string[] { id });
            return true;
        }

        /// <summary>按精确名称查询。</summary>
        /// <param name="name">实体名称。</param>
        /// <returns>按存储顺序排列的匹配项。</returns>
        /// <exception cref="ArgumentException"><paramref name="name"/> 为空时抛出。</exception>
        public IReadOnlyList<EntityStoreItem> FindByName(string name)
        {
            ValidateName(name);
            return this.Materialize(GetBucket(this.names, name));
        }

        /// <summary>按标签查询。</summary>
        /// <param name="tag">标签。</param>
        /// <returns>按存储顺序排列的匹配项。</returns>
        /// <exception cref="ArgumentException"><paramref name="tag"/> 为空时抛出。</exception>
        public IReadOnlyList<EntityStoreItem> FindByTag(string tag)
        {
            ValidateName(tag);
            return this.Materialize(GetBucket(this.tags, tag));
        }

        /// <summary>按实体类型查询。</summary>
        /// <param name="typeId">稳定类型 id。</param>
        /// <returns>按存储顺序排列的匹配项。</returns>
        /// <exception cref="ArgumentException"><paramref name="typeId"/> 为空时抛出。</exception>
        public IReadOnlyList<EntityStoreItem> FindByType(string typeId)
        {
            ValidateName(typeId);
            return this.Materialize(GetBucket(this.types, typeId));
        }

        /// <summary>执行名称、类型和标签的组合查询。</summary>
        /// <param name="query">查询条件。</param>
        /// <returns>满足全部条件的存储项。</returns>
        /// <exception cref="ArgumentNullException"><paramref name="query"/> 为 null 时抛出。</exception>
        public IReadOnlyList<EntityStoreItem> Query(EntityStoreQuery query)
        {
            if (query == null)
            {
                throw new ArgumentNullException(nameof(query));
            }

            IndexBucket? candidate = null;
            if (query.TypeId != null)
            {
                IndexBucket typeBucket = GetBucket(this.types, query.TypeId);
                if (typeBucket.Count == 0)
                {
                    return new List<EntityStoreItem>(0);
                }

                candidate = typeBucket;
            }

            if (query.Name != null)
            {
                IndexBucket nameBucket = GetBucket(this.names, query.Name);
                if (nameBucket.Count == 0)
                {
                    return new List<EntityStoreItem>(0);
                }

                if (candidate == null || nameBucket.Count < candidate.Count)
                {
                    candidate = nameBucket;
                }
            }

            for (int tagIndex = 0; tagIndex < query.Tags.Count; tagIndex++)
            {
                IndexBucket tagBucket = GetBucket(this.tags, query.Tags[tagIndex]);
                if (tagBucket.Count == 0)
                {
                    return new List<EntityStoreItem>(0);
                }

                if (candidate == null || tagBucket.Count < candidate.Count)
                {
                    candidate = tagBucket;
                }
            }

            if (candidate == null)
            {
                candidate = this.allIds;
            }

            List<EntityStoreItem> result = new List<EntityStoreItem>(candidate.Count);
            IReadOnlyList<string> ids = candidate.Snapshot();
            for (int index = 0; index < ids.Count; index++)
            {
                Entry? entry;
                if (this.entriesById.TryGetValue(ids[index], out entry) == false)
                {
                    continue;
                }

                EntityStoreItem item = entry.ToItem();
                if (query.Matches(item))
                {
                    result.Add(item);
                }
            }

            return result;
        }

        /// <summary>按存储顺序导出全部实体。</summary>
        /// <returns>实体存储项的只读快照。</returns>
        public IReadOnlyList<EntityStoreItem> ExportBatch()
        {
            return this.Materialize(this.allIds);
        }

        /// <summary>
        /// 批量导入实体。调用方应先完成全部项的构造；本方法会先验证整批 Id，再一次性修改索引，
        /// 避免出现部分成功的批次。
        /// </summary>
        /// <param name="items">待导入项。</param>
        /// <param name="mode">既有 Id 的处理策略。</param>
        /// <returns>实际新增或替换的实体数量。</returns>
        /// <exception cref="ArgumentNullException"><paramref name="items"/> 为 null 时抛出。</exception>
        /// <exception cref="ArgumentException">批次内 Id 重复或包含 null 项时抛出。</exception>
        /// <exception cref="InvalidOperationException">拒绝覆盖模式下发现既有 Id 时抛出。</exception>
        public int ImportBatch(IReadOnlyList<EntityStoreItem> items, EntityStoreImportMode mode)
        {
            if (items == null)
            {
                throw new ArgumentNullException(nameof(items));
            }

            if (mode != EntityStoreImportMode.RejectExisting && mode != EntityStoreImportMode.ReplaceExisting)
            {
                throw new ArgumentOutOfRangeException(nameof(mode), mode, "未知批量导入模式。");
            }

            HashSet<string> batchIds = new HashSet<string>(StringComparer.Ordinal);
            for (int index = 0; index < items.Count; index++)
            {
                EntityStoreItem? item = items[index];
                if (item == null)
                {
                    throw new ArgumentException("批量导入不能包含 null 项。", nameof(items));
                }

                if (batchIds.Add(item.Entity.Id) == false)
                {
                    throw new ArgumentException("批量导入包含重复实体 Id：" + item.Entity.Id, nameof(items));
                }

                if (mode == EntityStoreImportMode.RejectExisting && this.entriesById.ContainsKey(item.Entity.Id))
                {
                    throw new InvalidOperationException("批量导入与既有实体 Id 冲突：" + item.Entity.Id);
                }
            }

            List<string> affectedIds = new List<string>(items.Count);
            for (int index = 0; index < items.Count; index++)
            {
                EntityStoreItem item = items[index];
                Entry? existing;
                if (this.entriesById.TryGetValue(item.Entity.Id, out existing))
                {
                    this.RemoveIndexes(existing);
                    existing.Entity = item.Entity;
                    existing.TypeId = item.TypeId;
                    this.AddIndexes(existing);
                }
                else
                {
                    this.AddEntry(item);
                }

                affectedIds.Add(item.Entity.Id);
            }

            if (affectedIds.Count > 0)
            {
                this.RaiseChanged(EntityStoreChangeKind.BatchImported, affectedIds);
            }

            return affectedIds.Count;
        }
        /// <summary>添加一个已经验证过 Id 的存储项。</summary>
        private void AddEntry(EntityStoreItem item)
        {
            Entry entry = new Entry(item);
            this.entriesById.Add(item.Entity.Id, entry);
            this.allIds.Add(item.Entity.Id);
            this.AddIndexes(entry);
        }

        /// <summary>移除条目与全部索引。</summary>
        private void RemoveEntry(Entry entry)
        {
            this.RemoveIndexes(entry);
            this.entriesById.Remove(entry.Entity.Id);
            this.allIds.Remove(entry.Entity.Id);
        }

        /// <summary>按条目当前字段重建名称、标签和类型索引位置。</summary>
        private void AddIndexes(Entry entry)
        {
            entry.CaptureIndexedPosition();
            AddToBucket(this.names, entry.IndexedName, entry.Entity.Id);
            for (int index = 0; index < entry.IndexedTags.Count; index++)
            {
                AddToBucket(this.tags, entry.IndexedTags[index], entry.Entity.Id);
            }

            AddToBucket(this.types, entry.TypeId, entry.Entity.Id);
        }

        /// <summary>按上一次捕获的索引字段移除索引位置。</summary>
        private void RemoveIndexes(Entry entry)
        {
            RemoveFromBucket(this.names, entry.IndexedName, entry.Entity.Id);
            for (int index = 0; index < entry.IndexedTags.Count; index++)
            {
                RemoveFromBucket(this.tags, entry.IndexedTags[index], entry.Entity.Id);
            }

            RemoveFromBucket(this.types, entry.TypeId, entry.Entity.Id);
        }

        /// <summary>向指定多值索引添加 id。</summary>
        private static void AddToBucket(Dictionary<string, IndexBucket> index, string key, string id)
        {
            IndexBucket? bucket;
            if (index.TryGetValue(key, out bucket) == false)
            {
                bucket = new IndexBucket();
                index.Add(key, bucket);
            }

            bucket.Add(id);
        }

        /// <summary>从指定多值索引移除 id；空桶随即删除。</summary>
        private static void RemoveFromBucket(Dictionary<string, IndexBucket> index, string key, string id)
        {
            IndexBucket? bucket;
            if (index.TryGetValue(key, out bucket) == false)
            {
                return;
            }

            bucket.Remove(id);
            if (bucket.Count == 0)
            {
                index.Remove(key);
            }
        }

        /// <summary>取得索引桶；不存在时返回空桶，不修改字典。</summary>
        private static IndexBucket GetBucket(Dictionary<string, IndexBucket> index, string key)
        {
            IndexBucket? bucket;
            if (index.TryGetValue(key, out bucket))
            {
                return bucket;
            }

            return new IndexBucket();
        }

        /// <summary>把索引桶中的 id 物化为存储项快照。</summary>
        private IReadOnlyList<EntityStoreItem> Materialize(IndexBucket bucket)
        {
            IReadOnlyList<string> ids = bucket.Snapshot();
            List<EntityStoreItem> items = new List<EntityStoreItem>(ids.Count);
            for (int index = 0; index < ids.Count; index++)
            {
                Entry? entry;
                if (this.entriesById.TryGetValue(ids[index], out entry))
                {
                    items.Add(entry.ToItem());
                }
            }

            return items;
        }

        /// <summary>发出 Store 变化通知。</summary>
        private void RaiseChanged(EntityStoreChangeKind kind, IReadOnlyList<string> ids)
        {
            EventHandler<EntityStoreChangedEventArgs>? handler = this.Changed;
            if (handler != null)
            {
                handler(this, new EntityStoreChangedEventArgs(kind, ids));
            }
        }

        /// <summary>验证实体 id。</summary>
        private static void ValidateId(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("实体 id 不能为空。", nameof(id));
            }
        }

        /// <summary>验证名称、标签或类型过滤值。</summary>
        private static void ValidateName(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException("查询值不能为空。", nameof(value));
            }
        }
        /// <summary>Store 内部条目，保存实体、类型及上一次索引位置。</summary>
        private sealed class Entry
        {
            private Entity entity;
            private string typeId;
            private string indexedName;
            private List<string> indexedTags;

            /// <summary>创建条目并捕获当前索引位置。</summary>
            public Entry(EntityStoreItem item)
            {
                this.entity = item.Entity;
                this.typeId = item.TypeId;
                this.indexedName = string.Empty;
                this.indexedTags = new List<string>();
                this.CaptureIndexedPosition();
            }

            /// <summary>实体。</summary>
            public Entity Entity
            {
                get
                {
                    return this.entity;
                }

                set
                {
                    if (value == null)
                    {
                        throw new ArgumentNullException(nameof(this.Entity));
                    }

                    this.entity = value;
                }
            }

            /// <summary>实体类型 id。</summary>
            public string TypeId
            {
                get
                {
                    return this.typeId;
                }

                set
                {
                    if (string.IsNullOrWhiteSpace(value))
                    {
                        throw new ArgumentException("实体类型 id 不能为空。", nameof(this.TypeId));
                    }

                    this.typeId = value;
                }
            }

            /// <summary>上一次写入名称索引的名称。</summary>
            public string IndexedName
            {
                get
                {
                    return this.indexedName;
                }
            }

            /// <summary>上一次写入标签索引的标签快照。</summary>
            public IReadOnlyList<string> IndexedTags
            {
                get
                {
                    return this.indexedTags;
                }
            }

            /// <summary>捕获当前 Name/Tags，供下一次失效使用。</summary>
            public void CaptureIndexedPosition()
            {
                this.indexedName = this.entity.Name;
                this.indexedTags = new List<string>(this.entity.Tags.Count);
                for (int index = 0; index < this.entity.Tags.Count; index++)
                {
                    this.indexedTags.Add(this.entity.Tags[index]);
                }
            }

            /// <summary>转换为公共存储项。</summary>
            public EntityStoreItem ToItem()
            {
                return new EntityStoreItem(this.entity, this.typeId);
            }
        }
        /// <summary>保持插入顺序且支持 O(1) 添加/移除的字符串 id 桶。</summary>
        private sealed class IndexBucket
        {
            private readonly LinkedList<string> ids;
            private readonly Dictionary<string, LinkedListNode<string>> nodesById;

            /// <summary>创建空桶。</summary>
            public IndexBucket()
            {
                this.ids = new LinkedList<string>();
                this.nodesById = new Dictionary<string, LinkedListNode<string>>(StringComparer.Ordinal);
            }

            /// <summary>桶内 id 数量。</summary>
            public int Count
            {
                get
                {
                    return this.nodesById.Count;
                }
            }

            /// <summary>添加唯一 id。</summary>
            public void Add(string id)
            {
                if (this.nodesById.ContainsKey(id))
                {
                    return;
                }

                LinkedListNode<string> node = this.ids.AddLast(id);
                this.nodesById.Add(id, node);
            }

            /// <summary>移除 id。</summary>
            public void Remove(string id)
            {
                LinkedListNode<string>? node;
                if (this.nodesById.TryGetValue(id, out node) == false)
                {
                    return;
                }

                this.ids.Remove(node);
                this.nodesById.Remove(id);
            }

            /// <summary>清空桶。</summary>
            public void Clear()
            {
                this.ids.Clear();
                this.nodesById.Clear();
            }

            /// <summary>返回按插入顺序排列的 id 快照。</summary>
            public IReadOnlyList<string> Snapshot()
            {
                List<string> result = new List<string>(this.nodesById.Count);
                LinkedListNode<string>? current = this.ids.First;
                while (current != null)
                {
                    result.Add(current.Value);
                    current = current.Next;
                }

                return result;
            }
        }
    }
}