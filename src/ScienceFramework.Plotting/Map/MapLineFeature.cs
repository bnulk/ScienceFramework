using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace ScienceFramework.Plotting
{
    /// <summary>地图折线要素。折线至少包含两个地理坐标顶点。</summary>
    public sealed class MapLineFeature : MapFeature
    {
        private readonly GeoCoordinate[] coordinates;
        private readonly ReadOnlyCollection<GeoCoordinate> coordinatesView;

        /// <summary>创建折线要素。</summary>
        /// <param name="id">稳定要素 id。</param>
        /// <param name="coordinates">折线顶点，至少两个。</param>
        /// <exception cref="ArgumentNullException"><paramref name="coordinates"/> 为 null 时抛出。</exception>
        /// <exception cref="ArgumentOutOfRangeException">顶点少于两个时抛出。</exception>
        public MapLineFeature(string id, IReadOnlyList<GeoCoordinate> coordinates)
            : base(id)
        {
            if (coordinates == null)
            {
                throw new ArgumentNullException(nameof(coordinates));
            }

            if (coordinates.Count < 2)
            {
                throw new ArgumentOutOfRangeException(nameof(coordinates), coordinates.Count, "折线至少需要两个顶点。");
            }

            this.coordinates = new GeoCoordinate[coordinates.Count];
            for (int index = 0; index < coordinates.Count; index++)
            {
                this.coordinates[index] = coordinates[index];
            }

            this.coordinatesView = new ReadOnlyCollection<GeoCoordinate>(this.coordinates);
        }

        /// <summary>折线顶点只读视图。</summary>
        public IReadOnlyList<GeoCoordinate> Coordinates
        {
            get
            {
                return this.coordinatesView;
            }
        }
    }
}