using System;
using System.Globalization;
using System.IO;
using ScienceFramework.Core;
using ScienceFramework.Platform.SDL;
using ScienceFramework.Resource;

namespace ScienceFramework.Samples.UiGallery
{
    /// <summary>UiGallery 的显式入口。</summary>
    internal static class Program
    {
        /// <summary>解析参数并运行示例。</summary>
        /// <param name="args">支持 --headless、--frames N、--content-root PATH。</param>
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
                    frameLimit = 10;
                }

                UiGalleryApplication headlessApplication = new UiGalleryApplication(null, contentRoot, frameLimit);
                return headlessApplication.Run(new HeadlessHost());
            }

            SdlHost host = new SdlHost();
            UiGalleryApplication application = new UiGalleryApplication(host, contentRoot, frameLimit);
            return application.Run(host);
        }
    }
}
