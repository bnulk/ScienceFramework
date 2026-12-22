using ScienceFramework.Core;

namespace ScienceFramework.Samples.ScienceAtlas
{
    /// <summary>无窗口模式下供 UI 布局使用的占位纹理。</summary>
    internal sealed class ScienceAtlasFallbackTexture : ITexture
    {
        private readonly int pixelWidth;
        private readonly int pixelHeight;

        /// <summary>创建占位纹理。</summary>
        internal ScienceAtlasFallbackTexture(int pixelWidth, int pixelHeight)
        {
            this.pixelWidth = pixelWidth;
            this.pixelHeight = pixelHeight;
        }

        /// <summary>像素宽度。</summary>
        public int PixelWidth
        {
            get
            {
                return this.pixelWidth;
            }
        }

        /// <summary>像素高度。</summary>
        public int PixelHeight
        {
            get
            {
                return this.pixelHeight;
            }
        }
    }
}
