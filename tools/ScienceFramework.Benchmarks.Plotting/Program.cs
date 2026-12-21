using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Numerics;
using ScienceFramework.Core;
using ScienceFramework.Graphics;
using ScienceFramework.Plotting;

namespace ScienceFramework.Benchmarks.Plotting
{
    /// <summary>M7 步骤 46 的地图大图 CPU 绘制基准。</summary>
    internal static class Program
    {
        /// <summary>默认多边形数量。</summary>
        private const int DefaultPolygonCount = 500000;

        /// <summary>绘制帧数。</summary>
        private const int DefaultFrameCount = 120;

        /// <summary>
        /// 应用程序入口。
        /// </summary>
        /// <param name="args">支持 --polygons N 与 --frames N。</param>
        /// <returns>正常完成返回 0。</returns>
        private static int Main(string[] args)
        {
            int polygonCount = DefaultPolygonCount;
            int frameCount = DefaultFrameCount;
            for (int index = 0; index < args.Length; index++)
            {
                if (string.Equals(args[index], "--polygons", StringComparison.Ordinal) && index + 1 < args.Length)
                {
                    polygonCount = int.Parse(args[index + 1], CultureInfo.InvariantCulture);
                    index = index + 1;
                }
                else if (string.Equals(args[index], "--frames", StringComparison.Ordinal) && index + 1 < args.Length)
                {
                    frameCount = int.Parse(args[index + 1], CultureInfo.InvariantCulture);
                    index = index + 1;
                }
            }

            if (polygonCount < 1 || frameCount < 1)
            {
                Console.Error.WriteLine("--polygons 和 --frames 必须大于 0。");
                return 2;
            }

            EquirectangularProjection projection = new EquirectangularProjection();
            RectF bounds = new RectF(0.0f, 0.0f, 1280.0f, 720.0f);
            MapPolygonLayer layer = CreateGridLayer(polygonCount);
            layer.BorderThickness = 0.0f;
            Stopwatch buildWatch = Stopwatch.StartNew();
            layer.BuildSpatialIndex(projection, 128);
            buildWatch.Stop();

            Map2DOptions options = new Map2DOptions();
            options.MaximumPolygonRenderingBudget = 6000;
            Canvas canvas = new Canvas(new NullRenderer());
            List<MapLayer> layers = new List<MapLayer>(1);
            layers.Add(layer);

            double totalMilliseconds = 0.0;
            double maximumMilliseconds = 0.0;
            int lastPolygonCount = 0;
            for (int frame = 0; frame < frameCount; frame++)
            {
                double phase = (double)frame / Math.Max(1, frameCount - 1);
                float centerX = (float)(-0.25 + 0.5 * phase);
                float centerY = (float)(0.1 * Math.Sin(phase * Math.PI * 2.0));
                float zoom = (float)(1.2 + 0.8 * Math.Sin(phase * Math.PI));
                MapViewport viewport = new MapViewport(
                    projection,
                    bounds,
                    new Vector2(centerX, centerY),
                    zoom);
                Stopwatch frameWatch = Stopwatch.StartNew();
                MapRenderResult result = Map2D.Draw(canvas, viewport, layers, options);
                frameWatch.Stop();
                totalMilliseconds = totalMilliseconds + frameWatch.Elapsed.TotalMilliseconds;
                if (frameWatch.Elapsed.TotalMilliseconds > maximumMilliseconds)
                {
                    maximumMilliseconds = frameWatch.Elapsed.TotalMilliseconds;
                }

                lastPolygonCount = result.Stats.PolygonsDrawn;
            }

            double averageMilliseconds = totalMilliseconds / frameCount;
            double averageFps = 1000.0 / averageMilliseconds;
            Console.WriteLine("=== ScienceFramework M7 Map acceptance benchmark ===");
            Console.WriteLine("Polygons: " + polygonCount.ToString(CultureInfo.InvariantCulture));
            Console.WriteLine("Spatial index build: " + buildWatch.Elapsed.TotalMilliseconds.ToString("F1", CultureInfo.InvariantCulture) + " ms");
            Console.WriteLine("Frames: " + frameCount.ToString(CultureInfo.InvariantCulture));
            Console.WriteLine("Average draw: " + averageMilliseconds.ToString("F3", CultureInfo.InvariantCulture) + " ms");
            Console.WriteLine("Max draw: " + maximumMilliseconds.ToString("F3", CultureInfo.InvariantCulture) + " ms");
            Console.WriteLine("Equivalent CPU FPS: " + averageFps.ToString("F1", CultureInfo.InvariantCulture));
            Console.WriteLine("Polygon budget per layer: " + options.MaximumPolygonRenderingBudget.ToString(CultureInfo.InvariantCulture));
            Console.WriteLine("Last visible polygons drawn: " + lastPolygonCount.ToString(CultureInfo.InvariantCulture));
            return 0;
        }

        /// <summary>生成均匀经纬网格多边形。</summary>
        private static MapPolygonLayer CreateGridLayer(int polygonCount)
        {
            int columns = (int)Math.Ceiling(Math.Sqrt(polygonCount));
            int rows = (int)Math.Ceiling((double)polygonCount / columns);
            MapPolygonLayer layer = new MapPolygonLayer("grid");
            layer.FillColor = new Color(65, 120, 160, 180);
            int created = 0;
            for (int row = 0; row < rows && created < polygonCount; row++)
            {
                double latitude0 = -90.0 + 180.0 * row / rows;
                double latitude1 = -90.0 + 180.0 * (row + 1) / rows;
                for (int column = 0; column < columns && created < polygonCount; column++)
                {
                    double longitude0 = -180.0 + 360.0 * column / columns;
                    double longitude1 = -180.0 + 360.0 * (column + 1) / columns;
                    List<GeoCoordinate> ring = new List<GeoCoordinate>(4);
                    ring.Add(new GeoCoordinate(longitude0, latitude0));
                    ring.Add(new GeoCoordinate(longitude1, latitude0));
                    ring.Add(new GeoCoordinate(longitude1, latitude1));
                    ring.Add(new GeoCoordinate(longitude0, latitude1));
                    string id = "cell-" + created.ToString(CultureInfo.InvariantCulture);
                    layer.AddPolygon(new MapPolygonFeature(id, ring));
                    created = created + 1;
                }
            }

            return layer;
        }
    }
}
