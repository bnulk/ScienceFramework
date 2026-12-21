using System;

namespace ScienceFramework.Plotting
{
    /// <summary>地图要素基类，保存图层内稳定的字符串 id。</summary>
    public abstract class MapFeature
    {
        private readonly string id;

        /// <summary>创建地图要素。</summary>
        /// <param name="id">稳定要素 id。</param>
        /// <exception cref="ArgumentException"><paramref name="id"/> 为空时抛出。</exception>
        protected MapFeature(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("地图要素 id 不能为空。", nameof(id));
            }

            this.id = id;
        }

        /// <summary>稳定要素 id。</summary>
        public string Id
        {
            get
            {
                return this.id;
            }
        }
    }
}