using System;
using System.Collections.Generic;
using System.Numerics;
using SDL;
using ScienceFramework.Core;

namespace ScienceFramework.Platform.SDL
{
    /// <summary>
    /// <see cref="IFont"/> 的 SDL_ttf 实现。
    /// <para>
    /// 纹理按"逻辑字号 × <see cref="PixelScale"/>"渲染，因此高 DPI 下文字清晰；
    /// 排版尺寸按逻辑像素返回。纹理内容固定为白色，绘制时通过染色得到目标颜色，
    /// 所以同一段文字只需缓存一份，与颜色无关。
    /// </para>
    /// <para>
    /// TTF 的全局初始化与退出用引用计数管理：第一个字体创建时 <c>TTF_Init</c>，
    /// 最后一个字体释放时 <c>TTF_Quit</c>。假设字体只在主线程使用。
    /// </para>
    /// </summary>
    public sealed unsafe class SdlFont : IFont, IDisposable
    {
        private static int initializationCount;

        private readonly SdlRenderer renderer;
        private readonly float logicalSize;
        private readonly float pixelScale;
        private readonly Dictionary<string, SdlTexture> textureCache;

        private TTF_Font* handle;
        private bool disposed;

        /// <summary>
        /// 加载字体文件。
        /// </summary>
        /// <param name="renderer">SDL 渲染器，用于创建文字纹理。</param>
        /// <param name="path">字体文件路径（TTF/OTF）。</param>
        /// <param name="logicalSize">逻辑字号（像素），必须大于 0。</param>
        /// <param name="pixelScale">逻辑到纹理像素的缩放，通常取窗口 DPI 缩放，必须大于 0。</param>
        /// <exception cref="ArgumentNullException"><paramref name="renderer"/> 为 null 时抛出。</exception>
        /// <exception cref="ArgumentException"><paramref name="path"/> 为空，或渲染器不是 SDL 实现时抛出。</exception>
        /// <exception cref="ArgumentOutOfRangeException">字号或缩放小于等于 0 时抛出。</exception>
        /// <exception cref="InvalidOperationException">字体加载失败时抛出。</exception>
        public SdlFont(IRenderer renderer, string path, float logicalSize, float pixelScale)
        {
            if (renderer == null)
            {
                throw new ArgumentNullException(nameof(renderer));
            }

            SdlRenderer? sdlRenderer = renderer as SdlRenderer;
            if (sdlRenderer == null)
            {
                throw new ArgumentException("字体需要 SDL 渲染器。", nameof(renderer));
            }

            if (string.IsNullOrWhiteSpace(path))
            {
                throw new ArgumentException("字体路径不能为空。", nameof(path));
            }

            if (logicalSize <= 0.0f)
            {
                throw new ArgumentOutOfRangeException(nameof(logicalSize), logicalSize, "字号必须大于 0。");
            }

            if (pixelScale <= 0.0f)
            {
                throw new ArgumentOutOfRangeException(nameof(pixelScale), pixelScale, "像素缩放必须大于 0。");
            }

            this.renderer = sdlRenderer;
            this.logicalSize = logicalSize;
            this.pixelScale = pixelScale;
            this.textureCache = new Dictionary<string, SdlTexture>(StringComparer.Ordinal);

            EnsureInitialized();

            this.handle = SDL3_ttf.TTF_OpenFont(path, logicalSize * pixelScale);
            if (this.handle == null)
            {
                ReleaseInitialization();
                throw new InvalidOperationException("加载字体失败：" + SDL3.SDL_GetError() + "，路径：" + path);
            }
        }

        /// <summary>逻辑字号（像素）。</summary>
        public float LogicalSize
        {
            get
            {
                return this.logicalSize;
            }
        }

        /// <summary>逻辑像素到纹理像素的缩放。</summary>
        public float PixelScale
        {
            get
            {
                return this.pixelScale;
            }
        }

        /// <summary>
        /// 测量文本尺寸（逻辑像素）。空字符串返回零尺寸。
        /// </summary>
        /// <param name="text">待测量文本。</param>
        /// <returns>宽高（逻辑像素）。</returns>
        /// <exception cref="ObjectDisposedException">字体已释放时抛出。</exception>
        /// <exception cref="InvalidOperationException">测量失败时抛出。</exception>
        public Vector2 MeasureText(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return Vector2.Zero;
            }

