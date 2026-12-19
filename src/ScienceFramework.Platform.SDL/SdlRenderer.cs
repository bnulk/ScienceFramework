using System;
using SDL;
using ScienceFramework.Core;

namespace ScienceFramework.Platform.SDL
{
    /// <summary>
    /// <see cref="IRenderer"/> 的 SDL 实现：包装 <c>SDL_Renderer</c>。
    /// <para>
    /// 本里程碑只承担"清屏 + 呈现"两件事；具体图元绘制由 M2 的 Canvas 建立在其上。
    /// 垂直同步在创建时设置，并回读实际状态：某些驱动（例如 dummy）会拒绝开启，
    /// 此时 <see cref="IsVSyncEnabled"/> 如实返回 false。
    /// </para>
    /// </summary>
    internal sealed unsafe class SdlRenderer : IRenderer, IDisposable
    {
        private readonly SdlWindow window;

        /// <summary>SDL 渲染器句柄；释放后为 null。</summary>
        private SDL_Renderer* handle;

        /// <summary>垂直同步是否真正生效。</summary>
        private bool vsyncEnabled;

        /// <summary>是否已释放。</summary>
        private bool disposed;

        /// <summary>
        /// 在已创建的窗口上建立渲染器。
        /// </summary>
        /// <param name="window">目标窗口。</param>
        /// <param name="requestVSync">是否请求开启垂直同步。</param>
        /// <exception cref="ArgumentNullException"><paramref name="window"/> 为 null 时抛出。</exception>
        /// <exception cref="InvalidOperationException">SDL 创建渲染器失败时抛出。</exception>
        public SdlRenderer(SdlWindow window, bool requestVSync)
        {
            if (window == null)
            {
                throw new ArgumentNullException(nameof(window));
            }

            this.window = window;

            // 传 null 表示让 SDL 自行选择当前平台最合适的渲染驱动。
            Utf8String noName = default(Utf8String);
            this.handle = SDL3.SDL_CreateRenderer(window.Handle, noName);
            if (this.handle == null)
            {
                throw new InvalidOperationException("创建渲染器失败：" + SDL3.SDL_GetError());
            }

            int requested = 0;
            if (requestVSync)
            {
                requested = 1;
            }

            SDL3.SDL_SetRenderVSync(this.handle, requested);

            // 回读实际值：驱动可能拒绝请求，配置意图与实际结果必须区分。
            int actual = 0;
            bool readOk = SDL3.SDL_GetRenderVSync(this.handle, &actual);
            this.vsyncEnabled = readOk && actual != 0;
        }

        /// <summary>帧缓冲宽度（物理像素）。</summary>
        public int PixelWidth
        {
            get
            {
                return this.window.PixelWidth;
            }
        }

        /// <summary>帧缓冲高度（物理像素）。</summary>
        public int PixelHeight
        {
            get
            {
                return this.window.PixelHeight;
            }
        }

        /// <summary>垂直同步是否真正生效。</summary>
        public bool IsVSyncEnabled
        {
            get
            {
                return this.vsyncEnabled;
            }
        }

        /// <summary>
        /// 开始一帧。当前无批处理状态需要重置，保留该调用以保证上层代码在
        /// 后续引入批处理时无需修改。
        /// </summary>
        public void BeginFrame()
        {
        }

        /// <summary>
        /// 设置清屏颜色并清空当前帧。
        /// </summary>
        /// <param name="color">背景颜色。</param>
        public void Clear(Color color)
        {
            if (this.disposed)
            {
                return;
            }

            bool colorOk = SDL3.SDL_SetRenderDrawColor(this.handle, color.R, color.G, color.B, color.A);
            if (colorOk == false)
            {
                throw new InvalidOperationException("设置清屏颜色失败：" + SDL3.SDL_GetError());
            }

            bool clearOk = SDL3.SDL_RenderClear(this.handle);
            if (clearOk == false)
            {
                throw new InvalidOperationException("清屏失败：" + SDL3.SDL_GetError());
            }
        }

        /// <summary>
        /// 提交本帧到窗口。
        /// </summary>
        public void EndFrame()
        {
            if (this.disposed)
            {
                return;
            }

            bool presentOk = SDL3.SDL_RenderPresent(this.handle);
            if (presentOk == false)
            {
                throw new InvalidOperationException("提交帧失败：" + SDL3.SDL_GetError());
            }
        }

        /// <summary>
        /// 销毁渲染器。重复调用安全。
        /// </summary>
        public void Dispose()
        {
            if (this.disposed)
            {
                return;
            }

            this.disposed = true;

            if (this.handle != null)
            {
                SDL3.SDL_DestroyRenderer(this.handle);
                this.handle = null;
            }
        }
    }
}