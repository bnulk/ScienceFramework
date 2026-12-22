using System;

namespace ScienceFramework.Samples.ScienceAtlas
{
    /// <summary>
    /// 地图演示锚点。坐标只用于验证节点层与地图层组合，不是历史地点数据库。
    /// </summary>
    internal sealed class AtlasDemoPlacement
    {
        private readonly string identityKey;
        private readonly string displayName;
        private readonly double longitude;
        private readonly double latitude;

        /// <summary>
        /// 创建演示锚点。
        /// </summary>
        internal AtlasDemoPlacement(
            string identityKey,
            string displayName,
            double longitude,
            double latitude)
        {
            if (string.IsNullOrWhiteSpace(identityKey))
            {
                throw new ArgumentException("演示锚点键不能为空。", nameof(identityKey));
            }

            if (displayName == null)
            {
                throw new ArgumentNullException(nameof(displayName));
            }

            if (double.IsFinite(longitude) == false || longitude < -180.0 || longitude > 180.0)
            {
                throw new ArgumentOutOfRangeException(nameof(longitude), longitude, "演示经度必须在 [-180, 180] 内。");
            }

            if (double.IsFinite(latitude) == false || latitude < -90.0 || latitude > 90.0)
            {
                throw new ArgumentOutOfRangeException(nameof(latitude), latitude, "演示纬度必须在 [-90, 90] 内。");
            }

            this.identityKey = identityKey;
            this.displayName = displayName;
            this.longitude = longitude;
            this.latitude = latitude;
        }

        /// <summary>参与者稳定键。</summary>
        internal string IdentityKey
        {
            get
            {
                return this.identityKey;
            }
        }

        /// <summary>显示名称。</summary>
        internal string DisplayName
        {
            get
            {
                return this.displayName;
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
    }
}
