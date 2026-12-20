using System;
using System.IO;

namespace ScienceFramework.Resource
{
    /// <summary>
    /// 内容根：把应用使用的资源限制在单一目录内，并提供受限的虚拟路径解析。
    /// <para>
    /// 默认根目录是 <c>AppContext.BaseDirectory/content</c>；命令行参数
    /// <c>--content-root &lt;path&gt;</c> 或 <c>--content-root=&lt;path&gt;</c> 可覆盖它。
    /// </para>
    /// <para>
    /// 资源统一通过 <c>assets://</c> 虚拟路径访问。虚拟路径只允许普通相对路径段，
    /// 不允许 <c>..</c>、根路径、空路径段或反斜杠逃逸；最终路径还会再次校验是否仍在根目录内。
    /// </para>
    /// </summary>
    public sealed class ContentRoot
    {
        /// <summary>虚拟资源路径前缀。</summary>
        public const string AssetPrefix = "assets://";

        /// <summary>命令行覆盖选项名。</summary>
        public const string CommandLineOption = "--content-root";

        /// <summary>命令行覆盖选项的等号形式前缀。</summary>
        private const string CommandLineEqualsPrefix = "--content-root=";

        private readonly string rootPath;

        /// <summary>
        /// 使用指定目录创建内容根。相对路径按当前工作目录解析。
        /// </summary>
        /// <param name="path">内容根目录。</param>
        /// <exception cref="ArgumentException"><paramref name="path"/> 为空时抛出。</exception>
        /// <exception cref="DirectoryNotFoundException">目录不存在时抛出。</exception>
        public ContentRoot(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                throw new ArgumentException("内容根路径不能为空。", nameof(path));
            }

            string fullPath = Path.GetFullPath(path);
            if (Directory.Exists(fullPath) == false)
            {
                throw new DirectoryNotFoundException("内容根目录不存在：" + fullPath);
            }

            this.rootPath = Path.TrimEndingDirectorySeparator(fullPath);
        }

        /// <summary>规范化后的内容根绝对路径。</summary>
        public string RootPath
        {
            get
            {
                return this.rootPath;
            }
        }

        /// <summary>
        /// 返回默认内容根：<c>AppContext.BaseDirectory/content</c>。
        /// </summary>
        /// <returns>规范化后的绝对路径。</returns>
        public static string GetDefaultRootPath()
        {
            return Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "content"));
        }

        /// <summary>
        /// 从命令行参数创建内容根；没有覆盖选项时使用默认内容根。
        /// </summary>
        /// <param name="args">命令行参数。未知参数会被忽略。</param>
        /// <returns>内容根。</returns>
        /// <exception cref="ArgumentNullException"><paramref name="args"/> 为 null 时抛出。</exception>
        /// <exception cref="ArgumentException">覆盖选项缺少路径时抛出。</exception>
        /// <exception cref="DirectoryNotFoundException">内容根目录不存在时抛出。</exception>
        public static ContentRoot FromCommandLine(string[] args)
        {
            if (args == null)
            {
                throw new ArgumentNullException(nameof(args));
            }

            string? overridePath = null;
            for (int index = 0; index < args.Length; index++)
            {
                string argument = args[index];
                if (string.Equals(argument, CommandLineOption, StringComparison.Ordinal))
                {
                    if (index + 1 >= args.Length)
                    {
                        throw new ArgumentException("命令行选项缺少路径：" + CommandLineOption, nameof(args));
                    }

                    overridePath = args[index + 1];
                    index = index + 1;
                }
                else if (argument.StartsWith(CommandLineEqualsPrefix, StringComparison.Ordinal))
                {
                    overridePath = argument.Substring(CommandLineEqualsPrefix.Length);
                }
            }

            if (string.IsNullOrWhiteSpace(overridePath))
            {
                if (overridePath != null)
                {
                    throw new ArgumentException("命令行选项内容根路径不能为空。", nameof(args));
                }

                return new ContentRoot(GetDefaultRootPath());
            }

            return new ContentRoot(overridePath);
        }

        /// <summary>
        /// 把 <c>assets://</c> 虚拟路径解析为内容根下的绝对文件系统路径。
        /// <para>只做路径映射和范围校验，不检查目标文件是否存在。</para>
        /// </summary>
        /// <param name="virtualPath">形如 <c>assets://fonts/font.ttf</c> 的虚拟路径。</param>
        /// <returns>内容根下的绝对路径。</returns>
        /// <exception cref="ArgumentException">路径格式非法、包含 <c>..</c> 或试图逃逸内容根时抛出。</exception>
        public string Resolve(string virtualPath)
        {
            if (string.IsNullOrWhiteSpace(virtualPath))
            {
                throw new ArgumentException("虚拟资源路径不能为空。", nameof(virtualPath));
            }

            if (virtualPath.StartsWith(AssetPrefix, StringComparison.OrdinalIgnoreCase) == false)
            {
                throw new ArgumentException("虚拟资源路径必须以 assets:// 开头。", nameof(virtualPath));
            }

            string relativePath = virtualPath.Substring(AssetPrefix.Length);
            if (relativePath.Length == 0)
            {
                throw new ArgumentException("虚拟资源路径不能只包含 assets://。", nameof(virtualPath));
            }

            relativePath = relativePath.Replace('\\', '/');
            if (relativePath[0] == '/' || Path.IsPathRooted(relativePath))
            {
                throw new ArgumentException("虚拟资源路径必须是相对路径。", nameof(virtualPath));
            }

            string[] segments = relativePath.Split('/');
            for (int index = 0; index < segments.Length; index++)
            {
                string segment = segments[index];
                if (segment.Length == 0)
                {
                    throw new ArgumentException("虚拟资源路径不能包含空路径段。", nameof(virtualPath));
                }

                if (string.Equals(segment, ".", StringComparison.Ordinal) || string.Equals(segment, "..", StringComparison.Ordinal))
                {
                    throw new ArgumentException("虚拟资源路径不能包含 . 或 .. 路径段。", nameof(virtualPath));
                }
            }

            string platformRelativePath = string.Join(Path.DirectorySeparatorChar.ToString(), segments);
            string candidatePath = Path.GetFullPath(Path.Combine(this.rootPath, platformRelativePath));
            if (this.IsInsideRoot(candidatePath) == false)
            {
                throw new ArgumentException("虚拟资源路径逃逸出内容根。", nameof(virtualPath));
            }

            return candidatePath;
        }

        /// <summary>
        /// 判断绝对路径是否位于内容根内。
        /// </summary>
        /// <param name="candidatePath">待检查的绝对路径。</param>
        /// <returns>位于根内时为 true。</returns>
        private bool IsInsideRoot(string candidatePath)
        {
            string relativePath = Path.GetRelativePath(this.rootPath, candidatePath);
            if (Path.IsPathRooted(relativePath))
            {
                return false;
            }

            if (string.Equals(relativePath, "..", StringComparison.Ordinal))
            {
                return false;
            }

            string parentPrefix = ".." + Path.DirectorySeparatorChar;
            if (relativePath.StartsWith(parentPrefix, StringComparison.Ordinal))
            {
                return false;
            }

            return true;
        }
    }
}
