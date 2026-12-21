namespace ScienceFramework.Plotting
{
    /// <summary>地图点要素。</summary>
    public sealed class MapPointFeature : MapFeature
    {
        private readonly GeoCoordinate coordinate;

        /// <summary>创建点要素。</summary>
        /// <param name="id">稳定要素 id。</param>
        /// <param name="coordinate">点坐标。</param>
        public MapPointFeature(string id, GeoCoordinate coordinate)
            : base(id)
        {
            this.coordinate = coordinate;
        }

        /// <summary>点坐标。</summary>
        public GeoCoordinate Coordinate
        {
            get
            {
                return this.coordinate;
            }
        }
    }
}