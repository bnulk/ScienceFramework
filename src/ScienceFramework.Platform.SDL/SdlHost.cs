using System;
using System.Globalization;
using SDL;
using ScienceFramework.Core;

namespace ScienceFramework.Platform.SDL
{
    /// <summary>
    /// 基于 SDL 的应用宿主：负责初始化 SDL、创建窗口、泵事件与呈现。
    /// <para>
    /// 本里程碑（M1 步骤 10）只实现窗口与事件；渲染器在步骤 11 接入，
    /// 因此 <see cref="Present"/> 目前只负责更新标题栏帧率。
    /// </para>
    /// <para>
    /// 垂直同步配置暂不生效：它属于渲染器属性，将在步骤 11 中应用。
    /// </para>
    /// </summary>
    public sealed unsafe class SdlHost : IApplicationHost
    {
        /// <summary>标题栏帧率的刷新间隔（秒）。</summary>
        private const double TitleRefreshIntervalSeconds = 0.5;

        private bool sdlInitialized;
        private SdlWindow? window;
        private SdlRenderer? renderer;
        private string baseTitle;
        private double titleElapsedSeconds;

        /// <summary>
        /// 创建宿主。此时尚未初始化 SDL，窗口在 <see cref="Initialize"/> 中创建。
        /// </summary>
        public SdlHost()
        {
            this.baseTitle = string.Empty;
            this.titleElapsedSeconds = 0.0;
        }

        /// <summary>
        /// 当前窗口；初始化完成前为 null。应用可用它查询尺寸与 DPI。
        /// </summary>
        public IWindow? Window
        {
            get
            {
                return this.window;
            }
        }

        /// <summary>
        /// 当前渲染器。初始化完成后可用；在此之前的访问会抛异常。
        /// </summary>
        /// <exception cref="InvalidOperationException">尚未初始化时抛出。</exception>
        public IRenderer Renderer
        {
            get
            {
                SdlRenderer? current = this.renderer;
                if (current == null)
                {
                    throw new InvalidOperationException("渲染器只在 Initialize 之后可用。");
                }

                return current;
            }
        }

        /// <summary>
        /// 初始化 SDL 视频子系统并创建窗口。
        /// </summary>
        /// <param name="config">已校验的应用配置。</param>
        /// <exception cref="InvalidOperationException">SDL 初始化失败时抛出。</exception>
        public void Initialize(AppConfig config)
        {
            bool initOk = SDL3.SDL_Init(SDL_InitFlags.SDL_INIT_VIDEO | SDL_InitFlags.SDL_INIT_EVENTS);
            if (initOk == false)
            {
                throw new InvalidOperationException("SDL 初始化失败：" + SDL3.SDL_GetError());
            }

            this.sdlInitialized = true;
            this.baseTitle = config.Title;

            try
            {
                this.window = new SdlWindow(config);
                this.renderer = new SdlRenderer(this.window, config.VSync);
            }
            catch (Exception)
            {
                if (this.renderer != null)
                {
                    this.renderer.Dispose();
                    this.renderer = null;
                }

                if (this.window != null)
                {
                    this.window.Dispose();
                    this.window = null;
                }

                SDL3.SDL_Quit();
                this.sdlInitialized = false;
                throw;
            }
        }

        /// <summary>
        /// 取出全部待处理事件并交给窗口处理。非阻塞。
        /// </summary>
        public void PumpEvents()
        {
            if (this.window == null)
            {
                return;
            }

            SDL_Event windowEvent;
            while (true)
            {
                bool hasEvent = SDL3.SDL_PollEvent(&windowEvent);
                if (hasEvent == false)
                {
                    break;
                }

                this.window.HandleEvent(windowEvent);
            }
        }

        /// <summary>用户是否已请求关闭窗口。</summary>
        public bool IsExitRequested
        {
            get
            {
                if (this.window == null)
                {
                    return false;
                }

                return this.window.IsCloseRequested;
            }
        }

        /// <summary>
        /// 呈现一帧。步骤 10 尚无渲染器，只按固定间隔把帧率写入标题栏。
        /// </summary>
        /// <param name="time">本帧的时间信息。</param>
        public void Present(FrameTime time)
        {
            if (this.window == null)
            {
                return;
            }

            if (this.renderer != null)
            {
                this.renderer.EndFrame();
            }

            this.titleElapsedSeconds = this.titleElapsedSeconds + time.DeltaSeconds;
            if (this.titleElapsedSeconds < TitleRefreshIntervalSeconds)
            {
                return;
            }

            this.titleElapsedSeconds = 0.0;
            string frameRate = time.FramesPerSecond.ToString("F1", CultureInfo.InvariantCulture);
            this.window.SetTitle(this.baseTitle + "  |  " + frameRate + " FPS");
        }

        /// <summary>
        /// 销毁窗口并关闭 SDL。重复调用安全。
        /// </summary>
        public void Shutdown()
        {
            if (this.renderer != null)
            {
                this.renderer.Dispose();
                this.renderer = null;
            }

            if (this.window != null)
            {
                this.window.Dispose();
                this.window = null;
            }

            if (this.sdlInitialized)
            {
                SDL3.SDL_Quit();
                this.sdlInitialized = false;
            }
        }
    }
}
