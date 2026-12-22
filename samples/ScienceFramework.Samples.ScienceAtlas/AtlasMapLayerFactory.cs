using System;
using System.Collections.Generic;
using ScienceFramework.Core;
using ScienceFramework.Plotting;

namespace ScienceFramework.Samples.ScienceAtlas
{
    /// <summary>
    /// 构建地图底图与节点图层。
    /// <para>
    /// 当前仓库没有世界海岸线或行政边界数据。底图只绘制经纬网，并明确标注为演示底图，
    /// 避免用伪造轮廓冒充真实地理数据。
    /// </para>
    /// </summary>
    internal static class AtlasMapLayerFactory
    {
        /// <summary>构建经纬网和零度参考线。</summary>
        internal static List<MapLayer> CreateBaseLayers()
        {
            List<MapLayer> result = new List<MapLayer>(2);
            MapLineLayer grid = new MapLineLayer("atlas-graticule");
            grid.Color = new Color(72, 105, 132, 150);
            grid.Thickness = 1.0f;
            for (int longitude = -150; longitude <= 150; longitude = longitude + 30)
            {
                AddMeridian(grid, longitude);
            }

            for (int latitude = -60; latitude <= 60; latitude = latitude + 30)
            {
                AddParallel(grid, latitude);
            }

            MapLineLayer reference = new MapLineLayer("atlas-reference-lines");
            reference.Color = new Color(145, 190, 214, 190);
            reference.Thickness = 1.4f;
            AddMeridian(reference, 0);
            AddParallel(reference, 0);
            result.Add(grid);
            result.Add(reference);
            return result;
        }

        /// <summary>按可见节点集合构建点图层。</summary>
        internal static MapPointLayer CreateNodeLayer(
            IReadOnlyList<AtlasMapNode> nodes,
            HashSet<string> visibleNodeIds)
        {
            if (nodes == null)
            {
                throw new ArgumentNullException(nameof(nodes));
            }

            if (visibleNodeIds == null)
            {
                throw new ArgumentNullException(nameof(visibleNodeIds));
            }

            MapPointLayer layer = new MapPointLayer("atlas-participants");
            layer.Color = Color.FromRgb(237, 193, 91);
            layer.Radius = 5.5f;
            for (int index = 0; index < nodes.Count; index++)
            {
                AtlasMapNode node = nodes[index];
                if (visibleNodeIds.Contains(node.IdentityKey) == false)
                {
                    continue;
                }

                MapPointFeature feature = new MapPointFeature(
                    node.IdentityKey,
                    new GeoCoordinate(node.Longitude, node.Latitude));
                layer.AddPoint(feature);
            }

            return layer;
        }

        /// <summary>添加一条经线。</summary>
        private static void AddMeridian(MapLineLayer layer, int longitude)
        {
            List<GeoCoordinate> coordinates = new List<GeoCoordinate>(37);
            for (int latitude = -90; latitude <= 90; latitude = latitude + 5)
            {
                coordinates.Add(new GeoCoordinate(longitude, latitude));
            }

            string id = "meridian-" + longitude.ToString(System.Globalization.CultureInfo.InvariantCulture);
            layer.AddLine(new MapLineFeature(id, coordinates));
        }

        /// <summary>添加一条纬线。</summary>
        private static void AddParallel(MapLineLayer layer, int latitude)
        {
            List<GeoCoordinate> coordinates = new List<GeoCoordinate>(73);
            for (int longitude = -180; longitude <= 180; longitude = longitude + 5)
            {
                coordinates.Add(new GeoCoordinate(longitude, latitude));
            }

            string id = "parallel-" + latitude.ToString(System.Globalization.CultureInfo.InvariantCulture);
            layer.AddLine(new MapLineFeature(id, coordinates));
        }
    }
}