            this.ThrowIfDisposed();

            int width = 0;
            UIntPtr measuredLength = UIntPtr.Zero;
            bool ok = SDL3_ttf.TTF_MeasureString(this.handle, text, UIntPtr.Zero, 0, &width, &measuredLength);
            if (ok == false)
            {
                throw new InvalidOperationException("测量文本失败：" + SDL3.SDL_GetError());
            }

            int height = SDL3_ttf.TTF_GetFontHeight(this.handle);
            return new Vector2(width / this.pixelScale, height / this.pixelScale);
        }

        /// <summary>
        /// 判断字体是否包含某个字符的字形。用于验证中文、日文与符号覆盖。
        /// </summary>
        /// <param name="character">字符。</param>
        /// <returns>包含字形时为 true。</returns>
        /// <exception cref="ObjectDisposedException">字体已释放时抛出。</exception>
        public bool HasGlyph(char character)
        {
            this.ThrowIfDisposed();
            bool ok = SDL3_ttf.TTF_FontHasGlyph(this.handle, character);
            return ok;
        }

        /// <summary>
        /// 取得文本纹理（白色字形），按文本缓存。
        /// </summary>
        /// <param name="text">非空文本。</param>
        /// <returns>纹理句柄。</returns>
        /// <exception cref="ArgumentException">文本为空时抛出。</exception>
        /// <exception cref="ObjectDisposedException">字体已释放时抛出。</exception>
        /// <exception cref="InvalidOperationException">渲染或创建纹理失败时抛出。</exception>
        public ITexture GetTexture(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                throw new ArgumentException("文本不能为空。", nameof(text));
            }

            this.ThrowIfDisposed();

            SdlTexture? cached;
            if (this.textureCache.TryGetValue(text, out cached))
            {
                return cached;
            }

            SDL_Color white = default(SDL_Color);
            white.r = 255;
            white.g = 255;
            white.b = 255;
            white.a = 255;

            SDL_Surface* surface = SDL3_ttf.TTF_RenderText_Blended(this.handle, text, UIntPtr.Zero, white);
            if (surface == null)
            {
                throw new InvalidOperationException("渲染文本失败：" + SDL3.SDL_GetError());
            }

            try
            {
                SdlTexture texture = this.renderer.CreateTextureFromSurface(surface);
                this.textureCache.Add(text, texture);
                return texture;
            }
            finally
            {
                SDL3.SDL_DestroySurface(surface);
            }
        }

        /// <summary>
        /// 释放字体与全部文字纹理。重复调用安全。
        /// </summary>
        public void Dispose()
        {
            if (this.disposed)
            {
                return;
            }

            this.disposed = true;

            foreach (KeyValuePair<string, SdlTexture> pair in this.textureCache)
            {
                pair.Value.Dispose();
            }

            this.textureCache.Clear();

            if (this.handle != null)
            {
                SDL3_ttf.TTF_CloseFont(this.handle);
                this.handle = null;
            }

            ReleaseInitialization();
        }

        /// <summary>首个字体创建时初始化 TTF。</summary>
        private static void EnsureInitialized()
        {
            if (initializationCount == 0)
            {
                bool ok = SDL3_ttf.TTF_Init();
                if (ok == false)
                {
                    throw new InvalidOperationException("TTF 初始化失败：" + SDL3.SDL_GetError());
                }
            }

            initializationCount = initializationCount + 1;
        }

        /// <summary>最后一个字体释放时退出 TTF。</summary>
        private static void ReleaseInitialization()
        {
            initializationCount = initializationCount - 1;
            if (initializationCount <= 0)
            {
                initializationCount = 0;
                SDL3_ttf.TTF_Quit();
            }
        }

        /// <summary>释放后继续使用属于编程错误。</summary>
        /// <exception cref="ObjectDisposedException">已释放时抛出。</exception>
        private void ThrowIfDisposed()
        {
            if (this.disposed)
            {
                throw new ObjectDisposedException(nameof(SdlFont));
            }
        }
    }
}
