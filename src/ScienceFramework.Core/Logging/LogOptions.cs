using System;
using Microsoft.Extensions.Logging;

namespace ScienceFramework.Core.Logging
{
    /// <summary>
    /// 日志配置：级别与输出目标。
    /// <para>
    /// 所有决定"写到哪里"的字段都由应用填入。框架只使用这些值，
    /// 不在任何地方硬编码路径——桌面写本地目录、移动端写应用私有目录，
    /// 由应用根据平台决定。
    /// </para>
    /// </summary>
    public sealed class LogOptions
    {
        private LogLevel minimumLevel;
        private bool writeToConsole;
        private string? logDirectory;
        private string fileNamePrefix;

        /// <summary>
        /// 创建默认配置：级别 Information，写控制台，不写文件。
        /// </summary>
        public LogOptions()
        {
            this.minimumLevel = LogLevel.Information;
            this.writeToConsole = true;
            this.logDirectory = null;
            this.fileNamePrefix = "scienceframework";
        }

        /// <summary>最低记录级别；低于该级别的日志会被直接跳过，不产生格式化开销。</summary>
        public LogLevel MinimumLevel
        {
            get
            {
                return this.minimumLevel;
            }

            set
            {
                this.minimumLevel = value;
            }
        }

        /// <summary>
        /// 是否输出到标准错误流。
        /// <para>
        /// 刻意写入 <c>stderr</c> 而不是 <c>stdout</c>：标准输出保持干净，
        /// 便于命令行工具把计算结果重定向到文件或管道。
        /// </para>
        /// </summary>
        public bool WriteToConsole
        {
            get
            {
                return this.writeToConsole;
            }

            set
            {
                this.writeToConsole = value;
            }
        }

        /// <summary>
        /// 日志目录；为 null 时不写文件。
        /// <para>
        /// 该目录由应用提供，框架只负责在目录不存在时创建。
        /// </para>
        /// </summary>
        public string? LogDirectory
        {
            get
            {
                return this.logDirectory;
            }

            set
            {
                this.logDirectory = value;
            }
        }

        /// <summary>日志文件名前缀，最终文件名为 前缀-yyyyMMdd.log。</summary>
        /// <exception cref="ArgumentException">赋值为空或纯空白时抛出。</exception>
        public string FileNamePrefix
        {
            get
            {
                return this.fileNamePrefix;
            }

            set
            {
                if (string.IsNullOrWhiteSpace(value))
                {
                    throw new ArgumentException("日志文件名前缀不能为空或纯空白。", nameof(this.FileNamePrefix));
                }

                this.fileNamePrefix = value;
            }
        }
    }
}