using System;
using System.Numerics;
using ScienceFramework.Core;

namespace ScienceFramework.Plotting
{
    /// <summary>
    /// 地图视口：把归一化投影坐标映射到屏幕，并保存中心、缩放和屏幕边界。
    /// <para>
    /// 归一化投影世界同时使用 x、y 范围 [-1, 1]，y 轴向上。屏幕坐标原点在
    /// 左上角、y 轴向下，因此这里统一完成一次 y 翻转。Zoom 为 1 时，
    /// 完整世界在屏幕较短边上刚好放下。
    /// </para>
    /// </summary>
    public sealed class MapViewport
    {
        /// <summary>允许的最小缩放。</summary>
        public const double MinimumZoom = 0.01;

        /// <summary>允许的最大缩放。</summary>
        public const double MaximumZoom = 1000000.0;

        private readonly IMapProjection projection;
        private readonly RectF screenBounds;
        private readonly Vector2 center;
        private readonly double zoom;

        /// <summary>创建地图视口。</summary>
        /// <param name="projection">地图投影。</param>
        /// <param name="screenBounds">屏幕矩形，宽高必须为正有限值。</param>
        /// <param name="centerProjected">视口中心，使用归一化投影坐标。</param>
        /// <param name="zoom">缩放，范围 [0.01, 1000000]。</param>
        /// <exception cref="ArgumentNullException"><paramref name="projection"/> 为 null 时抛出。</exception>
        /// <exception cref="ArgumentOutOfRangeException">屏幕矩形、中心或缩放非法时抛出。</exception>
        public MapViewport(
            IMapProjection projection,
            RectF screenBounds,
            Vector2 centerProjected,
            double zoom)
        {
            if (projection == null)
            {
                throw new ArgumentNullException(nameof(projection));
            }

            if (float.IsFinite(screenBounds.X) == false
                || float.IsFinite(screenBounds.Y) == false
                || float.IsFinite(screenBounds.Width) == false
                || float.IsFinite(screenBounds.Height) == false
                || screenBounds.Width <= 0.0f
                || screenBounds.Height <= 0.0f)
            {
                throw new ArgumentOutOfRangeException(nameof(screenBounds), screenBounds, "地图屏幕矩形必须是正有限尺寸。");
            }

            if (float.IsFinite(centerProjected.X) == false || float.IsFinite(centerProjected.Y) == false)
            {
                throw new ArgumentOutOfRangeException(nameof(centerProjected), centerProjected, "视口中心必须是有限值。");
            }

            if (double.IsFinite(zoom) == false || zoom < MinimumZoom || zoom > MaximumZoom)
            {
                throw new ArgumentOutOfRangeException(nameof(zoom), zoom, "地图缩放必须位于 [0.01, 1000000] 之间。");
            }

            this.projection = projection;
            this.screenBounds = screenBounds;
            this.center = centerProjected;
            this.zoom = zoom;
        }

        /// <summary>地图投影。</summary>
        public IMapProjection Projection
        {
            get
            {
                return this.projection;
            }
        }

        /// <summary>屏幕矩形。</summary>
        public RectF ScreenBounds
        {
            get
            {
                return this.screenBounds;
            }
        }

        /// <summary>视口中心的归一化投影坐标。</summary>
        public Vector2 CenterProjected
        {
            get
            {
                return this.center;
            }
        }

        /// <summary>视口中心对应的地理坐标。</summary>
        public GeoCoordinate CenterCoordinate
        {
            get
            {
                return this.projection.Unproject(this.center);
            }
        }

        /// <summary>当前缩放。</summary>
        public double Zoom
        {
            get
            {
                return this.zoom;
            }
        }

        /// <summary>每个归一化投影单位对应的屏幕像素数。</summary>
        public double PixelsPerProjectedUnit
        {
            get
            {
                return GetPixelsPerProjectedUnit(this.screenBounds, this.zoom);
            }
        }

        /// <summary>
        /// 把归一化投影坐标转换为屏幕逻辑像素。
        /// </summary>
        /// <param name="projectedPoint">归一化投影坐标，y 轴向上。</param>
        /// <returns>屏幕坐标，y 轴向下。</returns>
        public Vector2 ProjectedToScreen(Vector2 projectedPoint)
        {
            if (float.IsFinite(projectedPoint.X) == false || float.IsFinite(projectedPoint.Y) == false)
            {
                throw new ArgumentOutOfRangeException(nameof(projectedPoint), projectedPoint, "投影坐标必须是有限值。");
            }

            double scale = this.PixelsPerProjectedUnit;
            double screenCenterX = (double)this.screenBounds.X + (double)this.screenBounds.Width * 0.5;
            double screenCenterY = (double)this.screenBounds.Y + (double)this.screenBounds.Height * 0.5;
            double screenX = screenCenterX + ((double)projectedPoint.X - (double)this.center.X) * scale;
            double screenY = screenCenterY - ((double)projectedPoint.Y - (double)this.center.Y) * scale;
            return new Vector2((float)screenX, (float)screenY);
        }

        /// <summary>
        /// 把屏幕逻辑像素转换为归一化投影坐标。
        /// </summary>
        /// <param name="screenPoint">屏幕坐标，y 轴向下。</param>
        /// <returns>归一化投影坐标，y 轴向上。</returns>
        public Vector2 ScreenToProjected(Vector2 screenPoint)
        {
            if (float.IsFinite(screenPoint.X) == false || float.IsFinite(screenPoint.Y) == false)
            {
                throw new ArgumentOutOfRangeException(nameof(screenPoint), screenPoint, "屏幕坐标必须是有限值。");
            }

            double scale = this.PixelsPerProjectedUnit;
            double screenCenterX = (double)this.screenBounds.X + (double)this.screenBounds.Width * 0.5;
            double screenCenterY = (double)this.screenBounds.Y + (double)this.screenBounds.Height * 0.5;
            double projectedX = (double)this.center.X + ((double)screenPoint.X - screenCenterX) / scale;
            double projectedY = (double)this.center.Y - ((double)screenPoint.Y - screenCenterY) / scale;
            return new Vector2((float)projectedX, (float)projectedY);
        }

