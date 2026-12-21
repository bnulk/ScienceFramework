using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using ScienceFramework.Core;

namespace ScienceFramework.Plotting
{
    /// <summary>多边形图层：显示统一填充色和边框的多边形要素。</summary>
    public sealed class MapPolygonLayer : MapLayer
    {
        private readonly List<MapPolygonFeature> features;
        private readonly ReadOnlyCollection<MapPolygonFeature> featuresView;
        private readonly HashSet<string> featureIds;
        private Color fillColor;
        private Color borderColor;
        private float borderThickness;

        /// <summary>创建多边形图层。</summary>
        /// <param name="id">稳定图层 id。</param>
        public MapPolygonLayer(string id)
            : base(id)
        {
            this.features = new List<MapPolygonFeature>();
            this.featuresView = new ReadOnlyCollection<MapPolygonFeature>(this.features);
            this.featureIds = new HashSet<string>(StringComparer.Ordinal);
            this.fillColor = new Color(70, 110, 150, 110);
            this.borderColor = Color.FromRgb(150, 190, 220);
            this.borderThickness = 1.0f;
        }

        /// <summary>图层几何类型。</summary>
        public override MapLayerKind Kind
        {
            get
            {
                return MapLayerKind.Polygon;
            }
        }

        /// <summary>多边形要素数量。</summary>
        public override int FeatureCount
        {
            get
            {
                return this.features.Count;
            }
        }

        /// <summary>按插入顺序暴露的多边形要素。</summary>
        public IReadOnlyList<MapPolygonFeature> Features
        {
            get
            {
                return this.featuresView;
            }
        }

        /// <summary>多边形填充颜色。</summary>
        public Color FillColor
        {
            get
            {
                return this.fillColor;
            }

            set
            {
                this.fillColor = value;
            }
        }

        /// <summary>多边形边框颜色。</summary>
        public Color BorderColor
        {
            get
            {
                return this.borderColor;
            }

            set
            {
                this.borderColor = value;
            }
        }

        /// <summary>多边形边框宽度（屏幕逻辑像素）。</summary>
        public float BorderThickness
        {
            get
            {
                return this.borderThickness;
            }

            set
            {
                if (float.IsFinite(value) == false || value < 0.0f)
                {
                    throw new ArgumentOutOfRangeException(nameof(this.BorderThickness), value, "边框宽度必须是非负有限值。");
                }

                this.borderThickness = value;
            }
        }

        /// <summary>添加多边形要素。</summary>
        /// <param name="feature">多边形要素。</param>
        /// <exception cref="ArgumentNullException"><paramref name="feature"/> 为 null 时抛出。</exception>
        /// <exception cref="InvalidOperationException">图层内 id 重复时抛出。</exception>
        public void AddPolygon(MapPolygonFeature feature)
        {
            if (feature == null)
            {
                throw new ArgumentNullException(nameof(feature));
            }

            if (this.featureIds.Add(feature.Id) == false)
            {
                throw new InvalidOperationException("多边形图层内要素 id 已存在：" + feature.Id);
            }

            this.features.Add(feature);
        }
    }
}