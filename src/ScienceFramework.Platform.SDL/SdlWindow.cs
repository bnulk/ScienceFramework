using System;
using SDL;
using ScienceFramework.Core;

namespace ScienceFramework.Platform.SDL
{
    /// <summary>
    /// <see cref="IWindow"/> 的 SDL 实现：持有一个 SDL 窗口句柄，并维护尺寸与缩放状态。
    /// <para>
    /// 该类是框架内唯一直接接触 <c>SDL_Window</c> 的地方（除宿主以外的平台实现）。
    /// 事件由宿主泵出后交给 <see cref="HandleEvent"/> 处理，窗口自身不主动轮询。
    /// </para>
    /// </summary>
    internal sealed unsafe class SdlWindow : IWindow, IDisposable
    {
        /// <summary>SDL 窗口句柄；释放后为 null。</summary>
        private SDL_Window* handle;

        /// <summary>当前标题。</summary>
        private string title;

        /// <summary>逻辑宽度（点）。</summary>
        private int width;

        /// <summary>逻辑高度（点）。</summary>
        private int height;

        /// <summary>物理宽度（像素）。</summary>
        private int pixelWidth;

        /// <summary>物理高度（像素）。</summary>
        private int pixelHeight;

        /// <summary>DPI 缩放比例。</summary>
        private float dpiScale;

        /// <summary>是否允许缩放。</summary>
        private bool resizable;

        /// <summary>是否已请求关闭。</summary>
        private bool closeRequested;

        /// <summary>是否已释放。</summary>
        private bool disposed;

        /// <summary>
        /// 按配置创建窗口。调用前必须已完成 SDL 视频子系统初始化。
        /// </summary>
        /// <param name="config">已校验的应用配置。</param>
        /// <exception cref="InvalidOperationException">SDL 创建窗口失败时抛出，消息包含 SDL 错误文本。</exception>
        public SdlWindow(AppConfig config)
        {
            // 高像素密度：让帧缓冲按物理像素分配，DPI 缩放下不模糊。
            SDL_WindowFlags flags = SDL_WindowFlags.SDL_WINDOW_HIGH_PIXEL_DENSITY;
            if (config.Resizable)
            {
                flags = flags | SDL_WindowFlags.SDL_WINDOW_RESIZABLE;
            }

            this.handle = SDL3.SDL_CreateWindow(config.Title, config.Width, config.Height, flags);
            if (this.handle == null)
            {
                throw new InvalidOperationException("创建窗口失败：" + SDL3.SDL_GetError());
            }

            this.title = config.Title;
            this.resizable = config.Resizable;
            this.RefreshMetrics();
        }

        /// <summary>当前标题。</summary>
        public string Title
        {
            get
            {
                return this.title;
            }
        }

        /// <summary>逻辑宽度（点）。</summary>
        public int Width
        {
            get
            {
                return this.width;
            }
        }

        /// <summary>逻辑高度（点）。</summary>
        public int Height
        {
            get
            {
                return this.height;
            }
        }

        /// <summary>物理宽度（像素）。</summary>
        public int PixelWidth
        {
            get
            {
                return this.pixelWidth;
            }
        }

        /// <summary>物理高度（像素）。</summary>
        public int PixelHeight
        {
            get
            {
                return this.pixelHeight;
            }
        }

        /// <summary>DPI 缩放比例。</summary>
        public float DpiScale
        {
            get
            {
                return this.dpiScale;
            }
        }

        /// <summary>是否允许缩放。</summary>
        public bool IsResizable
        {
            get
            {
                return this.resizable;
            }
        }

        /// <summary>窗口当前是否处于全屏状态。</summary>
        public bool IsFullscreen
        {
            get
            {
                if (this.disposed)
                {
                    return false;
                }

                SDL_WindowFlags flags = SDL3.SDL_GetWindowFlags(this.handle);
                return (flags & SDL_WindowFlags.SDL_WINDOW_FULLSCREEN) == SDL_WindowFlags.SDL_WINDOW_FULLSCREEN;
            }
        }

        /// <summary>是否已请求关闭。</summary>
        public bool IsCloseRequested
        {
            get
            {
                return this.closeRequested;
            }
        }

        /// <summary>
        /// 设置窗口标题。
        /// </summary>
        /// <param name="title">新标题，不能为空。</param>
        /// <exception cref="ArgumentException">标题为空或纯空白时抛出。</exception>
        /// <exception cref="ObjectDisposedException">窗口已释放时抛出。</exception>
        public void SetTitle(string title)
        {
            if (string.IsNullOrWhiteSpace(title))
            {
                throw new ArgumentException("窗口标题不能为空或纯空白。", nameof(title));
            }

            if (this.disposed)
            {
                throw new ObjectDisposedException(nameof(SdlWindow));
            }

            this.title = title;
            SDL3.SDL_SetWindowTitle(this.handle, title);
        }

