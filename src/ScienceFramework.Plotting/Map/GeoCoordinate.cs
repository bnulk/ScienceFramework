using System;
using System.Globalization;

namespace ScienceFramework.Plotting
{
    /// <summary>
    /// 地理坐标：经度和纬度，单位为度。
    /// <para>
    /// 经度范围为 [-180, 180]，纬度范围为 [-90, 90]。坐标不在这里做经度环绕，
    /// 因为跨 180 度经线的线或多边形需要由更高层显式拆分；静默环绕会把
    /// 一条本应跨日界线的短边错误画成绕全球的长边。
    /// </para>
    /// </summary>
    public readonly struct GeoCoordinate : IEquatable<GeoCoordinate>
    {
        /// <summary>经度，单位为度。</summary>
        public readonly double Longitude;

        /// <summary>纬度，单位为度。</summary>
        public readonly double Latitude;

        /// <summary>
        /// 创建地理坐标。
        /// </summary>
        /// <param name="longitude">经度，范围 [-180, 180]。</param>
        /// <param name="latitude">纬度，范围 [-90, 90]。</param>
        /// <exception cref="ArgumentOutOfRangeException">经度或纬度非有限值或超出范围时抛出。</exception>
        public GeoCoordinate(double longitude, double latitude)
        {
            if (double.IsFinite(longitude) == false || longitude < -180.0 || longitude > 180.0)
            {
                throw new ArgumentOutOfRangeException(nameof(longitude), longitude, "经度必须是 [-180, 180] 内的有限值。");
            }

            if (double.IsFinite(latitude) == false || latitude < -90.0 || latitude > 90.0)
            {
                throw new ArgumentOutOfRangeException(nameof(latitude), latitude, "纬度必须是 [-90, 90] 内的有限值。");
            }

            this.Longitude = longitude;
            this.Latitude = latitude;
        }

        /// <summary>判断两个地理坐标是否完全相等。</summary>
        /// <param name="other">另一个地理坐标。</param>
        /// <returns>经度与纬度都相等时返回 true。</returns>
        public bool Equals(GeoCoordinate other)
        {
            return this.Longitude == other.Longitude && this.Latitude == other.Latitude;
        }

        /// <summary>判断与任意对象是否相等。</summary>
        /// <param name="obj">待比较对象。</param>
        /// <returns>类型与坐标都相等时返回 true。</returns>
        public override bool Equals(object? obj)
        {
            if (obj == null)
            {
                return false;
            }

            if (obj.GetType() != typeof(GeoCoordinate))
            {
                return false;
            }

            GeoCoordinate other = (GeoCoordinate)obj;
            return this.Equals(other);
        }

        /// <summary>计算哈希值。</summary>
        /// <returns>由经度和纬度组合得到的哈希值。</returns>
        public override int GetHashCode()
        {
            return HashCode.Combine(this.Longitude, this.Latitude);
        }

        /// <summary>返回便于调试的文本表示。</summary>
        /// <returns>形如 GeoCoordinate(lon, lat) 的字符串。</returns>
        public override string ToString()
        {
            return string.Format(
                CultureInfo.InvariantCulture,
                "GeoCoordinate({0:F6}, {1:F6})",
                this.Longitude,
                this.Latitude);
        }
    }
}