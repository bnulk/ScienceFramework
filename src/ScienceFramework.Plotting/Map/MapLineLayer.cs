using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using ScienceFramework.Core;

namespace ScienceFramework.Plotting
{
    /// <summary>线图层：显示统一颜色和线宽的折线要素。</summary>
    public sealed class MapLineLayer : MapLayer
    {
        private readonly List<MapLineFeature> features;
        private readonly ReadOnlyCollection<MapLineFeature> featuresView;
        private readonly HashSet<string> featureIds;
        private Color color;
        private float thickness;

        /// <summary>创建线图层。</summary>
        /// <param name="id">稳定图层 id。</param>
        public MapLineLayer(string id)
            : base(id)
        {
            this.features = new List<MapLineFeature>();
            this.featuresView = new ReadOnlyCollection<MapLineFeature>(this.features);
            this.featureIds = new HashSet<string>(StringComparer.Ordinal);
            this.color = Color.FromRgb(220, 150, 70);
            this.thickness = 1.5f;
        }

        /// <summary>图层几何类型。</summary>
        public override MapLayerKind Kind
        {
            get
            {
                return MapLayerKind.Line;
            }
        }

        /// <summary>线要素数量。</summary>
        public override int FeatureCount
        {
            get
            {
                return this.features.Count;
            }
        }

        /// <summary>按插入顺序暴露的线要素。</summary>
        public IReadOnlyList<MapLineFeature> Features
        {
            get
            {
                return this.featuresView;
            }
        }

        /// <summary>线颜色。</summary>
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

        /// <summary>线宽（屏幕逻辑像素）。</summary>
        public float Thickness
        {
            get
            {
                return this.thickness;
            }

            set
            {
                if (float.IsFinite(value) == false || value <= 0.0f)
                {
                    throw new ArgumentOutOfRangeException(nameof(this.Thickness), value, "线宽必须是正有限值。");
                }

                this.thickness = value;
            }
        }

        /// <summary>添加线要素。</summary>
        /// <param name="feature">线要素。</param>
        /// <exception cref="ArgumentNullException"><paramref name="feature"/> 为 null 时抛出。</exception>
        /// <exception cref="InvalidOperationException">图层内 id 重复时抛出。</exception>
        public void AddLine(MapLineFeature feature)
        {
            if (feature == null)
            {
                throw new ArgumentNullException(nameof(feature));
            }

            if (this.featureIds.Add(feature.Id) == false)
            {
                throw new InvalidOperationException("线图层内要素 id 已存在：" + feature.Id);
            }

            this.features.Add(feature);
        }
    }
}