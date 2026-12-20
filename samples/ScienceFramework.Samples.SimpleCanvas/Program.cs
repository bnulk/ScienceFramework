using System;
using System.Diagnostics;
using System.Globalization;
using System.Numerics;
using ScienceFramework.Core;
using ScienceFramework.Graphics;
using ScienceFramework.Platform.SDL;

namespace ScienceFramework.Samples.SimpleCanvas
{
    /// <summary>
    /// SimpleCanvas 示例：绘制一万个图元，用于验证 M2 的渲染性能与 Canvas 用法。
    /// <para>
    /// 图元布局在装载阶段一次生成，每帧只做绘制，避免把随机数生成成本算进帧时间。
    /// </para>
    /// </summary>
    internal sealed class SimpleCanvasApplication : ScienceApplication
    {

        /// <summary>逻辑视口宽度，用于生成布局。</summary>
        private const float ViewWidth = 1280.0f;

        /// <summary>逻辑视口高度。</summary>
        private const float ViewHeight = 720.0f;

        private readonly int frameLimit;
        private readonly Stopwatch elapsed = new Stopwatch();
        private readonly int shapeCount;
        private readonly Vector2[] positions;
        private readonly float[] sizes;
        private readonly Color[] colors;
        private readonly int[] kinds;

        private Canvas? canvas;
        private int renderCount;

        /// <summary>
        /// 创建示例应用。
        /// </summary>
        /// <param name="frameLimit">帧数上限；0 表示直到用户关闭。</param>
        /// <param name="shapeCount">图元数量。</param>
        public SimpleCanvasApplication(int frameLimit, int shapeCount)
        {
            this.frameLimit = frameLimit;
            this.shapeCount = shapeCount;
            this.positions = new Vector2[shapeCount];
            this.sizes = new float[shapeCount];
            this.colors = new Color[shapeCount];
            this.kinds = new int[shapeCount];
        }

        /// <summary>填写配置并打印启动信息。</summary>
        /// <param name="config">待填写的配置对象。</param>
        protected override void OnConfigure(AppConfig config)
        {
            config.Title = "ScienceFramework · SimpleCanvas（" + this.shapeCount.ToString(CultureInfo.InvariantCulture) + " 图元）";
            config.Width = 1280;
            config.Height = 720;
            config.Resizable = true;
            config.VSync = true;
            config.UseFixedTimestep = false;

            if (this.frameLimit > 0)
            {
                config.MaxFrames = this.frameLimit;
            }

            Console.WriteLine("=== ScienceFramework M2 · SimpleCanvas 基准 ===");
            Console.WriteLine(
                "[OnConfigure] 图元数量=" + this.shapeCount.ToString(CultureInfo.InvariantCulture) +
                "，VSync=" + config.VSync.ToString() +
                "，帧数上限=" + config.MaxFrames.ToString(CultureInfo.InvariantCulture));
        }

        /// <summary>装载阶段：创建画布并生成固定的图元布局。</summary>
        protected override void OnLoad()
        {
            this.elapsed.Start();
            this.canvas = new Canvas(this.Renderer);

            Random random = new Random(20261220);
            for (int index = 0; index < this.shapeCount; index++)
            {
                float x = 20.0f + (float)random.NextDouble() * (ViewWidth - 60.0f);
                float y = 20.0f + (float)random.NextDouble() * (ViewHeight - 60.0f);

                this.positions[index] = new Vector2(x, y);
                this.sizes[index] = 6.0f + (float)random.NextDouble() * 24.0f;
                this.kinds[index] = random.Next(3);

                byte red = (byte)(60 + random.Next(160));
                byte green = (byte)(60 + random.Next(160));
                byte blue = (byte)(60 + random.Next(160));
                this.colors[index] = new Color(red, green, blue, 200);
            }
        }

        /// <summary>
        /// 绘制阶段：清屏后依次绘制全部图元。
        /// </summary>
        /// <param name="time">本帧的时间信息。</param>
        protected override void OnRender(FrameTime time)
        {
            this.renderCount = this.renderCount + 1;

            this.Renderer.BeginFrame();
            this.Renderer.Clear(new Color(16, 18, 26, 255));

            Canvas? canvas = this.canvas;
            if (canvas != null)
            {
                canvas.Reset();

                for (int index = 0; index < this.shapeCount; index++)
                {
                    Vector2 position = this.positions[index];
                    float size = this.sizes[index];
                    Color color = this.colors[index];
                    int kind = this.kinds[index];

                    if (kind == 0)
                    {
                        Vector2 end = new Vector2(position.X + size * 2.0f, position.Y + size);
                        canvas.DrawLine(position, end, 1.5f, color);
                    }
                    else if (kind == 1)
                    {
                        canvas.FillCircle(position, size * 0.5f, color);
                    }
                    else
                    {
                        canvas.FillRectangle(new RectF(position.X, position.Y, size, size * 0.6f), color);
                    }
                }
            }

            if (this.renderCount % 60 == 0)
            {
                Console.WriteLine(
                    "[OnRender] 第 " + this.renderCount.ToString(CultureInfo.InvariantCulture) +
                    " 帧，FPS " + time.FramesPerSecond.ToString("F1", CultureInfo.InvariantCulture) +
                    "，图元 " + this.shapeCount.ToString(CultureInfo.InvariantCulture));
            }
        }

        /// <summary>收尾阶段：打印平均帧率。</summary>
        protected override void OnShutdown()
        {
            this.elapsed.Stop();

            double seconds = this.elapsed.Elapsed.TotalSeconds;
            double averageFps = 0.0;
            if (seconds > 0.0)
            {
                averageFps = this.renderCount / seconds;
            }

            Console.WriteLine(
                "[OnShutdown] 绘制 " + this.renderCount.ToString(CultureInfo.InvariantCulture) + " 帧，用时 " +
                this.elapsed.Elapsed.TotalMilliseconds.ToString("F1", CultureInfo.InvariantCulture) + " ms，平均 " +
                averageFps.ToString("F1", CultureInfo.InvariantCulture) + " FPS");
        }
    }

    /// <summary>
    /// 示例入口。显式 Main 是本仓库的硬性约定。
    /// </summary>
    internal static class Program
    {
        /// <summary>默认图元数量。</summary>
        private const int DefaultShapeCount = 10000;

        /// <summary>
        /// 应用程序入口。
        /// </summary>
        /// <param name="args">命令行参数：--headless 使用无窗口宿主，--frames N 限制帧数。</param>
        /// <returns>进程退出码。</returns>
        private static int Main(string[] args)
        {
            bool headless = false;
            int frameLimit = 0;
            int shapeCount = DefaultShapeCount;

            for (int index = 0; index < args.Length; index++)
            {
                if (string.Equals(args[index], "--headless", StringComparison.Ordinal))
                {
                    headless = true;
                }
                else if (string.Equals(args[index], "--frames", StringComparison.Ordinal) && index + 1 < args.Length)
                {
                    frameLimit = int.Parse(args[index + 1], CultureInfo.InvariantCulture);
                    index = index + 1;
                }
                else if (string.Equals(args[index], "--count", StringComparison.Ordinal) && index + 1 < args.Length)
                {
                    shapeCount = int.Parse(args[index + 1], CultureInfo.InvariantCulture);
                    index = index + 1;
                }
            }

            SimpleCanvasApplication application = new SimpleCanvasApplication(frameLimit, shapeCount);
            if (headless)
            {
                return application.Run(new HeadlessHost());
            }

            return application.Run(new SdlHost());
        }
    }
}
