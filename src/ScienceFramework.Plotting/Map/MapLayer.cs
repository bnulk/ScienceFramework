using System;

namespace ScienceFramework.Plotting
{
    /// <summary>
    /// 地图图层基类：稳定 id、几何类型和缩放可见范围。
    /// <para>
    /// 缩放可见范围是最基础的 LOD：应用可以把低细节和完整细节放入不同图层，
    /// 由 <see cref="Map2D"/> 根据当前视口缩放自动筛选。范围端点包含在内。
    /// </para>
    /// </summary>
    public abstract class MapLayer
    {
        private readonly string id;
        private double minimumZoom;
        private double maximumZoom;

        /// <summary>创建图层。</summary>
        /// <param name="id">稳定图层 id。</param>
        /// <exception cref="ArgumentException"><paramref name="id"/> 为空时抛出。</exception>
        protected MapLayer(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("地图图层 id 不能为空。", nameof(id));
            }

            this.id = id;
            this.minimumZoom = 0.0;
            this.maximumZoom = double.PositiveInfinity;
        }

        /// <summary>稳定图层 id。</summary>
        public string Id
        {
            get
            {
                return this.id;
            }
        }

        /// <summary>图层几何类型。</summary>
        public abstract MapLayerKind Kind { get; }

        /// <summary>图层中的要素数量。</summary>
        public abstract int FeatureCount { get; }

        /// <summary>图层开始可见的缩放级别（包含）。默认值为 0。</summary>
        public double MinimumZoom
        {
            get
            {
                return this.minimumZoom;
            }

            set
            {
                if (double.IsFinite(value) == false || value < 0.0)
                {
                    throw new ArgumentOutOfRangeException(nameof(this.MinimumZoom), value, "最小缩放必须是有限的非负值。");
                }

                if (value > this.maximumZoom)
                {
                    throw new ArgumentOutOfRangeException(nameof(this.MinimumZoom), value, "最小缩放不能大于最大缩放。");
                }

                this.minimumZoom = value;
            }
        }

        /// <summary>图层结束可见的缩放级别（包含）；正无穷表示没有上限。</summary>
        public double MaximumZoom
        {
            get
            {
                return this.maximumZoom;
            }

            set
            {
                if (double.IsNaN(value) || value < 0.0)
                {
                    throw new ArgumentOutOfRangeException(nameof(this.MaximumZoom), value, "最大缩放必须是大于等于 0 的值，不能是 NaN。");
                }

                if (value < this.minimumZoom)
                {
                    throw new ArgumentOutOfRangeException(nameof(this.MaximumZoom), value, "最大缩放不能小于最小缩放。");
                }

                this.maximumZoom = value;
            }
        }

        /// <summary>判断图层在指定缩放级别是否可见。</summary>
        /// <param name="zoom">当前视口缩放。</param>
        /// <returns>缩放位于闭区间 [MinimumZoom, MaximumZoom] 时返回 true。</returns>
        public bool IsVisibleAt(double zoom)
        {
            if (double.IsFinite(zoom) == false || zoom <= 0.0)
            {
                return false;
            }

            return zoom >= this.minimumZoom && zoom <= this.maximumZoom;
        }
    }
}