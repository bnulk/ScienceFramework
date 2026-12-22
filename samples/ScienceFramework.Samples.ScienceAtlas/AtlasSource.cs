using System;

namespace ScienceFramework.Samples.ScienceAtlas
{
    /// <summary>
    /// 静态来源记录。UI 只读取标题与地址，不修改来源数据。
    /// </summary>
    internal sealed class AtlasSource
    {
        private readonly string id;
        private readonly string title;
        private readonly string url;

        /// <summary>
        /// 创建来源记录。
        /// </summary>
        /// <param name="id">稳定来源 id。</param>
        /// <param name="title">来源标题。</param>
        /// <param name="url">公开地址；没有地址时为空串。</param>
        internal AtlasSource(string id, string title, string url)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("来源 id 不能为空。", nameof(id));
            }

            if (title == null)
            {
                throw new ArgumentNullException(nameof(title));
            }

            if (url == null)
            {
                throw new ArgumentNullException(nameof(url));
            }

            this.id = id;
            this.title = title;
            this.url = url;
        }

        /// <summary>稳定来源 id。</summary>
        internal string Id
        {
            get
            {
                return this.id;
            }
        }

        /// <summary>来源标题。</summary>
        internal string Title
        {
            get
            {
                return this.title;
            }
        }

        /// <summary>来源公开地址。</summary>
        internal string Url
        {
            get
            {
                return this.url;
            }
        }
    }
}
