using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Numerics;
using Microsoft.Extensions.Logging;
using ScienceFramework.Core;
using ScienceFramework.Core.Logging;
using ScienceFramework.Core.Events;
using ScienceFramework.Graphics;
using ScienceFramework.Input;
using ScienceFramework.Input.Events;
using ScienceFramework.Platform.SDL;
using ScienceFramework.Resource;

namespace ScienceFramework.Samples.HelloWorld
{
    /// <summary>
    /// 演示 <see cref="ScienceApplication"/> 生命周期的示例。
    /// <para>
    /// 默认打开真实窗口（SDL 宿主），可用 --headless 切换到无窗口宿主，
    /// 用 --frames N 限制帧数以便自动化运行。
    /// </para>
    /// </summary>
    internal sealed class HelloWorldApplication : ScienceApplication
    {
        private readonly Stopwatch elapsed = new Stopwatch();
        private readonly SdlHost? platformHost;
        private readonly ContentRoot contentRoot;
        private readonly int frameLimit;
        private readonly bool hotReload;
        private int updateCount;
        private int renderCount;

        /// <summary>星形折线的顶点数（五角星：10 个顶点）。</summary>
        private const int StarPointCount = 10;

        /// <summary>字体资源虚拟路径。</summary>
        private const string FontAssetPath = "assets://fonts/NotoSansSC-Variable.ttf";

        private readonly Vector2[] starPoints = new Vector2[StarPointCount];
        private Canvas? canvas;
        private Camera2D? camera;
        private IFont? font;
        private ResourceManager? resourceManager;
        private IDisposable? keySubscription;
        private IDisposable? textSubscription;
        private IDisposable? resizeSubscription;
        private ActionMap? actionMap;
        private IDisposable? actionSubscription;
        private IWindow? window;

        /// <summary>
        /// 创建示例应用。
        /// </summary>
        /// <param name="platformHost">窗口宿主；无窗口模式下为 null。</param>
        /// <param name="contentRoot">内容根。</param>
        /// <param name="frameLimit">帧数上限；0 表示直到用户关闭。</param>
        /// <param name="hotReload">是否启用开发期资源热重载。</param>
        public HelloWorldApplication(SdlHost? platformHost, ContentRoot contentRoot, int frameLimit, bool hotReload)
        {
            this.platformHost = platformHost;
            this.contentRoot = contentRoot;
            this.frameLimit = frameLimit;
            this.hotReload = hotReload;
        }

        /// <summary>
        /// 填写配置并打印启动信息。
        /// </summary>
        /// <param name="config">待填写的配置对象。</param>
        protected override void OnConfigure(AppConfig config)
        {
            config.Title = "ScienceFramework · HelloWorld";
            config.Width = 1280;
            config.Height = 720;
            config.Resizable = true;
            config.VSync = true;
            config.UseFixedTimestep = false;

            if (this.frameLimit > 0)
            {
                config.MaxFrames = this.frameLimit;
            }

            Console.WriteLine("=== ScienceFramework M1 · 生命周期示例 ===");
            Console.WriteLine(
                "[OnConfigure] 尺寸=" + config.Width.ToString(CultureInfo.InvariantCulture) + "x" + config.Height.ToString(CultureInfo.InvariantCulture) +
                "，可缩放=" + config.Resizable.ToString() +
                "，垂直同步=" + config.VSync.ToString() +
                "，固定步长=" + config.UseFixedTimestep.ToString() +
                "，帧数上限=" + config.MaxFrames.ToString(CultureInfo.InvariantCulture));
        }

        /// <summary>
        /// 日志配置：同时写控制台与程序目录下的 logs 文件夹。
        /// </summary>
        /// <returns>日志配置。</returns>
        protected override LogOptions CreateLogOptions()
        {
            LogOptions options = new LogOptions();
            options.MinimumLevel = LogLevel.Debug;
            options.WriteToConsole = true;
            options.LogDirectory = Path.Combine(AppContext.BaseDirectory, "logs");
            options.FileNamePrefix = "helloworld";
            return options;
        }

