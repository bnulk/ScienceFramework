using ScienceFramework.Core;

namespace ScienceFramework.Samples.UiGallery
{
    /// <summary>无窗口模式下供 UI 布局使用的占位纹理。</summary>
    internal sealed class GalleryFallbackTexture : ITexture
    {
        private readonly int pixelWidth;
        private readonly int pixelHeight;

        /// <summary>创建占位纹理。</summary>
        /// <param name="pixelWidth">像素宽度。</param>
        /// <param name="pixelHeight">像素高度。</param>
        public GalleryFallbackTexture(int pixelWidth, int pixelHeight)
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
