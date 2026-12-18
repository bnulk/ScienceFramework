using System;
using System.Collections.Generic;
using Microsoft.Extensions.Logging;

namespace ScienceFramework.Core.Logging
{
    /// <summary>
    /// 最小日志工厂：把多个提供程序聚合成一个日志器，并按最低级别过滤。
    /// <para>
    /// .NET 运行时的引用集中只提供 <see cref="ILogger"/>、<see cref="ILoggerProvider"/>
    /// 等抽象类型，具体工厂（LoggerFactory）在独立包中。本项目只需要"过滤 + 分发"
    /// 这点逻辑，因此自己实现，避免为一个类引入整包依赖。
    /// </para>
    /// <para>
    /// 过滤在分发之前完成：级别不满足时既不格式化字符串，也不调用任何提供程序。
    /// </para>
    /// </summary>
    internal sealed class SimpleLoggerFactory : ILoggerFactory
    {
        private readonly List<ILoggerProvider> providers;
        private LogLevel minimumLevel;
        private bool disposed;

        /// <summary>
        /// 创建工厂，默认最低级别为 Information。
        /// </summary>
        public SimpleLoggerFactory()
        {
            this.providers = new List<ILoggerProvider>();
            this.minimumLevel = LogLevel.Information;
            this.disposed = false;
        }

        /// <summary>当前最低记录级别。</summary>
        public LogLevel MinimumLevel
        {
            get
            {
                return this.minimumLevel;
            }
        }

        /// <summary>
        /// 设置最低记录级别。日志器在每次记录时读取该值，因此可以在运行期调整。
        /// </summary>
        /// <param name="level">新的最低级别。</param>
        public void SetMinimumLevel(LogLevel level)
        {
            this.minimumLevel = level;
        }

        /// <summary>
        /// 注册一个提供程序。
        /// </summary>
        /// <param name="provider">日志提供程序。</param>
        /// <exception cref="ArgumentNullException"><paramref name="provider"/> 为 null 时抛出。</exception>
        /// <exception cref="ObjectDisposedException">工厂已释放时抛出。</exception>
        public void AddProvider(ILoggerProvider provider)
        {
            if (provider == null)
            {
                throw new ArgumentNullException(nameof(provider));
            }

            if (this.disposed)
            {
                throw new ObjectDisposedException(nameof(SimpleLoggerFactory));
            }

            this.providers.Add(provider);
        }

        /// <summary>
        /// 创建指定分类的日志器。日志器会记住创建时已注册的提供程序。
        /// </summary>
        /// <param name="categoryName">分类名。</param>
        /// <returns>日志器实例。</returns>
        public ILogger CreateLogger(string categoryName)
        {
            ILogger[] created = new ILogger[this.providers.Count];
            for (int index = 0; index < this.providers.Count; index++)
            {
                created[index] = this.providers[index].CreateLogger(categoryName);
            }

            return new FilteringLogger(this, created);
        }

        /// <summary>
        /// 释放全部提供程序。
        /// </summary>
        public void Dispose()
        {
            if (this.disposed)
            {
                return;
            }

            this.disposed = true;

            for (int index = 0; index < this.providers.Count; index++)
            {
                this.providers[index].Dispose();
            }

            this.providers.Clear();
        }

        /// <summary>
        /// 带级别过滤的日志器：过滤通过后再把调用分发给各提供程序。
        /// </summary>
        private sealed class FilteringLogger : ILogger
        {
            private readonly SimpleLoggerFactory factory;
            private readonly ILogger[] innerLoggers;

            /// <summary>
            /// 创建带过滤的日志器。
            /// </summary>
            /// <param name="factory">所属工厂，用于读取当前最低级别。</param>
            /// <param name="innerLoggers">各提供程序对应的日志器。</param>
            public FilteringLogger(SimpleLoggerFactory factory, ILogger[] innerLoggers)
            {
                this.factory = factory;
                this.innerLoggers = innerLoggers;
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
            /// 判断该级别是否会被记录。
            /// </summary>
            /// <param name="logLevel">级别。</param>
            /// <returns>需要记录时为 true。</returns>
            public bool IsEnabled(LogLevel logLevel)
            {
                return logLevel != LogLevel.None && logLevel >= this.factory.MinimumLevel;
            }

            /// <summary>
            /// 记录日志：先过滤，再分发给每个提供程序。
            /// <para>
            /// 注意：状态到字符串的转换只在通过过滤后发生一次，
            /// 级别被关闭时不会产生格式化开销。
            /// </para>
            /// </summary>
            /// <typeparam name="TState">状态类型。</typeparam>
            /// <param name="logLevel">级别。</param>
            /// <param name="eventId">事件标识。</param>
            /// <param name="state">状态对象。</param>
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

                for (int index = 0; index < this.innerLoggers.Length; index++)
                {
                    this.innerLoggers[index].Log(logLevel, eventId, state, exception, formatter);
                }
            }
        }
    }
}