        /// <summary>装载阶段：此时平台资源已就绪。</summary>
        protected override void OnLoad()
        {
            this.elapsed.Start();

            if (this.platformHost != null)
            {
                this.window = this.platformHost.Window;
            }

            if (this.window != null)
            {
                Console.WriteLine(
                    "[OnLoad]      窗口已创建：" + this.window.Width.ToString(CultureInfo.InvariantCulture) + "x" + this.window.Height.ToString(CultureInfo.InvariantCulture) +
                    " 逻辑像素，" + this.window.PixelWidth.ToString(CultureInfo.InvariantCulture) + "x" + this.window.PixelHeight.ToString(CultureInfo.InvariantCulture) +
                    " 物理像素，DPI 缩放 " + this.window.DpiScale.ToString("F2", CultureInfo.InvariantCulture));
                this.Logger.LogInformation(
                    "窗口已创建：{Width}x{Height}，物理 {PixelWidth}x{PixelHeight}，DPI {Scale}",
                    this.window.Width, this.window.Height, this.window.PixelWidth, this.window.PixelHeight, this.window.DpiScale);
            }
            else
            {
                Console.WriteLine("[OnLoad]      无窗口模式");
                this.Logger.LogInformation("无窗口模式启动");
            }

            this.canvas = new Canvas(this.Renderer);
            Console.WriteLine("[OnLoad]      内容根：" + this.contentRoot.RootPath);
            this.Logger.LogInformation("内容根：{ContentRoot}", this.contentRoot.RootPath);
            this.resourceManager = new ResourceManager(this.contentRoot, this.Logger);
            if (this.hotReload)
            {
                this.resourceManager.EnableHotReload();
            }

            this.camera = new Camera2D();
            float viewportWidth = this.Renderer.PixelWidth;
            float viewportHeight = this.Renderer.PixelHeight;
            if (viewportWidth <= 0.0f || viewportHeight <= 0.0f)
            {
                // 无窗口宿主没有真实帧缓冲，用配置尺寸保持相机状态有效；
                // 此时不会产生可视输出，但生命周期仍可完整运行。
                viewportWidth = this.Config.Width;
                viewportHeight = this.Config.Height;
            }

            this.camera.SetViewport(viewportWidth, viewportHeight);

            if (this.window != null)
            {
                ITexture placeholderTexture = SdlTextureLoader.CreatePlaceholderTexture(this.Renderer, 64, 64);
                this.resourceManager.SetFallback<ITexture>(placeholderTexture);
                this.resourceManager.Register<ITexture>(new SdlTextureResourceLoader(this.Renderer));
                this.resourceManager.Register<IFont>(new SdlFontResourceLoader(this.Renderer, 28.0f, this.window.DpiScale));
                this.font = this.resourceManager.Load<IFont>(FontAssetPath);
            }

            this.keySubscription = this.EventBus.Subscribe<KeyPressedEvent>(this.OnKeyPressed);
            this.textSubscription = this.EventBus.Subscribe<TextInputEvent>(this.OnTextInput);
            this.resizeSubscription = this.EventBus.Subscribe<WindowResizedEvent>(this.OnWindowResized);

            // 动作映射：键位与行为解耦（滚轮上下、Home 复位、Alt+Enter 全屏）。
            this.actionMap = new ActionMap(this.EventBus);
            this.actionMap.Bind("ZoomIn", InputBinding.CreateWheel(true));
            this.actionMap.Bind("ZoomOut", InputBinding.CreateWheel(false));
            this.actionMap.Bind("ResetView", InputBinding.FromKey(KeyCode.Home, KeyModifiers.None));
            this.actionMap.Bind("ToggleFullscreen", InputBinding.FromKey(KeyCode.Enter, KeyModifiers.Alt));
            this.actionSubscription = this.EventBus.Subscribe<ActionTriggeredEvent>(this.OnAction);

            Console.WriteLine(
                "[OnLoad]      渲染器：" + this.Renderer.PixelWidth.ToString(CultureInfo.InvariantCulture) + "x" + this.Renderer.PixelHeight.ToString(CultureInfo.InvariantCulture) +
                " 像素，垂直同步 " + this.Renderer.IsVSyncEnabled.ToString());
            this.Logger.LogInformation(
                "渲染器：{Width}x{Height} 像素，垂直同步 {VSync}",
                this.Renderer.PixelWidth, this.Renderer.PixelHeight, this.Renderer.IsVSyncEnabled);
        }

        /// <summary>更新阶段。</summary>
        /// <param name="time">本帧的时间信息。</param>
        protected override void OnUpdate(FrameTime time)
        {
            this.updateCount = this.updateCount + 1;
            ResourceManager? manager = this.resourceManager;
            if (manager != null)
            {
                manager.ProcessPendingInvalidations();
                if (this.hotReload && this.window != null)
                {
                    // 示例每帧重新请求缓存；正常命中返回原实例，失效后才会重新加载字体。
                    this.font = manager.Load<IFont>(FontAssetPath);
                }
            }
        }

