using System;
using ScienceFramework.Core;
using ScienceFramework.Graphics;
using ScienceFramework.Resource;

namespace ScienceFramework.Platform.SDL
{
    /// <summary>
    /// 把 <see cref="SdlTextureLoader"/> 接入 <see cref="ResourceManager"/> 的纹理加载器。
    /// </summary>
    public sealed class SdlTextureResourceLoader : IResourceLoader<ITexture>
    {
        private readonly IRenderer renderer;
        private readonly TexturePowerOfTwoMode powerOfTwoMode;

        /// <summary>
        /// 创建纹理资源加载器。
        /// </summary>
        /// <param name="renderer">目标渲染器。</param>
        /// <exception cref="ArgumentNullException"><paramref name="renderer"/> 为 null 时抛出。</exception>
        public SdlTextureResourceLoader(IRenderer renderer)
            : this(renderer, TexturePowerOfTwoMode.None)
        {
        }

        /// <summary>
        /// 创建带 POT 策略的纹理资源加载器。
        /// </summary>
        /// <param name="renderer">目标渲染器。</param>
        /// <param name="powerOfTwoMode">非 POT 图像处理方式。</param>
        /// <exception cref="ArgumentNullException"><paramref name="renderer"/> 为 null 时抛出。</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="powerOfTwoMode"/> 非法时抛出。</exception>
        public SdlTextureResourceLoader(IRenderer renderer, TexturePowerOfTwoMode powerOfTwoMode)
        {
            if (renderer == null)
            {
                throw new ArgumentNullException(nameof(renderer));
            }

            if (powerOfTwoMode != TexturePowerOfTwoMode.None && powerOfTwoMode != TexturePowerOfTwoMode.Scale)
            {
                throw new ArgumentOutOfRangeException(nameof(powerOfTwoMode), powerOfTwoMode, "未知的 POT 处理方式。");
            }

            this.renderer = renderer;
            this.powerOfTwoMode = powerOfTwoMode;
        }

        /// <summary>加载纹理文件。</summary>
        /// <param name="fullPath">绝对文件路径。</param>
        /// <returns>纹理。</returns>
        public ITexture Load(string fullPath)
        {
            return SdlTextureLoader.LoadTexture(this.renderer, fullPath, this.powerOfTwoMode);
        }
    }
}
