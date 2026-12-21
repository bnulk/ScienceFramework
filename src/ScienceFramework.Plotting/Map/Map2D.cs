using System;
using System.Collections.Generic;
using System.Numerics;
using ScienceFramework.Graphics;

namespace ScienceFramework.Plotting
{
    /// <summary>
    /// 基于 Canvas 的二维地图渲染器。
    /// <para>
    /// 绘制顺序固定为多边形、线、点，使点不会被同一区域的面遮住。图层自身的
    /// 缩放范围提供基础 LOD；所有几何在提交到 Canvas 前先做屏幕视口裁剪。
    /// 当前不处理跨越 ±180 度经线的自动拆分，调用方应在数据准备阶段拆分。
    /// </para>
    /// </summary>
    public static class Map2D
    {
        /// <summary>
        /// 绘制地图并返回实际绘制统计。
        /// </summary>
        /// <param name="canvas">画布。</param>
        /// <param name="viewport">地图视口。</param>
        /// <param name="layers">图层集合；同种图层的后项绘制在上层。</param>
        /// <param name="options">背景和裁剪选项。</param>
        /// <returns>绘制结果。</returns>
        /// <exception cref="ArgumentNullException">引用参数为 null 或图层元素为 null 时抛出。</exception>
        public static MapRenderResult Draw(
            Canvas canvas,
            MapViewport viewport,
            IReadOnlyList<MapLayer> layers,
            Map2DOptions options)
        {
            if (canvas == null)
            {
                throw new ArgumentNullException(nameof(canvas));
            }

            if (viewport == null)
            {
                throw new ArgumentNullException(nameof(viewport));
            }

            if (layers == null)
            {
                throw new ArgumentNullException(nameof(layers));
            }

            if (options == null)
            {
                throw new ArgumentNullException(nameof(options));
            }

            for (int index = 0; index < layers.Count; index++)
            {
                if (layers[index] == null)
                {
                    throw new ArgumentNullException(nameof(layers), "图层集合不能包含 null。");
                }
            }

            RenderCounters counters = new RenderCounters();
            List<MapPolygonFeature> polygonCandidates = new List<MapPolygonFeature>();
            canvas.FillRectangle(viewport.ScreenBounds, options.BackgroundColor);
            canvas.PushClip(viewport.ScreenBounds);
            try
            {
                DrawPolygonLayers(canvas, viewport, layers, options, polygonCandidates, counters);
                DrawLineLayers(canvas, viewport, layers, counters);
                DrawPointLayers(canvas, viewport, layers, options, counters);
            }
            finally
            {
                canvas.PopClip();
            }

            return new MapRenderResult(viewport, counters.ToStats());
        }

        /// <summary>
        /// 在屏幕坐标处做地图命中测试。优先级为点、线、多边形；同种几何中
        /// 后加入的图层和要素优先，和绘制层级一致。
        /// </summary>
        /// <param name="viewport">地图视口。</param>
        /// <param name="layers">图层集合。</param>
        /// <param name="screenPoint">屏幕坐标。</param>
        /// <param name="tolerancePixels">额外命中容差（屏幕逻辑像素）。</param>
        /// <returns>命中结果；没有命中时为 null。</returns>
        /// <exception cref="ArgumentNullException">引用参数为 null 或图层元素为 null 时抛出。</exception>
        /// <exception cref="ArgumentOutOfRangeException">坐标或容差非法时抛出。</exception>
        public static MapHitResult? HitTest(
            MapViewport viewport,
            IReadOnlyList<MapLayer> layers,
            Vector2 screenPoint,
            float tolerancePixels)
        {
            if (viewport == null)
            {
                throw new ArgumentNullException(nameof(viewport));
            }

            if (layers == null)
            {
                throw new ArgumentNullException(nameof(layers));
            }

            if (float.IsFinite(screenPoint.X) == false || float.IsFinite(screenPoint.Y) == false)
            {
                throw new ArgumentOutOfRangeException(nameof(screenPoint), screenPoint, "命中屏幕坐标必须是有限值。");
            }

            if (float.IsFinite(tolerancePixels) == false || tolerancePixels < 0.0f)
            {
                throw new ArgumentOutOfRangeException(nameof(tolerancePixels), tolerancePixels, "命中容差必须是非负有限值。");
            }

            for (int index = 0; index < layers.Count; index++)
            {
                if (layers[index] == null)
                {
                    throw new ArgumentNullException(nameof(layers), "图层集合不能包含 null。");
                }
            }

            if (MapGeometry.ContainsInclusive(screenPoint, viewport.ScreenBounds) == false)
            {
                return null;
            }

            MapHitResult? pointResult = HitTestPointLayers(viewport, layers, screenPoint, tolerancePixels);
            if (pointResult != null)
            {
                return pointResult;
            }

            MapHitResult? lineResult = HitTestLineLayers(viewport, layers, screenPoint, tolerancePixels);
            if (lineResult != null)
            {
                return lineResult;
            }

            return HitTestPolygonLayers(viewport, layers, screenPoint, tolerancePixels);
        }

