using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace ScienceFramework.Samples.ScienceAtlas
{
    /// <summary>
    /// 叙事中的一条展示线程。
    /// </summary>
    internal sealed class AtlasThread
    {
        private readonly string id;
        private readonly string title;
        private readonly ReadOnlyCollection<string> eventIds;

        /// <summary>
        /// 创建叙事线程。
        /// </summary>
        internal AtlasThread(string id, string title, IReadOnlyList<string> eventIds)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("线程 id 不能为空。", nameof(id));
            }

            if (title == null)
            {
                throw new ArgumentNullException(nameof(title));
            }

            if (eventIds == null)
            {
                throw new ArgumentNullException(nameof(eventIds));
            }

            List<string> copy = new List<string>(eventIds.Count);
            for (int index = 0; index < eventIds.Count; index++)
            {
                copy.Add(eventIds[index]);
            }

            this.id = id;
            this.title = title;
            this.eventIds = new ReadOnlyCollection<string>(copy);
        }

        /// <summary>稳定线程 id。</summary>
        internal string Id
        {
            get
            {
                return this.id;
            }
        }

        /// <summary>线程标题。</summary>
        internal string Title
        {
            get
            {
                return this.title;
            }
        }

        /// <summary>线程内事件 id 顺序。</summary>
        internal IReadOnlyList<string> EventIds
        {
            get
            {
                return this.eventIds;
            }
        }
    }
}
