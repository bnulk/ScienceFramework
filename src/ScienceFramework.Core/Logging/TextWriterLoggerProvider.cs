using System;
using System.IO;
using Microsoft.Extensions.Logging;

namespace ScienceFramework.Core.Logging
{
    /// <summary>
    /// 把日志写入任意 <see cref="TextWriter"/> 的提供程序，控制台与文件共用同一实现。
    /// <para>
    /// 为什么自己写而不是使用现成的控制台 provider：本项目只需要固定格式的一行文本，
    /// 而官方控制台 provider 会带来多个传递依赖。格式固定还有一个好处——
    /// 日志可以直接用 grep 过滤。
    /// </para>
    /// </summary>
    public sealed class TextWriterLoggerProvider : ILoggerProvider
    {
        private readonly TextWriter writer;
        private readonly bool flushOnError;
        private readonly bool disposeWriter;
        private readonly object writeLock;

        /// <summary>
        /// 创建提供程序。
        /// </summary>
        /// <param name="writer">输出目标。</param>
        /// <param name="flushOnError">是否在 Error 及以上级别立即刷新，保证崩溃前的内容落盘。</param>
        /// <param name="disposeWriter">释放时是否一并释放 <paramref name="writer"/>；控制台流必须传 false。</param>
        public TextWriterLoggerProvider(TextWriter writer, bool flushOnError, bool disposeWriter)
        {
            if (writer == null)
            {
                throw new ArgumentNullException(nameof(writer));
            }

            this.writer = writer;
            this.flushOnError = flushOnError;
            this.disposeWriter = disposeWriter;
            this.writeLock = new object();
        }

        /// <summary>
        /// 创建指定分类的日志器。
        /// </summary>
        /// <param name="categoryName">分类名，通常是类型全名。</param>
        /// <returns>日志器实例。</returns>
        public ILogger CreateLogger(string categoryName)
        {
            return new WriterLogger(this, categoryName);
        }

        /// <summary>
        /// 刷新并释放底层写入器。
        /// </summary>
        public void Dispose()
        {
            lock (this.writeLock)
            {
                this.writer.Flush();
                if (this.disposeWriter)
                {
                    this.writer.Dispose();
                }
            }
        }

        /// <summary>
        /// 写入一条日志。由 <see cref="WriterLogger"/> 调用。
        /// </summary>
        /// <param name="categoryName">分类名。</param>
        /// <param name="logLevel">级别。</param>
        /// <param name="message">消息。</param>
        /// <param name="exception">异常，可为 null。</param>
        private void Write(string categoryName, LogLevel logLevel, string message, Exception? exception)
        {
            string line = AppLogging.FormatLine(DateTimeOffset.Now, logLevel, categoryName, message, exception);

            lock (this.writeLock)
            {
                this.writer.Write(line);
                this.writer.Write(Environment.NewLine);

                if (this.flushOnError && logLevel >= LogLevel.Error)
                {
                    this.writer.Flush();
                }
            }
        }

        /// <summary>
        /// 单分类的日志器：只负责把调用转发给提供程序。
        /// </summary>
        private sealed class WriterLogger : ILogger
        {
            private readonly TextWriterLoggerProvider provider;
            private readonly string categoryName;

            /// <summary>
            /// 创建日志器。
            /// </summary>
            /// <param name="provider">所属提供程序。</param>
            /// <param name="categoryName">分类名。</param>
            public WriterLogger(TextWriterLoggerProvider provider, string categoryName)
            {
                this.provider = provider;
                this.categoryName = categoryName;
            }

            /// <summary>
            /// 当前版本不支持日志作用域，返回 null。
            /// </summary>
            /// <typeparam name="TState">状态类型。</typeparam>
            /// <param name="state">状态对象。</param>
            /// <returns>始终为 null。</returns>
            public IDisposable? BeginScope<TState>(TState state)
                where TState : notnull
            {
                return null;
            }

            /// <summary>
            /// 本提供程序不在日志器层面过滤级别，统一由工厂与格式化阶段处理。
            /// </summary>
            /// <param name="logLevel">级别。</param>
            /// <returns>始终为 true。</returns>
            public bool IsEnabled(LogLevel logLevel)
            {
                return logLevel != LogLevel.None;
            }

            /// <summary>
            /// 记录一条日志。
            /// </summary>
            /// <typeparam name="TState">状态类型。</typeparam>
            /// <param name="logLevel">级别。</param>
            /// <param name="eventId">事件标识，当前未使用。</param>
            /// <param name="state">状态对象，会被转换为文本。</param>
            /// <param name="exception">异常，可为 null。</param>
            /// <param name="formatter">状态到文本的转换函数。</param>
            public void Log<TState>(
                LogLevel logLevel,
                EventId eventId,
                TState state,
                Exception? exception,
                Func<TState, Exception?, string> formatter)
            {
                if (this.IsEnabled(logLevel) == false)
                {
                    return;
                }

                if (formatter == null)
                {
                    throw new ArgumentNullException(nameof(formatter));
                }

                string message = formatter(state, exception);
                this.provider.Write(this.categoryName, logLevel, message, exception);
            }
        }
    }
}
