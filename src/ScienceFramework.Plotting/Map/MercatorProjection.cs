using System;
using System.Numerics;

namespace ScienceFramework.Plotting
{
    /// <summary>
    /// 墨卡托投影，采用归一化形式：
    /// x = longitude / 180，y = ln(tan(pi/4 + latitudeRad / 2)) / pi。
    /// <para>
    /// 纬度必须限制在 ±85.0511287798066 度；超过该范围时 tan 项趋于无穷，
    /// y 不再能可靠表示。极限纬度由 <see cref="MaximumLatitude"/> 返回。
    /// </para>
    /// <para>
    /// 该投影在低纬度近似保角，但会放大高纬度面积；它适合导航和需要方向保持的
    /// 地图视图，不适合面积统计。
    /// </para>
    /// </summary>
    public sealed class MercatorProjection : IMapProjection
    {
        /// <summary>墨卡托投影可表示的最大绝对纬度。</summary>
        public const double MaximumRepresentableLatitude = 85.0511287798066;

        /// <summary>投影名称。</summary>
        public string Name
        {
            get
            {
                return "Mercator";
            }
        }

        /// <summary>允许的最大绝对纬度。</summary>
        public double MaximumLatitude
        {
            get
            {
                return MaximumRepresentableLatitude;
            }
        }

        /// <summary>
        /// 把经纬度投影到归一化平面。
        /// </summary>
        /// <param name="coordinate">地理坐标。</param>
        /// <returns>归一化平面坐标。</returns>
        /// <exception cref="ArgumentOutOfRangeException">绝对纬度超过可表示范围时抛出。</exception>
        public Vector2 Project(GeoCoordinate coordinate)
        {
            if (Math.Abs(coordinate.Latitude) > MaximumRepresentableLatitude)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(coordinate),
                    coordinate,
                    "墨卡托投影不支持绝对值超过 85.0511287798066 度的纬度。");
            }

            double longitude = coordinate.Longitude / 180.0;
            double latitudeRadians = coordinate.Latitude * Math.PI / 180.0;
            double y = Math.Log(Math.Tan(Math.PI * 0.25 + latitudeRadians * 0.5)) / Math.PI;
            return new Vector2((float)longitude, (float)y);
        }

        /// <summary>
        /// 把归一化平面反投影为经纬度。
        /// </summary>
        /// <param name="projectedPoint">归一化平面坐标。</param>
        /// <returns>地理坐标。</returns>
        /// <exception cref="ArgumentOutOfRangeException">坐标非有限值或超出投影范围时抛出。</exception>
        public GeoCoordinate Unproject(Vector2 projectedPoint)
        {
            if (float.IsFinite(projectedPoint.X) == false || float.IsFinite(projectedPoint.Y) == false)
            {
                throw new ArgumentOutOfRangeException(nameof(projectedPoint), projectedPoint, "投影坐标必须是有限值。");
            }

            if (Math.Abs((double)projectedPoint.Y) > 1.000001)
            {
                throw new ArgumentOutOfRangeException(nameof(projectedPoint), projectedPoint, "墨卡托归一化 y 坐标必须位于 [-1, 1] 附近。");
            }

            double clampedY = (double)projectedPoint.Y;
            if (clampedY > 1.0)
            {
                clampedY = 1.0;
            }

            if (clampedY < -1.0)
            {
                clampedY = -1.0;
            }

            double longitude = (double)projectedPoint.X * 180.0;
            double latitudeRadians = Math.Atan(Math.Sinh(clampedY * Math.PI));
            double latitude = latitudeRadians * 180.0 / Math.PI;
            return new GeoCoordinate(longitude, latitude);
        }
    }
}