        /// <summary>
        /// 切换窗口全屏状态。
        /// </summary>
        /// <param name="fullscreen">true 表示进入全屏，false 表示退出全屏。</param>
        /// <exception cref="ObjectDisposedException">窗口已释放时抛出。</exception>
        /// <exception cref="InvalidOperationException">SDL 拒绝切换时抛出。</exception>
        public void SetFullscreen(bool fullscreen)
        {
            if (this.disposed)
            {
                throw new ObjectDisposedException(nameof(SdlWindow));
            }

            bool applied = SDL3.SDL_SetWindowFullscreen(this.handle, fullscreen);
            if (applied == false)
            {
                throw new InvalidOperationException("切换全屏失败：" + SDL3.SDL_GetError());
            }

            this.RefreshMetrics();
        }

        /// <summary>
        /// 处理一条 SDL 事件：关闭请求、ESC、尺寸与缩放变化。
        /// </summary>
        /// <param name="windowEvent">事件副本。</param>
        public void HandleEvent(SDL_Event windowEvent)
        {
            uint eventType = windowEvent.type;

            if (eventType == (uint)SDL_EventType.SDL_EVENT_QUIT)
            {
                this.closeRequested = true;
                return;
            }

            if (eventType == (uint)SDL_EventType.SDL_EVENT_WINDOW_CLOSE_REQUESTED)
            {
                this.closeRequested = true;
                return;
            }

            if (eventType == (uint)SDL_EventType.SDL_EVENT_WINDOW_RESIZED)
            {
                this.RefreshMetrics();
                return;
            }

            if (eventType == (uint)SDL_EventType.SDL_EVENT_WINDOW_ENTER_FULLSCREEN || eventType == (uint)SDL_EventType.SDL_EVENT_WINDOW_LEAVE_FULLSCREEN)
            {
                this.RefreshMetrics();
                return;
            }

            if (eventType == (uint)SDL_EventType.SDL_EVENT_WINDOW_PIXEL_SIZE_CHANGED)
            {
                this.RefreshMetrics();
                return;
            }

            if (eventType == (uint)SDL_EventType.SDL_EVENT_WINDOW_DISPLAY_SCALE_CHANGED)
            {
                this.RefreshMetrics();
                return;
            }

            if (eventType == (uint)SDL_EventType.SDL_EVENT_KEY_DOWN)
            {
                // ESC 退出是窗口层的临时约定；完整输入映射由 M3 的输入系统接管。
                bool isEscape = windowEvent.key.scancode == SDL_Scancode.SDL_SCANCODE_ESCAPE;
                bool isRepeat = windowEvent.key.repeat;
                if (isEscape && isRepeat == false)
                {
                    this.closeRequested = true;
                }
            }
        }

        /// <summary>
        /// 重新读取窗口尺寸与 DPI 缩放。窗口缩放或显示器变化后调用。
        /// </summary>
        public void RefreshMetrics()
        {
            if (this.disposed)
            {
                return;
            }

            int logicalWidth = 0;
            int logicalHeight = 0;
            int physicalWidth = 0;
            int physicalHeight = 0;

            bool sizeOk = SDL3.SDL_GetWindowSize(this.handle, &logicalWidth, &logicalHeight);
            if (sizeOk == false)
            {
                throw new InvalidOperationException("读取窗口尺寸失败：" + SDL3.SDL_GetError());
            }

            bool pixelOk = SDL3.SDL_GetWindowSizeInPixels(this.handle, &physicalWidth, &physicalHeight);
            if (pixelOk == false)
            {
                throw new InvalidOperationException("读取帧缓冲尺寸失败：" + SDL3.SDL_GetError());
            }

            float scale = SDL3.SDL_GetWindowDisplayScale(this.handle);
            if (scale <= 0.0f)
            {
                // 某些驱动（例如哑驱动）不报告缩放，退化为"像素 ÷ 逻辑尺寸"。
                scale = 1.0f;
                if (logicalWidth > 0)
                {
                    scale = (float)physicalWidth / (float)logicalWidth;
                }
            }

            this.width = logicalWidth;
            this.height = logicalHeight;
            this.pixelWidth = physicalWidth;
            this.pixelHeight = physicalHeight;
            this.dpiScale = scale;
        }

        /// <summary>
        /// SDL 窗口句柄，仅供同程序集的渲染器使用。
        /// </summary>
        public SDL_Window* Handle
        {
            get
            {
                return this.handle;
            }
        }

        /// <summary>
        /// 销毁窗口。重复调用安全。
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
                SDL3.SDL_DestroyWindow(this.handle);
                this.handle = null;
            }
        }
    }
}