        /// <summary>
        /// 把地理坐标投影并转换为屏幕坐标。
        /// </summary>
        /// <param name="coordinate">地理坐标。</param>
        /// <returns>屏幕坐标。</returns>
        public Vector2 GeoToScreen(GeoCoordinate coordinate)
        {
            Vector2 projected = this.projection.Project(coordinate);
            return this.ProjectedToScreen(projected);
        }

        /// <summary>
        /// 把屏幕坐标反投影为地理坐标。
        /// </summary>
        /// <param name="screenPoint">屏幕坐标。</param>
        /// <returns>地理坐标。</returns>
        /// <exception cref="ArgumentOutOfRangeException">屏幕位置落在投影定义域外时抛出。</exception>
        public GeoCoordinate ScreenToGeo(Vector2 screenPoint)
        {
            Vector2 projected = this.ScreenToProjected(screenPoint);
            return this.projection.Unproject(projected);
        }

        /// <summary>
        /// 按屏幕像素平移视口，返回新的不可变视口。
        /// </summary>
        /// <param name="pixelDelta">内容拖动量；x 向右为正，y 向下为正。</param>
        /// <returns>平移后的视口。</returns>
        public MapViewport PanByPixels(Vector2 pixelDelta)
        {
            if (float.IsFinite(pixelDelta.X) == false || float.IsFinite(pixelDelta.Y) == false)
            {
                throw new ArgumentOutOfRangeException(nameof(pixelDelta), pixelDelta, "平移量必须是有限值。");
            }

            double scale = this.PixelsPerProjectedUnit;
            float centerX = this.center.X - (float)((double)pixelDelta.X / scale);
            float centerY = this.center.Y + (float)((double)pixelDelta.Y / scale);
            return new MapViewport(this.projection, this.screenBounds, new Vector2(centerX, centerY), this.zoom);
        }

        /// <summary>
        /// 以指定屏幕位置为锚点缩放，返回新的不可变视口。
        /// </summary>
        /// <param name="screenAnchor">缩放锚点，屏幕坐标。</param>
        /// <param name="newZoom">新的缩放值。</param>
        /// <returns>缩放后的视口。</returns>
        public MapViewport ZoomAt(Vector2 screenAnchor, double newZoom)
        {
            if (double.IsFinite(newZoom) == false || newZoom < MinimumZoom || newZoom > MaximumZoom)
            {
                throw new ArgumentOutOfRangeException(nameof(newZoom), newZoom, "地图缩放必须位于 [0.01, 1000000] 之间。");
            }

            Vector2 anchorProjected = this.ScreenToProjected(screenAnchor);
            double newScale = GetPixelsPerProjectedUnit(this.screenBounds, newZoom);
            double screenCenterX = (double)this.screenBounds.X + (double)this.screenBounds.Width * 0.5;
            double screenCenterY = (double)this.screenBounds.Y + (double)this.screenBounds.Height * 0.5;
            double centerX = (double)anchorProjected.X - ((double)screenAnchor.X - screenCenterX) / newScale;
            double centerY = (double)anchorProjected.Y + ((double)screenAnchor.Y - screenCenterY) / newScale;
            return new MapViewport(
                this.projection,
                this.screenBounds,
                new Vector2((float)centerX, (float)centerY),
                newZoom);
        }

        /// <summary>
        /// 创建让完整归一化世界适配屏幕的初始视口。
        /// </summary>
        /// <param name="projection">地图投影。</param>
        /// <param name="screenBounds">屏幕矩形。</param>
        /// <param name="padding">四周内边距（屏幕逻辑像素）。</param>
        /// <returns>中心在 (0, 0)、世界完整可见的视口。</returns>
        public static MapViewport Fit(IMapProjection projection, RectF screenBounds, float padding)
        {
            if (projection == null)
            {
                throw new ArgumentNullException(nameof(projection));
            }

            if (float.IsFinite(padding) == false || padding < 0.0f)
            {
                throw new ArgumentOutOfRangeException(nameof(padding), padding, "内边距必须是非负有限值。");
            }

            if (float.IsFinite(screenBounds.Width) == false
                || float.IsFinite(screenBounds.Height) == false
                || screenBounds.Width <= 0.0f
                || screenBounds.Height <= 0.0f)
            {
                throw new ArgumentOutOfRangeException(nameof(screenBounds), screenBounds, "地图屏幕矩形必须是正有限尺寸。");
            }

            float minimumDimension = MathF.Min(screenBounds.Width, screenBounds.Height);
            float effectivePadding = MathF.Min(padding, minimumDimension * 0.45f);
            float visibleMinimum = MathF.Max(1.0f, minimumDimension - effectivePadding * 2.0f);
            double zoom = (double)visibleMinimum / (double)minimumDimension;
            if (zoom < MinimumZoom)
            {
                zoom = MinimumZoom;
            }

            if (zoom > MaximumZoom)
            {
                zoom = MaximumZoom;
            }

            return new MapViewport(projection, screenBounds, Vector2.Zero, zoom);
        }

        /// <summary>计算指定屏幕矩形和缩放下的像素比例。</summary>
        private static double GetPixelsPerProjectedUnit(RectF bounds, double zoom)
        {
            double minimumDimension = Math.Min((double)bounds.Width, (double)bounds.Height);
            return minimumDimension * 0.5 * zoom;
        }
    }
}