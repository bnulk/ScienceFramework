using System.Numerics;

namespace ScienceFramework.Plotting
{
    /// <summary>
    /// 地图投影接口。投影输出使用归一化平面坐标，x 和 y 的理论范围均为 [-1, 1]，
    /// y 轴向上（北为正）；屏幕坐标转换由 <see cref="MapViewport"/> 负责。
    /// </summary>
    public interface IMapProjection
    {
        /// <summary>投影名称，仅用于诊断和显示。</summary>
        string Name { get; }

        /// <summary>该投影允许的最大绝对纬度，单位为度。</summary>
        double MaximumLatitude { get; }

        /// <summary>
        /// 把地理坐标投影为归一化平面坐标。
        /// </summary>
        /// <param name="coordinate">地理坐标。</param>
        /// <returns>归一化平面坐标，y 轴向上。</returns>
        /// <exception cref="System.ArgumentOutOfRangeException">纬度超出该投影的定义域时抛出。</exception>
        Vector2 Project(GeoCoordinate coordinate);

        /// <summary>
        /// 把归一化平面坐标反投影为地理坐标。
        /// </summary>
        /// <param name="projectedPoint">归一化平面坐标。</param>
        /// <returns>地理坐标。</returns>
        /// <exception cref="System.ArgumentOutOfRangeException">坐标超出投影定义域时抛出。</exception>
        GeoCoordinate Unproject(Vector2 projectedPoint);
    }
}