        /// <summary>绘制所有可见多边形图层。</summary>
        private static void DrawPolygonLayers(
            Canvas canvas,
            MapViewport viewport,
            IReadOnlyList<MapLayer> layers,
            Map2DOptions options,
            List<MapPolygonFeature> candidates,
            RenderCounters counters)
        {
            for (int layerIndex = 0; layerIndex < layers.Count; layerIndex++)
            {
                MapLayer layer = layers[layerIndex];
                if (layer.Kind != MapLayerKind.Polygon)
                {
                    continue;
                }

                if (layer.IsVisibleAt(viewport.Zoom) == false)
                {
                    counters.LayersSkippedByLod = counters.LayersSkippedByLod + 1;
                    counters.FeaturesSkippedByLod = counters.FeaturesSkippedByLod + layer.FeatureCount;
                    continue;
                }

                counters.LayersDrawn = counters.LayersDrawn + 1;
                MapPolygonLayer polygonLayer = (MapPolygonLayer)layer;
                bool useSpatialIndex = polygonLayer.HasSpatialIndexFor(viewport.Projection);
                if (useSpatialIndex)
                {
                    polygonLayer.QueryVisibleFeatures(viewport, candidates);
                }
                else
                {
                    candidates.Clear();
                    for (int index = 0; index < polygonLayer.Features.Count; index++)
                    {
                        candidates.Add(polygonLayer.Features[index]);
                    }
                }

                int candidateCount = candidates.Count;
                int stride = 1;
                if (candidateCount > options.MaximumPolygonRenderingBudget)
                {
                    stride = (int)Math.Ceiling((double)candidateCount / options.MaximumPolygonRenderingBudget);
                    counters.FeaturesSkippedByBudget = counters.FeaturesSkippedByBudget + (candidateCount - (int)Math.Ceiling((double)candidateCount / stride));
                }

                for (int candidateIndex = 0; candidateIndex < candidateCount; candidateIndex += stride)
                {
                    if (DrawPolygonFeature(canvas, viewport, polygonLayer, options, candidates[candidateIndex]))
                    {
                        counters.PolygonsDrawn = counters.PolygonsDrawn + 1;
                    }
                    else
                    {
                        counters.FeaturesCulled = counters.FeaturesCulled + 1;
                    }
                }
            }
        }
        /// <summary>绘制所有可见线图层。</summary>
        private static void DrawLineLayers(
            Canvas canvas,
            MapViewport viewport,
            IReadOnlyList<MapLayer> layers,
            RenderCounters counters)
        {
            for (int layerIndex = 0; layerIndex < layers.Count; layerIndex++)
            {
                MapLayer layer = layers[layerIndex];
                if (layer.Kind != MapLayerKind.Line)
                {
                    continue;
                }

                if (layer.IsVisibleAt(viewport.Zoom) == false)
                {
                    counters.LayersSkippedByLod = counters.LayersSkippedByLod + 1;
                    counters.FeaturesSkippedByLod = counters.FeaturesSkippedByLod + layer.FeatureCount;
                    continue;
                }

                counters.LayersDrawn = counters.LayersDrawn + 1;
                MapLineLayer lineLayer = (MapLineLayer)layer;
                for (int featureIndex = 0; featureIndex < lineLayer.Features.Count; featureIndex++)
                {
                    int drawnSegments = DrawLineFeature(canvas, viewport, lineLayer, lineLayer.Features[featureIndex]);
                    if (drawnSegments > 0)
                    {
                        counters.LinesDrawn = counters.LinesDrawn + 1;
                        counters.LineSegmentsDrawn = counters.LineSegmentsDrawn + drawnSegments;
                    }
                    else
                    {
                        counters.FeaturesCulled = counters.FeaturesCulled + 1;
                    }
                }
            }
        }