        /// <summary>绘制阶段。当前没有渲染器，只打印进度。</summary>
        /// <param name="time">本帧的时间信息。</param>
        protected override void OnRender(FrameTime time)
        {
            this.renderCount = this.renderCount + 1;

            this.Renderer.BeginFrame();

            // 背景色随时间缓慢脉动：肉眼可见的"渲染管线确实在跑"的证据。
            double pulse = (Math.Sin(time.TotalSeconds * 2.0) + 1.0) * 0.5;
            byte red = (byte)(20.0 + pulse * 40.0);
            byte green = (byte)(30.0 + pulse * 30.0);
            byte blue = (byte)(80.0 + pulse * 80.0);
            this.Renderer.Clear(new Color(red, green, blue, 255));
            // 用 Canvas 画一组图形：填充圆、圆环与旋转的五角星。
            Canvas? canvas = this.canvas;
            if (canvas != null)
            {
                canvas.Reset();

                // 世界坐标网格：由相机把 y 向上的世界映射到屏幕。
                Camera2D? camera = this.camera;
                if (camera != null)
                {
                    canvas.PushTransform(camera.GetTransform());

                    for (int step = -5; step <= 5; step++)
                    {
                        float offset = step * 100.0f;
                        canvas.DrawLine(new Vector2(offset, -500.0f), new Vector2(offset, 500.0f), 1.0f, new Color(90, 110, 160, 120));
                        canvas.DrawLine(new Vector2(-500.0f, offset), new Vector2(500.0f, offset), 1.0f, new Color(90, 110, 160, 120));
                    }

                    canvas.PopTransform();
                }

                float centerX = this.Renderer.PixelWidth * 0.5f;
                float centerY = this.Renderer.PixelHeight * 0.5f;
                Vector2 center = new Vector2(centerX, centerY);

                canvas.FillCircle(center, 220.0f, new Color(40, 52, 96, 255));
                canvas.DrawCircle(center, 220.0f, 3.0f, new Color(200, 210, 255, 255));

                float rotation = (float)(time.TotalSeconds * 1.2);
                for (int index = 0; index < StarPointCount; index++)
                {
                    float radius = 200.0f;
                    if (index % 2 == 1)
                    {
                        radius = 80.0f;
                    }

                    float angle = rotation + index * (MathF.PI / 5.0f);
                    this.starPoints[index] = new Vector2(
                        centerX + MathF.Cos(angle) * radius,
                        centerY + MathF.Sin(angle) * radius);
                }

                canvas.DrawPolyline(this.starPoints, 4.0f, new Color(245, 226, 130, 255), true);

                if (this.font != null)
                {
                    canvas.DrawText("ScienceFramework 科学框架", new Vector2(40.0f, 40.0f), this.font, new Color(235, 240, 255, 255));

                if (this.window != null)
                {
                    canvas.FillCircle(this.Input.MousePosition, 5.0f, new Color(255, 180, 90, 220));
                }
                }
            }

            if (this.renderCount % 60 == 0)
            {
                Console.WriteLine(
                    "[OnRender]    第 " + this.renderCount.ToString(CultureInfo.InvariantCulture) + " 帧" +
                    "，累计 " + time.TotalSeconds.ToString("F3", CultureInfo.InvariantCulture) + " s" +
                    "，FPS " + time.FramesPerSecond.ToString("F0", CultureInfo.InvariantCulture));
            }
        }

        /// <summary>
        /// 演示事件订阅：打印非重复的按键。
        /// </summary>
        /// <param name="eventData">按键事件。</param>
        private void OnKeyPressed(KeyPressedEvent eventData)
        {
            if (eventData.IsRepeat)
            {
                return;
            }

            Console.WriteLine("[Event] 按键：" + eventData.Key.ToString());
        }

        /// <summary>
        /// 演示文本上屏：输入法提交的文字会打印到控制台。
        /// </summary>
        /// <param name="eventData">文本事件。</param>
        private void OnTextInput(TextInputEvent eventData)
        {
            Console.WriteLine("[Text] 上屏：" + eventData.Text);
        }

        /// <summary>
        /// 窗口尺寸变化时同步相机视口，保证鼠标坐标与世界坐标换算一致。
        /// </summary>
        /// <param name="eventData">窗口尺寸事件。</param>
        private void OnWindowResized(WindowResizedEvent eventData)
        {
            this.UpdateCameraViewport(eventData.Width, eventData.Height);
        }

        /// <summary>
        /// 用渲染器当前物理尺寸更新相机视口；无帧缓冲时退回窗口逻辑尺寸。
        /// </summary>
        /// <param name="fallbackWidth">回退宽度。</param>
        /// <param name="fallbackHeight">回退高度。</param>
        private void UpdateCameraViewport(int fallbackWidth, int fallbackHeight)
        {
            Camera2D? camera = this.camera;
            if (camera == null)
            {
                return;
            }

            float width = this.Renderer.PixelWidth;
            float height = this.Renderer.PixelHeight;
            if (width <= 0.0f || height <= 0.0f)
            {
                width = fallbackWidth;
                height = fallbackHeight;
            }

            if (width > 0.0f && height > 0.0f)
            {
                camera.SetViewport(width, height);
            }
        }

