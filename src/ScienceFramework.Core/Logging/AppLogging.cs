using Microsoft.Extensions.Logging;
using System;
using System.Globalization;
using System.IO;
using System.Text;
using System.Xml.Linq;

namespace ScienceFramework.Core.Logging
{
    /// <summary>
    /// 日志装配入口：根据 <see cref="LogOptions"/> 创建 <see cref="ILoggerFactory"/>。
    /// <para>
    /// 只依赖微软的抽象包，不依赖任何具体 provider 包；
    /// 控制台与文件两个 sink 由本项目实现，以保证输出格式固定、依赖链最短。
    /// </para>
    /// </summary>
    public static class AppLogging
    {
        /// <summary>
        /// 按配置创建日志工厂。调用方负责在使用完毕后释放返回的工厂。
        /// </summary>
        /// <param name="options">日志配置。</param>
        /// <returns>日志工厂。</returns>
        /// <exception cref="ArgumentNullException"><paramref name="options"/> 为 null 时抛出。</exception>
        public static ILoggerFactory CreateFactory(LogOptions options)
        {
            if (options == null)
            {
                throw new ArgumentNullException(nameof(options));
            }

            SimpleLoggerFactory factory = new SimpleLoggerFactory();

            if (options.WriteToConsole)
            {
                // 标准错误流不属于本类，释放时不能关闭它。
                factory.AddProvider(new TextWriterLoggerProvider(Console.Error, false, false));
            }

            if (string.IsNullOrWhiteSpace(options.LogDirectory) == false)
            {
                factory.AddProvider(CreateFileProvider(options));
            }

            factory.SetMinimumLevel(options.MinimumLevel);
            return factory;
        }

        /// <summary>
        /// 把一条日志格式化为一整段文本（不含行尾换行）。
        /// <para>
        /// 格式固定为：时间 [级别] 分类: 消息，异常另起一行附在末尾。
        /// 固定格式便于命令行 grep 与后续工具解析。
        /// </para>
        /// </summary>
        /// <param name="timestamp">时间戳。</param>
        /// <param name="level">级别。</param>
        /// <param name="category">分类名。</param>
        /// <param name="message">消息。</param>
        /// <param name="exception">异常，可为 null。</param>
        /// <returns>格式化结果。</returns>
        public static string FormatLine(
            DateTimeOffset timestamp,
            LogLevel level,
            string category,
            string message,
            Exception? exception)
        {
            string time = timestamp.ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture);
            string line = time + " [" + GetLevelTag(level) + "] " + category + ": " + message;

            if (exception != null)
            {
                line = line + Environment.NewLine + exception.ToString();
            }

            return line;
        }

        /// <summary>
        /// 把级别转换为三字母标记。
        /// </summary>
        /// <param name="level">级别。</param>
        /// <returns>标记文本。</returns>
        private static string GetLevelTag(LogLevel level)
        {
            switch (level)
            {
                case LogLevel.Trace:
                    return "TRC";
                case LogLevel.Debug:
                    return "DBG";
                case LogLevel.Information:
                    return "INF";
                case LogLevel.Warning:
                    return "WRN";
                case LogLevel.Error:
                    return "ERR";
                case LogLevel.Critical:
                    return "CRT";
                default:
                    return "NON";
            }
        }

        /// <summary>
        /// 创建按天命名的文件日志提供程序。
        /// </summary>
        /// <param name="options">日志配置。</param>
        /// <returns>文件日志提供程序。</returns>
        private static TextWriterLoggerProvider CreateFileProvider(LogOptions options)
        {
            string? directory = options.LogDirectory;
            if (directory == null)
            {
                throw new ArgumentException("日志目录不能为 null。", nameof(options));
            }

            Directory.CreateDirectory(directory);

            string dateText = DateTimeOffset.Now.ToString("yyyyMMdd", CultureInfo.InvariantCulture);
            string fileName = options.FileNamePrefix + "-" + dateText + ".log";
            string path = Path.Combine(directory, fileName);

            FileStream stream = new FileStream(path, FileMode.Append, FileAccess.Write, FileShare.Read);
            StreamWriter writer = new StreamWriter(stream, new UTF8Encoding(true));

            // 文件属于本类，释放时一并关闭；Error 及以上立即刷新，保证崩溃信息落盘。
            return new TextWriterLoggerProvider(writer, true, true);
        }
    }
}