        /// <summary>绘制所有可见点图层。</summary>
        private static void DrawPointLayers(
            Canvas canvas,
            MapViewport viewport,
            IReadOnlyList<MapLayer> layers,
            Map2DOptions options,
            RenderCounters counters)
        {
            for (int layerIndex = 0; layerIndex < layers.Count; layerIndex++)
            {
                MapLayer layer = layers[layerIndex];
                if (layer.Kind != MapLayerKind.Point)
                {
                    continue;
                }

                if (layer.IsVisibleAt(viewport.Zoom) == false)
                {
                    counters.LayersSkippedByLod = counters.LayersSkippedByLod + 1;
                    counters.FeaturesSkippedByLod = counters.FeaturesSkippedByLod + layer.FeatureCount;
                    continue;
                }

                counters.LayersDrawn = counters.LayersDrawn + 1;
                MapPointLayer pointLayer = (MapPointLayer)layer;
                for (int featureIndex = 0; featureIndex < pointLayer.Features.Count; featureIndex++)
                {
                    MapPointFeature feature = pointLayer.Features[featureIndex];
                    Vector2 screenPoint = viewport.GeoToScreen(feature.Coordinate);
                    float margin = pointLayer.Radius + options.ClipPaddingPixels;
                    if (MapGeometry.ContainsWithMargin(screenPoint, viewport.ScreenBounds, margin) == false)
                    {
                        counters.FeaturesCulled = counters.FeaturesCulled + 1;
                        continue;
                    }

                    canvas.FillCircle(screenPoint, pointLayer.Radius, pointLayer.Color);
                    counters.PointsDrawn = counters.PointsDrawn + 1;
                }
            }
        }

        /// <summary>绘制一个多边形要素。</summary>
        private static bool DrawPolygonFeature(
            Canvas canvas,
            MapViewport viewport,
            MapPolygonLayer layer,
            Map2DOptions options,
            MapPolygonFeature feature)
        {
            if (layer.FillColor.A == 0 && layer.BorderThickness <= 0.0f)
            {
                return false;
            }

            List<Vector2> projected = ProjectCoordinates(feature.Ring, viewport);
            if (MapGeometry.Intersects(projected, viewport.ScreenBounds) == false)
            {
                return false;
            }

            List<Vector2> clipped = MapGeometry.ClipPolygonToRectangle(projected, viewport.ScreenBounds);
            if (clipped.Count < 3)
            {
                return false;
            }

            if (MapGeometry.PolygonArea(clipped) < options.MinimumPolygonScreenArea)
            {
                return false;
            }

            Vector2[] clippedArray = clipped.ToArray();
            if (layer.FillColor.A > 0)
            {
                canvas.FillPolygon(clippedArray, layer.FillColor);
            }

            if (layer.BorderThickness > 0.0f)
            {
                canvas.DrawPolyline(clippedArray, layer.BorderThickness, layer.BorderColor, true);
            }

            return true;
        }

