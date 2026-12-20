using System;
using SDL;
using ScienceFramework.Core;
using ScienceFramework.Graphics;

namespace ScienceFramework.Platform.SDL
{
    /// <summary>
    /// 图片加载：用 SDL_image 解码文件并转换为纹理。
    /// <para>
    /// 支持 SDL_image 的现代与旧格式，包括 PNG、JPG、BMP、GIF、TGA、PCX、LBM、
    /// PNM、XPM、XCF 等（取决于随包分发的原生 SDL3_image 编译选项）。
    /// 纹理创建时自动开启 alpha 混合，因此带透明通道的图片可以直接叠加。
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
            return LoadTexture(renderer, path, TexturePowerOfTwoMode.None);
        }

        /// <summary>
        /// 从文件加载图片纹理，并按需要转换为 POT 尺寸。
        /// </summary>
        /// <param name="renderer">SDL 渲染器。</param>
        /// <param name="path">图片文件路径。</param>
        /// <param name="powerOfTwoMode">非 POT 图像的处理方式。</param>
        /// <returns>纹理句柄。</returns>
        /// <exception cref="ArgumentNullException"><paramref name="renderer"/> 为 null 时抛出。</exception>
        /// <exception cref="ArgumentException"><paramref name="path"/> 为空，或渲染器不是 SDL 实现时抛出。</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="powerOfTwoMode"/> 非法时抛出。</exception>
        /// <exception cref="InvalidOperationException">解码、缩放或创建纹理失败时抛出。</exception>
        public static ITexture LoadTexture(IRenderer renderer, string path, TexturePowerOfTwoMode powerOfTwoMode)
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

            if (powerOfTwoMode != TexturePowerOfTwoMode.None && powerOfTwoMode != TexturePowerOfTwoMode.Scale)
            {
                throw new ArgumentOutOfRangeException(nameof(powerOfTwoMode), powerOfTwoMode, "未知的 POT 处理方式。");
            }

            SDL_Surface* surface = SDL3_image.IMG_Load(path);
            if (surface == null)
            {
                throw new InvalidOperationException("加载图片失败：" + SDL3.SDL_GetError() + "，路径：" + path);
            }

            try
            {
                if (powerOfTwoMode == TexturePowerOfTwoMode.Scale)
                {
                    int targetWidth = PowerOfTwoSize.Next(surface->w);
                    int targetHeight = PowerOfTwoSize.Next(surface->h);
                    if (targetWidth != surface->w || targetHeight != surface->h)
                    {
                        SDL_Surface* scaledSurface = SDL3.SDL_ScaleSurface(
                            surface,
                            targetWidth,
                            targetHeight,
                            SDL_ScaleMode.SDL_SCALEMODE_NEAREST);
                        if (scaledSurface == null)
                        {
                            throw new InvalidOperationException("缩放 POT 纹理失败：" + SDL3.SDL_GetError() + "，路径：" + path);
                        }

                        SDL3.SDL_DestroySurface(surface);
                        surface = scaledSurface;
                    }
                }

                return sdlRenderer.CreateTextureFromSurface(surface);
            }
            finally
            {
                SDL3.SDL_DestroySurface(surface);
            }
        }

        /// <summary>
        /// 创建一个纯洋红色的占位纹理，用于发布版缺失资源降级。
        /// </summary>
        /// <param name="renderer">SDL 渲染器。</param>
        /// <param name="width">占位宽度（像素），必须大于 0。</param>
        /// <param name="height">占位高度（像素），必须大于 0。</param>
        /// <returns>占位纹理，调用方负责释放。</returns>
        /// <exception cref="ArgumentNullException"><paramref name="renderer"/> 为 null 时抛出。</exception>
        /// <exception cref="ArgumentException">渲染器不是 SDL 实现时抛出。</exception>
        /// <exception cref="ArgumentOutOfRangeException">宽或高小于等于 0 时抛出。</exception>
        /// <exception cref="InvalidOperationException">创建表面或纹理失败时抛出。</exception>
        public static ITexture CreatePlaceholderTexture(IRenderer renderer, int width, int height)
        {
            if (renderer == null)
            {
                throw new ArgumentNullException(nameof(renderer));
            }

            SdlRenderer? sdlRenderer = renderer as SdlRenderer;
            if (sdlRenderer == null)
            {
                throw new ArgumentException("占位纹理需要 SDL 渲染器。", nameof(renderer));
            }

            if (width <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(width), width, "占位纹理宽度必须大于 0。");
            }

            if (height <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(height), height, "占位纹理高度必须大于 0。");
            }

            SDL_Surface* surface = SDL3.SDL_CreateSurface(width, height, SDL_PixelFormat.SDL_PIXELFORMAT_RGBA8888);
            if (surface == null)
            {
                throw new InvalidOperationException("创建占位纹理表面失败：" + SDL3.SDL_GetError());
            }

            try
            {
                bool cleared = SDL3.SDL_ClearSurface(surface, 1.0f, 0.0f, 1.0f, 1.0f);
                if (cleared == false)
                {
                    throw new InvalidOperationException("填充占位纹理颜色失败：" + SDL3.SDL_GetError());
                }

                return sdlRenderer.CreateTextureFromSurface(surface);
            }
            finally
            {
                SDL3.SDL_DestroySurface(surface);
            }
        }
    }
}
