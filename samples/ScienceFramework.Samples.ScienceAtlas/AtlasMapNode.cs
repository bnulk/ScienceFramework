using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace ScienceFramework.Samples.ScienceAtlas
{
    /// <summary>
    /// 地图上的参与者节点。来自事件的参与者，不代表当前数据已经核验了历史地点。
    /// </summary>
    internal sealed class AtlasMapNode
    {
        private readonly string identityKey;
        private readonly string personId;
        private readonly string name;
        private readonly string archiveNumber;
        private readonly double longitude;
        private readonly double latitude;
        private readonly List<string> eventIds;
        private readonly ReadOnlyCollection<string> eventIdsView;

        /// <summary>
        /// 创建地图节点。
        /// </summary>
        internal AtlasMapNode(
            string identityKey,
            string personId,
            string name,
            string archiveNumber,
            double longitude,
            double latitude)
        {
            if (string.IsNullOrWhiteSpace(identityKey))
            {
                throw new ArgumentException("节点键不能为空。", nameof(identityKey));
            }

            if (personId == null)
            {
                throw new ArgumentNullException(nameof(personId));
            }

            if (name == null)
            {
                throw new ArgumentNullException(nameof(name));
            }

            if (archiveNumber == null)
            {
                throw new ArgumentNullException(nameof(archiveNumber));
            }

            this.identityKey = identityKey;
            this.personId = personId;
            this.name = name;
            this.archiveNumber = archiveNumber;
            this.longitude = longitude;
            this.latitude = latitude;
            this.eventIds = new List<string>(4);
            this.eventIdsView = new ReadOnlyCollection<string>(this.eventIds);
        }

        /// <summary>参与者稳定键。</summary>
        internal string IdentityKey
        {
            get
            {
                return this.identityKey;
            }
        }

        /// <summary>关联科学家 id；没有已入库档案时为空串。</summary>
        internal string PersonId
        {
            get
            {
                return this.personId;
            }
        }

        /// <summary>显示名称。</summary>
        internal string Name
        {
            get
            {
                return this.name;
            }
        }

        /// <summary>档案编号；无档案时显示短横线。</summary>
        internal string ArchiveNumber
        {
            get
            {
                return this.archiveNumber;
            }
        }

        /// <summary>演示经度。</summary>
        internal double Longitude
        {
            get
            {
                return this.longitude;
            }
        }

        /// <summary>演示纬度。</summary>
        internal double Latitude
        {
            get
            {
                return this.latitude;
            }
        }

        /// <summary>关联事件 id 只读视图。</summary>
        internal IReadOnlyList<string> EventIds
        {
            get
            {
                return this.eventIdsView;
            }
        }

        /// <summary>
        /// 添加关联事件，重复事件被忽略。
        /// </summary>
        internal void AddEventId(string eventId)
        {
            if (string.IsNullOrWhiteSpace(eventId))
            {
                throw new ArgumentException("事件 id 不能为空。", nameof(eventId));
            }

            if (this.eventIds.Contains(eventId) == false)
            {
                this.eventIds.Add(eventId);
            }
        }
    }
}
