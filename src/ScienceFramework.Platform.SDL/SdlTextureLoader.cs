using System;
using SDL;
using ScienceFramework.Core;

namespace ScienceFramework.Platform.SDL
{
    /// <summary>
    /// 图片加载：用 SDL_image 解码文件并转换为纹理。
    /// <para>
    /// 支持 PNG、JPG 等 SDL_image 支持的格式。纹理创建时自动开启 alpha 混合，
    /// 因此带透明通道的图片可以直接叠加。
    /// </para>
    /// </summary>
    public static unsafe class SdlTextureLoader
    {
        /// <summary>
        /// 从文件加载图片纹理。调用方负责释放返回的纹理。
        /// </summary>
        /// <param name="renderer">SDL 渲染器。</param>
        /// <param name="path">图片文件路径。</param>
        /// <returns>纹理句柄。</returns>
        /// <exception cref="ArgumentNullException"><paramref name="renderer"/> 为 null 时抛出。</exception>
        /// <exception cref="ArgumentException"><paramref name="path"/> 为空，或渲染器不是 SDL 实现时抛出。</exception>
        /// <exception cref="InvalidOperationException">解码或创建纹理失败时抛出。</exception>
        public static ITexture LoadTexture(IRenderer renderer, string path)
        {
            if (renderer == null)
            {
                throw new ArgumentNullException(nameof(renderer));
            }

            SdlRenderer? sdlRenderer = renderer as SdlRenderer;
            if (sdlRenderer == null)
            {
                throw new ArgumentException("图片加载需要 SDL 渲染器。", nameof(renderer));
            }

            if (string.IsNullOrWhiteSpace(path))
            {
                throw new ArgumentException("图片路径不能为空。", nameof(path));
            }

            SDL_Surface* surface = SDL3_image.IMG_Load(path);
            if (surface == null)
            {
                throw new InvalidOperationException("加载图片失败：" + SDL3.SDL_GetError() + "，路径：" + path);
            }

            try
            {
                return sdlRenderer.CreateTextureFromSurface(surface);
            }
            finally
            {
                SDL3.SDL_DestroySurface(surface);
            }
        }
    }
}