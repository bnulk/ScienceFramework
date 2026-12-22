using System;
using System.Globalization;
using System.IO;
using ScienceFramework.Core;
using ScienceFramework.Platform.SDL;
using ScienceFramework.Resource;

namespace ScienceFramework.Samples.ScienceAtlas
{
    /// <summary>
    /// ScienceAtlas 示例的显式入口。
    /// <para>
    /// 默认打开 SDL 窗口；无窗口模式用于自动化烟雾测试。数据路径统一由
    /// <see cref="ContentRoot"/> 解析，不在示例代码中硬编码绝对路径。
    /// </para>
    /// </summary>
    internal static class Program
    {
        /// <summary>
        /// 应用程序入口。
        /// </summary>
        /// <param name="args">支持 --headless、--frames N 与 --content-root PATH。</param>
        /// <returns>进程退出码，0 表示正常结束。</returns>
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
            }

            if (headless)
            {
                if (frameLimit <= 0)
                {
                    frameLimit = 3;
                }

                HeadlessHost headlessHost = new HeadlessHost();
                ScienceAtlasApplication headlessApplication = new ScienceAtlasApplication(null, contentRoot, frameLimit);
                return headlessApplication.Run(headlessHost);
            }

            SdlHost host = new SdlHost();
            ScienceAtlasApplication application = new ScienceAtlasApplication(host, contentRoot, frameLimit);
            return application.Run(host);
        }
    }
}
