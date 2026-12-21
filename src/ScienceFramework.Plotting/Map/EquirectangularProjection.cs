using System;
using System.Numerics;

namespace ScienceFramework.Plotting
{
    /// <summary>
    /// 等距圆柱投影：x = longitude / 180，y = latitude / 90。
    /// <para>
    /// 这是经纬度直接线性映射，计算简单、没有极点奇异性，但高纬度面积会
    /// 明显拉伸。它适合作为调试、粗略世界图和低数据量的默认投影。
    /// </para>
    /// </summary>
    public sealed class EquirectangularProjection : IMapProjection
    {
        /// <summary>投影名称。</summary>
        public string Name
        {
            get
            {
                return "Equirectangular";
            }
        }

        /// <summary>允许的最大绝对纬度。</summary>
        public double MaximumLatitude
        {
            get
            {
                return 90.0;
            }
        }

        /// <summary>
        /// 把经纬度线性映射到归一化平面。
        /// </summary>
        /// <param name="coordinate">地理坐标。</param>
        /// <returns>归一化平面坐标。</returns>
        public Vector2 Project(GeoCoordinate coordinate)
        {
            double x = coordinate.Longitude / 180.0;
            double y = coordinate.Latitude / 90.0;
            return new Vector2((float)x, (float)y);
        }

        /// <summary>
        /// 把归一化平面映射回经纬度。
        /// </summary>
        /// <param name="projectedPoint">归一化平面坐标。</param>
        /// <returns>地理坐标。</returns>
        /// <exception cref="ArgumentOutOfRangeException">坐标非有限值或超出经纬度范围时抛出。</exception>
        public GeoCoordinate Unproject(Vector2 projectedPoint)
        {
            if (float.IsFinite(projectedPoint.X) == false || float.IsFinite(projectedPoint.Y) == false)
            {
                throw new ArgumentOutOfRangeException(nameof(projectedPoint), projectedPoint, "投影坐标必须是有限值。");
            }

            double longitude = (double)projectedPoint.X * 180.0;
            double latitude = (double)projectedPoint.Y * 90.0;
            return new GeoCoordinate(longitude, latitude);
        }
    }
}