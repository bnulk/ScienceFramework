using System;
using SDL;
using ScienceFramework.Core;

namespace ScienceFramework.Platform.SDL
{
    /// <summary>
    /// <see cref="ITexture"/> 的 SDL 实现：包装 <c>SDL_Texture</c>。
    /// <para>
    /// 由 <see cref="SdlRenderer"/> 创建；释放时销毁底层纹理。
    /// </para>
    /// </summary>
    internal sealed unsafe class SdlTexture : ITexture, IDisposable
    {
        private SDL_Texture* handle;
        private bool disposed;

        /// <summary>
        /// 包装一个已创建的纹理。
        /// </summary>
        /// <param name="handle">SDL 纹理句柄。</param>
        /// <exception cref="ArgumentNullException"><paramref name="handle"/> 为空时抛出。</exception>
        public SdlTexture(SDL_Texture* handle)
        {
            if (handle == null)
            {
                throw new ArgumentNullException(nameof(handle));
            }

            this.handle = handle;

            float width = 0.0f;
            float height = 0.0f;
            bool sizeOk = SDL3.SDL_GetTextureSize(handle, &width, &height);
            if (sizeOk == false)
            {
                SDL3.SDL_DestroyTexture(handle);
                this.handle = null;
                throw new InvalidOperationException("读取纹理尺寸失败：" + SDL3.SDL_GetError());
            }

            this.PixelWidth = (int)width;
            this.PixelHeight = (int)height;
        }

        /// <summary>像素宽度。</summary>
        public int PixelWidth { get; private set; }

        /// <summary>像素高度。</summary>
        public int PixelHeight { get; private set; }

        /// <summary>SDL 纹理句柄，供渲染器使用。</summary>
        public SDL_Texture* Handle
        {
            get
            {
                return this.handle;
            }
        }

        /// <summary>销毁纹理。重复调用安全。</summary>
        public void Dispose()
        {
            if (this.disposed)
            {
                return;
            }

            this.disposed = true;

            if (this.handle != null)
            {
                SDL3.SDL_DestroyTexture(this.handle);
                this.handle = null;
            }
        }
    }
}