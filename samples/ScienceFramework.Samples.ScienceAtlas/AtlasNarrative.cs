using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace ScienceFramework.Samples.ScienceAtlas
{
    /// <summary>
    /// 叙事组织：标题、核心问题和若干展示线程。
    /// </summary>
    internal sealed class AtlasNarrative
    {
        private readonly string id;
        private readonly string title;
        private readonly string coreQuestion;
        private readonly ReadOnlyCollection<AtlasThread> threads;

        /// <summary>
        /// 创建叙事。
        /// </summary>
        internal AtlasNarrative(
            string id,
            string title,
            string coreQuestion,
            IReadOnlyList<AtlasThread> threads)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("叙事 id 不能为空。", nameof(id));
            }

            if (title == null)
            {
                throw new ArgumentNullException(nameof(title));
            }

            if (coreQuestion == null)
            {
                throw new ArgumentNullException(nameof(coreQuestion));
            }

            if (threads == null)
            {
                throw new ArgumentNullException(nameof(threads));
            }

            List<AtlasThread> copy = new List<AtlasThread>(threads.Count);
            for (int index = 0; index < threads.Count; index++)
            {
                copy.Add(threads[index]);
            }

            this.id = id;
            this.title = title;
            this.coreQuestion = coreQuestion;
            this.threads = new ReadOnlyCollection<AtlasThread>(copy);
        }

        /// <summary>稳定叙事 id。</summary>
        internal string Id
        {
            get
            {
                return this.id;
            }
        }

        /// <summary>叙事标题。</summary>
        internal string Title
        {
            get
            {
                return this.title;
            }
        }

        /// <summary>核心问题。</summary>
        internal string CoreQuestion
        {
            get
            {
                return this.coreQuestion;
            }
        }

        /// <summary>展示线程。</summary>
        internal IReadOnlyList<AtlasThread> Threads
        {
            get
            {
                return this.threads;
            }
        }
    }
}
