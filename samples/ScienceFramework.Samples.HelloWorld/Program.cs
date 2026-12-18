using System;
using System.Diagnostics;
using ScienceFramework.Core;

namespace ScienceFramework.Samples.HelloWorld
{
    /// <summary>
    /// 演示 <see cref="ScienceApplication"/> 生命周期的最小应用：只打印各阶段，不做实际工作。
    /// <para>
    /// 子类只覆盖关心的阶段即可运行——这是本示例要验证的核心结论。
    /// </para>
    /// </summary>
    internal sealed class HelloWorldApplication : ScienceApplication
    {
        private readonly Stopwatch elapsed = new Stopwatch();
        private int updateCount;
        private int renderCount;

        /// <summary>
        /// 填写配置。这里把帧数限制为 120：当前没有窗口，必须有终止条件。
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
            config.MaxFrames = 120;

            Console.WriteLine("=== ScienceFramework M1 · 生命周期示例（无窗口）===");
            Console.WriteLine(
                "[OnConfigure] 尺寸=" + config.Width.ToString() + "x" + config.Height.ToString() +
                "，可缩放=" + config.Resizable.ToString() +
                "，垂直同步=" + config.VSync.ToString() +
                "，固定步长=" + config.UseFixedTimestep.ToString() +
                "，帧数上限=" + config.MaxFrames.ToString());
        }

        /// <summary>装载阶段：此时平台资源已就绪，真实应用会在这里加载数据与贴图。</summary>
        protected override void OnLoad()
        {
            this.elapsed.Start();
            Console.WriteLine("[OnLoad]      应用已装载");
        }

        /// <summary>更新阶段：真实应用会在这里推进模拟、处理输入。</summary>
        /// <param name="time">本帧的时间信息。</param>
        protected override void OnUpdate(FrameTime time)
        {
            this.updateCount = this.updateCount + 1;
        }

        /// <summary>绘制阶段：真实应用会在这里提交绘制命令。</summary>
        /// <param name="time">本帧的时间信息。</param>
        protected override void OnRender(FrameTime time)
        {
            this.renderCount = this.renderCount + 1;

            // 每 30 帧打一行，避免刷屏，同时能看出循环确实在推进。
            if (this.renderCount % 30 == 0)
            {
                Console.WriteLine(
                    "[OnRender]    第 " + (time.FrameIndex + 1).ToString() + " 帧" +
                    "，累计 " + time.TotalSeconds.ToString("F3") + " s" +
                    "，FPS " + time.FramesPerSecond.ToString("F0"));
            }
        }

        /// <summary>收尾阶段：释放资源并打印汇总。</summary>
        protected override void OnShutdown()
        {
            this.elapsed.Stop();
            Console.WriteLine(
                "[OnShutdown]  更新 " + this.updateCount.ToString() + " 次 / 绘制 " + this.renderCount.ToString() +
                " 次 / 用时 " + this.elapsed.Elapsed.TotalMilliseconds.ToString("F3") + " ms");
            Console.WriteLine("说明：无窗口宿主不限帧率，因此 FPS 数值会非常高，这是预期行为。");
        }
    }

    /// <summary>
    /// 示例入口。显式 Main 是本仓库的硬性约定（禁止顶层语句，见 docs/CONVENTIONS.md）。
    /// </summary>
    internal static class Program
    {
        /// <summary>
        /// 应用程序入口。
        /// </summary>
        /// <param name="args">命令行参数，当前版本未使用。</param>
        /// <returns>进程退出码，0 表示正常结束。</returns>
        private static int Main(string[] args)
        {
            HelloWorldApplication application = new HelloWorldApplication();
            HeadlessHost host = new HeadlessHost();
            return application.Run(host);
        }
    }
}