        /// <summary>绘制一条折线，返回实际提交的可见线段数。</summary>
        private static int DrawLineFeature(
            Canvas canvas,
            MapViewport viewport,
            MapLineLayer layer,
            MapLineFeature feature)
        {
            List<Vector2> projected = ProjectCoordinates(feature.Coordinates, viewport);
            if (MapGeometry.Intersects(projected, viewport.ScreenBounds) == false)
            {
                return 0;
            }

            int drawnSegments = 0;
            for (int index = 0; index < projected.Count - 1; index++)
            {
                Vector2 clippedStart;
                Vector2 clippedEnd;
                if (MapGeometry.ClipLineToRectangle(
                    projected[index],
                    projected[index + 1],
                    viewport.ScreenBounds,
                    out clippedStart,
                    out clippedEnd))
                {
                    canvas.DrawLine(clippedStart, clippedEnd, layer.Thickness, layer.Color);
                    drawnSegments = drawnSegments + 1;
                }
            }

            return drawnSegments;
        }

        /// <summary>命中测试点图层。</summary>
        private static MapHitResult? HitTestPointLayers(
            MapViewport viewport,
            IReadOnlyList<MapLayer> layers,
            Vector2 screenPoint,
            float tolerancePixels)
        {
            for (int layerIndex = layers.Count - 1; layerIndex >= 0; layerIndex--)
            {
                MapLayer layer = layers[layerIndex];
                if (layer.Kind != MapLayerKind.Point || layer.IsVisibleAt(viewport.Zoom) == false)
                {
                    continue;
                }

                MapPointLayer pointLayer = (MapPointLayer)layer;
                float radius = pointLayer.Radius + tolerancePixels;
                float radiusSquared = radius * radius;
                for (int featureIndex = pointLayer.Features.Count - 1; featureIndex >= 0; featureIndex--)
                {
                    MapPointFeature feature = pointLayer.Features[featureIndex];
                    Vector2 featureScreen = viewport.GeoToScreen(feature.Coordinate);
                    float deltaX = screenPoint.X - featureScreen.X;
                    float deltaY = screenPoint.Y - featureScreen.Y;
                    if (deltaX * deltaX + deltaY * deltaY <= radiusSquared)
                    {
                        return new MapHitResult(pointLayer.Id, feature.Id, MapLayerKind.Point, screenPoint);
                    }
                }
            }

            return null;
        }

        /// <summary>命中测试线图层。</summary>
        private static MapHitResult? HitTestLineLayers(
            MapViewport viewport,
            IReadOnlyList<MapLayer> layers,
            Vector2 screenPoint,
            float tolerancePixels)
        {
            for (int layerIndex = layers.Count - 1; layerIndex >= 0; layerIndex--)
            {
                MapLayer layer = layers[layerIndex];
                if (layer.Kind != MapLayerKind.Line || layer.IsVisibleAt(viewport.Zoom) == false)
                {
                    continue;
                }

                MapLineLayer lineLayer = (MapLineLayer)layer;
                float radius = lineLayer.Thickness * 0.5f + tolerancePixels;
                float radiusSquared = radius * radius;
                for (int featureIndex = lineLayer.Features.Count - 1; featureIndex >= 0; featureIndex--)
                {
                    MapLineFeature feature = lineLayer.Features[featureIndex];
                    List<Vector2> projected = ProjectCoordinates(feature.Coordinates, viewport);
                    for (int pointIndex = 0; pointIndex < projected.Count - 1; pointIndex++)
                    {
                        float distanceSquared = MapGeometry.DistanceSquaredToSegment(
                            screenPoint,
                            projected[pointIndex],
                            projected[pointIndex + 1]);
                        if (distanceSquared <= radiusSquared)
                        {
                            return new MapHitResult(lineLayer.Id, feature.Id, MapLayerKind.Line, screenPoint);
                        }
                    }
                }
            }

            return null;
        }