        /// <summary>
        /// 处理逻辑动作：键位与行为解耦，改键不需要改这里。
        /// </summary>
        /// <param name="eventData">动作事件。</param>
        private void OnAction(ActionTriggeredEvent eventData)
        {
            if (string.Equals(eventData.Action, "ToggleFullscreen", StringComparison.Ordinal))
            {
                IWindow? currentWindow = this.window;
                if (currentWindow != null)
                {
                    currentWindow.SetFullscreen(currentWindow.IsFullscreen == false);
                    this.UpdateCameraViewport(currentWindow.Width, currentWindow.Height);
                }

                return;
            }

            Camera2D? camera = this.camera;
            if (camera == null)
            {
                return;
            }

            if (string.Equals(eventData.Action, "ZoomIn", StringComparison.Ordinal))
            {
                camera.ZoomAt(this.Input.MousePosition, 1.1f);
                return;
            }

            if (string.Equals(eventData.Action, "ZoomOut", StringComparison.Ordinal))
            {
                camera.ZoomAt(this.Input.MousePosition, 1.0f / 1.1f);
                return;
            }

            if (string.Equals(eventData.Action, "ResetView", StringComparison.Ordinal))
            {
                camera.Position = Vector2.Zero;
                camera.Zoom = 1.0f;
            }
        }

        /// <summary>收尾阶段：释放资源并打印汇总。</summary>
        protected override void OnShutdown()
        {
            this.elapsed.Stop();

            if (this.keySubscription != null)
            {
                this.keySubscription.Dispose();
                this.keySubscription = null;
            }

            if (this.textSubscription != null)
            {
                this.textSubscription.Dispose();
                this.textSubscription = null;
            }

            if (this.resizeSubscription != null)
            {
                this.resizeSubscription.Dispose();
                this.resizeSubscription = null;
            }

            if (this.actionSubscription != null)
            {
                this.actionSubscription.Dispose();
                this.actionSubscription = null;
            }

            if (this.actionMap != null)
            {
                this.actionMap.Dispose();
                this.actionMap = null;
            }

            if (this.resourceManager != null)
            {
                this.resourceManager.Dispose();
                this.resourceManager = null;
                this.font = null;
            }
            Console.WriteLine(
                "[OnShutdown]  更新 " + this.updateCount.ToString(CultureInfo.InvariantCulture) + " 次 / 绘制 " + this.renderCount.ToString(CultureInfo.InvariantCulture) +
                " 次 / 用时 " + this.elapsed.Elapsed.TotalMilliseconds.ToString("F3", CultureInfo.InvariantCulture) + " ms");
            this.Logger.LogInformation(
                "结束：更新 {Updates} 次，绘制 {Renders} 次，用时 {ElapsedMs:F3} 毫秒",
                this.updateCount, this.renderCount, this.elapsed.Elapsed.TotalMilliseconds);
        }
    }

    /// <summary>
    /// 示例入口。显式 Main 是本仓库的硬性约定（禁止顶层语句）。
    /// </summary>
    internal static class Program
    {
        /// <summary>
        /// 应用程序入口。
        /// </summary>
        /// <param name="args">命令行参数：--headless、--frames N、--content-root PATH、--hot-reload。</param>
        /// <returns>进程退出码。</returns>
        private static int Main(string[] args)
        {
            ContentRoot contentRoot;
            try
            {
                contentRoot = ContentRoot.FromCommandLine(args);
            }
            catch (ArgumentException exception)
            {
                Console.Error.WriteLine(exception.Message);
                return 2;
            }
            catch (DirectoryNotFoundException exception)
            {
                Console.Error.WriteLine(exception.Message);
                return 2;
            }

            bool headless = false;
            int frameLimit = 0;
            bool hotReload = false;

            for (int index = 0; index < args.Length; index++)
            {
                if (string.Equals(args[index], "--headless", StringComparison.Ordinal))
                {
                    headless = true;
                }
                else if (string.Equals(args[index], "--hot-reload", StringComparison.Ordinal))
                {
                    hotReload = true;
                }
                else if (string.Equals(args[index], "--frames", StringComparison.Ordinal) && index + 1 < args.Length)
                {
                    frameLimit = int.Parse(args[index + 1], CultureInfo.InvariantCulture);
                    index = index + 1;
                }
            }

            if (headless)
            {
                if (frameLimit <= 0)
                {
                    frameLimit = 120;
                }

                HelloWorldApplication headlessApplication = new HelloWorldApplication(null, contentRoot, frameLimit, hotReload);
                HeadlessHost headlessHost = new HeadlessHost();
                return headlessApplication.Run(headlessHost);
            }

            SdlHost sdlHost = new SdlHost();
            HelloWorldApplication windowApplication = new HelloWorldApplication(sdlHost, contentRoot, frameLimit, hotReload);
            return windowApplication.Run(sdlHost);
        }
    }
}
