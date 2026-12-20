using System;
using ScienceFramework.Core;
using ScienceFramework.Resource;

namespace ScienceFramework.Platform.SDL
{
    /// <summary>
    /// 把 <see cref="SdlTextureLoader"/> 接入 <see cref="ResourceManager"/> 的纹理加载器。
    /// </summary>
    public sealed class SdlTextureResourceLoader : IResourceLoader<ITexture>
    {
        private readonly IRenderer renderer;

        /// <summary>
        /// 创建纹理资源加载器。
        /// </summary>
        /// <param name="renderer">目标渲染器。</param>
        /// <exception cref="ArgumentNullException"><paramref name="renderer"/> 为 null 时抛出。</exception>
        public SdlTextureResourceLoader(IRenderer renderer)
        {
            if (renderer == null)
            {
                throw new ArgumentNullException(nameof(renderer));
            }

            this.renderer = renderer;
        }

        /// <summary>加载纹理文件。</summary>
        /// <param name="fullPath">绝对文件路径。</param>
        /// <returns>纹理。</returns>
        public ITexture Load(string fullPath)
        {
            return SdlTextureLoader.LoadTexture(this.renderer, fullPath);
        }
    }
}
