using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace ScienceFramework.Plotting
{
    /// <summary>
    /// 地图多边形要素。当前只支持一个简单外环，不支持洞或自相交轮廓。
    /// </summary>
    public sealed class MapPolygonFeature : MapFeature
    {
        private readonly GeoCoordinate[] ring;
        private readonly ReadOnlyCollection<GeoCoordinate> ringView;

        /// <summary>创建多边形要素。</summary>
        /// <param name="id">稳定要素 id。</param>
        /// <param name="ring">外环顶点，至少三个；最后一点不需要重复第一点。</param>
        /// <exception cref="ArgumentNullException"><paramref name="ring"/> 为 null 时抛出。</exception>
        /// <exception cref="ArgumentOutOfRangeException">顶点少于三个时抛出。</exception>
        public MapPolygonFeature(string id, IReadOnlyList<GeoCoordinate> ring)
            : base(id)
        {
            if (ring == null)
            {
                throw new ArgumentNullException(nameof(ring));
            }

            if (ring.Count < 3)
            {
                throw new ArgumentOutOfRangeException(nameof(ring), ring.Count, "多边形至少需要三个顶点。");
            }

            this.ring = new GeoCoordinate[ring.Count];
            for (int index = 0; index < ring.Count; index++)
            {
                this.ring[index] = ring[index];
            }

            this.ringView = new ReadOnlyCollection<GeoCoordinate>(this.ring);
        }

        /// <summary>外环顶点只读视图。</summary>
        public IReadOnlyList<GeoCoordinate> Ring
        {
            get
            {
                return this.ringView;
            }
        }
    }
}