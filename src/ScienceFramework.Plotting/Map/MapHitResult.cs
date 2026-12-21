using System.Numerics;

namespace ScienceFramework.Plotting
{
    /// <summary>地图命中结果，标识图层、要素和命中的屏幕位置。</summary>
    public sealed class MapHitResult
    {
        private readonly string layerId;
        private readonly string featureId;
        private readonly MapLayerKind kind;
        private readonly Vector2 screenPosition;

        /// <summary>创建命中结果。</summary>
        internal MapHitResult(string layerId, string featureId, MapLayerKind kind, Vector2 screenPosition)
        {
            this.layerId = layerId;
            this.featureId = featureId;
            this.kind = kind;
            this.screenPosition = screenPosition;
        }

        /// <summary>命中要素所属图层 id。</summary>
        public string LayerId
        {
            get
            {
                return this.layerId;
            }
        }

        /// <summary>命中要素 id。</summary>
        public string FeatureId
        {
            get
            {
                return this.featureId;
            }
        }

        /// <summary>命中要素的几何类型。</summary>
        public MapLayerKind Kind
        {
            get
            {
                return this.kind;
            }
        }

        /// <summary>命中的屏幕位置。</summary>
        public Vector2 ScreenPosition
        {
            get
            {
                return this.screenPosition;
            }
        }
    }
}