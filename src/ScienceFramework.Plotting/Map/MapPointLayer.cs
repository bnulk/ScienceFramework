using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using ScienceFramework.Core;

namespace ScienceFramework.Plotting
{
    /// <summary>点图层：显示统一颜色和半径的点要素。</summary>
    public sealed class MapPointLayer : MapLayer
    {
        private readonly List<MapPointFeature> features;
        private readonly ReadOnlyCollection<MapPointFeature> featuresView;
        private readonly HashSet<string> featureIds;
        private Color color;
        private float radius;

        /// <summary>创建点图层。</summary>
        /// <param name="id">稳定图层 id。</param>
        public MapPointLayer(string id)
            : base(id)
        {
            this.features = new List<MapPointFeature>();
            this.featuresView = new ReadOnlyCollection<MapPointFeature>(this.features);
            this.featureIds = new HashSet<string>(StringComparer.Ordinal);
            this.color = Color.FromRgb(90, 170, 240);
            this.radius = 4.0f;
        }

        /// <summary>图层几何类型。</summary>
        public override MapLayerKind Kind
        {
            get
            {
                return MapLayerKind.Point;
            }
        }

        /// <summary>点要素数量。</summary>
        public override int FeatureCount
        {
            get
            {
                return this.features.Count;
            }
        }

        /// <summary>按插入顺序暴露的点要素。</summary>
        public IReadOnlyList<MapPointFeature> Features
        {
            get
            {
                return this.featuresView;
            }
        }

        /// <summary>点颜色。</summary>
        public Color Color
        {
            get
            {
                return this.color;
            }

            set
            {
                this.color = value;
            }
        }

        /// <summary>点半径（屏幕逻辑像素）。</summary>
        public float Radius
        {
            get
            {
                return this.radius;
            }

            set
            {
                if (float.IsFinite(value) == false || value <= 0.0f)
                {
                    throw new ArgumentOutOfRangeException(nameof(this.Radius), value, "点半径必须是正有限值。");
                }

                this.radius = value;
            }
        }

        /// <summary>添加点要素。</summary>
        /// <param name="feature">点要素。</param>
        /// <exception cref="ArgumentNullException"><paramref name="feature"/> 为 null 时抛出。</exception>
        /// <exception cref="InvalidOperationException">图层内 id 重复时抛出。</exception>
        public void AddPoint(MapPointFeature feature)
        {
            if (feature == null)
            {
                throw new ArgumentNullException(nameof(feature));
            }

            if (this.featureIds.Add(feature.Id) == false)
            {
                throw new InvalidOperationException("点图层内要素 id 已存在：" + feature.Id);
            }

            this.features.Add(feature);
        }
    }
}