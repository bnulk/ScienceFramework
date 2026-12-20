using System;
using ScienceFramework.Core;
using ScienceFramework.Resource;

namespace ScienceFramework.Platform.SDL
{

    /// <summary>
    /// 把 <see cref="SdlFont"/> 接入 <see cref="ResourceManager"/> 的字体加载器。
    /// </summary>
    public sealed class SdlFontResourceLoader : IResourceLoader<IFont>
    {
        private readonly IRenderer renderer;
        private readonly float logicalSize;
        private readonly float pixelScale;

        /// <summary>
        /// 创建字体资源加载器。
        /// </summary>
        /// <param name="renderer">目标渲染器。</param>
        /// <param name="logicalSize">逻辑字号，必须大于 0。</param>
        /// <param name="pixelScale">DPI 像素缩放，必须大于 0。</param>
        /// <exception cref="ArgumentNullException"><paramref name="renderer"/> 为 null 时抛出。</exception>
        /// <exception cref="ArgumentOutOfRangeException">字号或缩放小于等于 0 时抛出。</exception>
        public SdlFontResourceLoader(IRenderer renderer, float logicalSize, float pixelScale)
        {
            if (renderer == null)
            {
                throw new ArgumentNullException(nameof(renderer));
            }

            if (logicalSize <= 0.0f)
            {
                throw new ArgumentOutOfRangeException(nameof(logicalSize), logicalSize, "字号必须大于 0。");
            }

            if (pixelScale <= 0.0f)
            {
                throw new ArgumentOutOfRangeException(nameof(pixelScale), pixelScale, "像素缩放必须大于 0。");
            }

            this.renderer = renderer;
            this.logicalSize = logicalSize;
            this.pixelScale = pixelScale;
        }

        /// <summary>加载字体文件。</summary>
        /// <param name="fullPath">绝对文件路径。</param>
        /// <returns>字体。</returns>
        public IFont Load(string fullPath)
        {
            return new SdlFont(this.renderer, fullPath, this.logicalSize, this.pixelScale);
        }
    }
}