        /// <summary>命中测试多边形图层。</summary>
        private static MapHitResult? HitTestPolygonLayers(
            MapViewport viewport,
            IReadOnlyList<MapLayer> layers,
            Vector2 screenPoint,
            float tolerancePixels)
        {
            for (int layerIndex = layers.Count - 1; layerIndex >= 0; layerIndex--)
            {
                MapLayer layer = layers[layerIndex];
                if (layer.Kind != MapLayerKind.Polygon || layer.IsVisibleAt(viewport.Zoom) == false)
                {
                    continue;
                }

                MapPolygonLayer polygonLayer = (MapPolygonLayer)layer;
                float radius = polygonLayer.BorderThickness * 0.5f + tolerancePixels;
                float radiusSquared = radius * radius;
                for (int featureIndex = polygonLayer.Features.Count - 1; featureIndex >= 0; featureIndex--)
                {
                    MapPolygonFeature feature = polygonLayer.Features[featureIndex];
                    List<Vector2> projected = ProjectCoordinates(feature.Ring, viewport);
                    bool inside = polygonLayer.FillColor.A > 0 && MapGeometry.PointInPolygon(screenPoint, projected);
                    bool nearBorder = false;
                    if (nearBorder == false)
                    {
                        for (int pointIndex = 0; pointIndex < projected.Count; pointIndex++)
                        {
                            int nextIndex = (pointIndex + 1) % projected.Count;
                            float distanceSquared = MapGeometry.DistanceSquaredToSegment(
                                screenPoint,
                                projected[pointIndex],
                                projected[nextIndex]);
                            if (distanceSquared <= radiusSquared)
                            {
                                nearBorder = true;
                                break;
                            }
                        }
                    }

                    if (inside || nearBorder)
                    {
                        return new MapHitResult(polygonLayer.Id, feature.Id, MapLayerKind.Polygon, screenPoint);
                    }
                }
            }

            return null;
        }

        /// <summary>把一组地理坐标转换为屏幕坐标。</summary>
        private static List<Vector2> ProjectCoordinates(
            IReadOnlyList<GeoCoordinate> coordinates,
            MapViewport viewport)
        {
            List<Vector2> projected = new List<Vector2>(coordinates.Count);
            for (int index = 0; index < coordinates.Count; index++)
            {
                projected.Add(viewport.GeoToScreen(coordinates[index]));
            }

            return projected;
        }

        /// <summary>统计绘制过程中的计数。</summary>
        private sealed class RenderCounters
        {
            /// <summary>实际绘制的图层数。</summary>
            public int LayersDrawn;

            /// <summary>因缩放不可见而跳过的图层数。</summary>
            public int LayersSkippedByLod;

            /// <summary>因缩放不可见而跳过的要素数。</summary>
            public int FeaturesSkippedByLod;

            /// <summary>因视口裁剪而未绘制的要素数。</summary>
            public int FeaturesCulled;

            /// <summary>因多边形预算被抽样的候选要素数。</summary>
            public int FeaturesSkippedByBudget;

            /// <summary>实际绘制的点数。</summary>
            public int PointsDrawn;

            /// <summary>实际绘制的线数。</summary>
            public int LinesDrawn;

            /// <summary>实际绘制的多边形数。</summary>
            public int PolygonsDrawn;

            /// <summary>实际绘制的可见线段数。</summary>
            public int LineSegmentsDrawn;

            /// <summary>生成不可变统计快照。</summary>
            public MapRenderStats ToStats()
            {
                return new MapRenderStats(
                    this.LayersDrawn,
                    this.LayersSkippedByLod,
                    this.FeaturesSkippedByLod,
                    this.FeaturesCulled,
                    this.FeaturesSkippedByBudget,
                    this.PointsDrawn,
                    this.LinesDrawn,
                    this.PolygonsDrawn,
                    this.LineSegmentsDrawn);
            }
        }
    }
}
