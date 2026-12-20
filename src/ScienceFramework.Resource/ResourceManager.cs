using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace ScienceFramework.Resource
{
    /// <summary>
    /// 资源管理器：按类型加载资源，按“路径 + 修改时间”判断缓存是否有效，
    /// 并在释放时统一释放所有实现 <see cref="IDisposable"/> 的缓存资源。
    /// <para>
    /// 原始字节和 <see cref="JsonDocument"/> 内置加载；纹理、字体等平台相关类型
    /// 由调用方注册 <see cref="IResourceLoader{TResource}"/>。所有路径必须先通过
    /// <see cref="ContentRoot"/> 的 <c>assets://</c> 校验。
    /// </para>
    /// <para>
    /// 缓存键包含资源类型，因为同一个文件可能以不同形式使用。文件修改时间变化时，
    /// 新资源加载成功后才释放旧资源，加载失败不会破坏已有缓存。
    /// </para>
    /// <para>本类不保证线程安全；v0.1 约定只在主线程使用。</para>
    /// </summary>
    public sealed class ResourceManager : IDisposable
    {
        private readonly ContentRoot contentRoot;
        private readonly ILogger logger;
        private readonly Dictionary<Type, object> loaders;
        private readonly Dictionary<Type, object> fallbacks;
        private readonly Dictionary<ResourceKey, CacheEntry> entries;
        private readonly object invalidationGate;
        private readonly HashSet<string> pendingInvalidations;
        private readonly StringComparer pathComparer;
        private readonly StringComparison pathComparison;
        private FileSystemWatcher? watcher;
        private bool hotReloadEnabled;
        private bool disposed;

        /// <summary>
        /// 创建资源管理器并注册内置的字节与 JSON 加载器。
        /// </summary>
        /// <param name="contentRoot">内容根。</param>
        /// <exception cref="ArgumentNullException"><paramref name="contentRoot"/> 为 null 时抛出。</exception>
        public ResourceManager(ContentRoot contentRoot)
            : this(contentRoot, NullLogger.Instance)
        {
        }

        /// <summary>
        /// 创建资源管理器并指定警告日志。
        /// </summary>
        /// <param name="contentRoot">内容根。</param>
        /// <param name="logger">缺失资源回退时使用的日志。</param>
        /// <exception cref="ArgumentNullException">任一参数为 null 时抛出。</exception>
        public ResourceManager(ContentRoot contentRoot, ILogger logger)
        {
            if (contentRoot == null)
            {
                throw new ArgumentNullException(nameof(contentRoot));
            }

            if (logger == null)
            {
                throw new ArgumentNullException(nameof(logger));
            }

            this.contentRoot = contentRoot;
            this.logger = logger;
            this.loaders = new Dictionary<Type, object>();
            this.fallbacks = new Dictionary<Type, object>();
            this.entries = new Dictionary<ResourceKey, CacheEntry>();
            this.invalidationGate = new object();
            this.pathComparer = StringComparer.Ordinal;
            this.pathComparison = StringComparison.Ordinal;
            if (OperatingSystem.IsWindows())
            {
                this.pathComparer = StringComparer.OrdinalIgnoreCase;
                this.pathComparison = StringComparison.OrdinalIgnoreCase;
            }

            this.pendingInvalidations = new HashSet<string>(this.pathComparer);
            this.Register<byte[]>(new ByteArrayResourceLoader());
            this.Register<JsonDocument>(new JsonDocumentResourceLoader());
        }

        /// <summary>当前缓存条目数量。</summary>
        public int Count
        {
            get
            {
                return this.entries.Count;
            }
        }

        /// <summary>文件系统热重载是否已启用。</summary>
        public bool IsHotReloadEnabled
        {
            get
            {
                return this.hotReloadEnabled;
            }
        }

        /// <summary>
        /// 启用开发期热重载。Watcher 只排队变更；资源释放由主线程的
        /// <see cref="ProcessPendingInvalidations"/> 或下一次 <see cref="Load{TResource}"/> 完成。
        /// </summary>
        /// <exception cref="ObjectDisposedException">管理器已释放时抛出。</exception>
        /// <exception cref="InvalidOperationException">热重载已经启用时抛出。</exception>
        public void EnableHotReload()
        {
            if (this.disposed)
            {
                throw new ObjectDisposedException(nameof(ResourceManager));
            }

            if (this.hotReloadEnabled)
            {
                throw new InvalidOperationException("资源热重载已经启用。");
            }

            FileSystemWatcher newWatcher = new FileSystemWatcher(this.contentRoot.RootPath, "*");
            newWatcher.IncludeSubdirectories = true;
            newWatcher.NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite | NotifyFilters.Size | NotifyFilters.CreationTime;
            newWatcher.Changed += this.OnWatcherChanged;
            newWatcher.Created += this.OnWatcherChanged;
            newWatcher.Deleted += this.OnWatcherChanged;
            newWatcher.Renamed += this.OnWatcherRenamed;
            newWatcher.Error += this.OnWatcherError;
            newWatcher.EnableRaisingEvents = true;

            this.watcher = newWatcher;
            this.hotReloadEnabled = true;
            this.logger.LogInformation("资源热重载已启用：{ContentRoot}", this.contentRoot.RootPath);
        }

        /// <summary>停止开发期热重载。重复调用安全。</summary>
        public void DisableHotReload()
        {
            this.DisableHotReloadCore();
        }

        /// <summary>
        /// 在主线程处理 Watcher 排队的失效路径，并释放对应缓存资源。
        /// 可在每帧调用；没有待处理变更时开销很小。
        /// </summary>
        public void ProcessPendingInvalidations()
        {
            if (this.disposed)
            {
                return;
            }

            List<string> invalidatedPaths = new List<string>();
            lock (this.invalidationGate)
            {
                if (this.pendingInvalidations.Count == 0)
                {
                    return;
                }

                foreach (string path in this.pendingInvalidations)
                {
                    invalidatedPaths.Add(path);
                }

                this.pendingInvalidations.Clear();
            }

            List<ResourceKey> keysToRemove = new List<ResourceKey>();
            foreach (KeyValuePair<ResourceKey, CacheEntry> pair in this.entries)
            {
                if (this.IsInvalidated(pair.Key.FullPath, invalidatedPaths))
                {
                    keysToRemove.Add(pair.Key);
                }
            }

            for (int index = 0; index < keysToRemove.Count; index++)
            {
                ResourceKey key = keysToRemove[index];
                CacheEntry? entry;
                if (this.entries.TryGetValue(key, out entry) && entry != null)
                {
                    DisposeValue(entry.Value);
                    this.entries.Remove(key);
                }
            }

            if (keysToRemove.Count > 0)
            {
                this.logger.LogInformation("资源热重载：失效 {Count} 个缓存资源", keysToRemove.Count);
            }
        }

        /// <summary>
        /// 注册某一资源类型的加载器。每个类型只能注册一次。
        /// </summary>
        /// <typeparam name="TResource">资源类型。</typeparam>
        /// <param name="loader">加载器。</param>
        /// <exception cref="ArgumentNullException"><paramref name="loader"/> 为 null 时抛出。</exception>
        /// <exception cref="InvalidOperationException">该类型已经注册，或管理器已释放时抛出。</exception>
        public void Register<TResource>(IResourceLoader<TResource> loader) where TResource : class
        {
            if (this.disposed)
            {
                throw new ObjectDisposedException(nameof(ResourceManager));
            }

            if (loader == null)
            {
                throw new ArgumentNullException(nameof(loader));
            }

            Type resourceType = typeof(TResource);
            if (this.loaders.ContainsKey(resourceType))
            {
                throw new InvalidOperationException("资源类型已注册加载器：" + resourceType.FullName);
            }

            this.loaders.Add(resourceType, loader);
        }

        /// <summary>
        /// 为某一资源类型设置缺失文件回退实例。默认没有回退，缺失资源会抛出异常。
        /// <para>
        /// 同一类型只能设置一次；回退实例由管理器持有，并在 Dispose 时统一释放。
        /// 不要把已经由本管理器加载的缓存实例再次注册为回退。
        /// </para>
        /// </summary>
        /// <typeparam name="TResource">资源类型。</typeparam>
        /// <param name="fallback">缺失文件时返回的共享实例。</param>
        /// <exception cref="ArgumentNullException"><paramref name="fallback"/> 为 null 时抛出。</exception>
        /// <exception cref="InvalidOperationException">该类型已设置回退，或管理器已释放时抛出。</exception>
        public void SetFallback<TResource>(TResource fallback) where TResource : class
        {
            if (this.disposed)
            {
                throw new ObjectDisposedException(nameof(ResourceManager));
            }

            if (fallback == null)
            {
                throw new ArgumentNullException(nameof(fallback));
            }

            Type resourceType = typeof(TResource);
            if (this.fallbacks.ContainsKey(resourceType))
            {
                throw new InvalidOperationException("资源类型已设置回退：" + resourceType.FullName);
            }

            this.fallbacks.Add(resourceType, fallback);
        }

        /// <summary>
        /// 加载原始字节。缓存命中时返回同一个数组实例。
        /// </summary>
        /// <param name="virtualPath">资源虚拟路径。</param>
        /// <returns>文件字节。</returns>
        public byte[] LoadBytes(string virtualPath)
        {
            return this.Load<byte[]>(virtualPath);
        }

        /// <summary>
        /// 加载 JSON 文档。返回的文档由资源管理器持有，调用方不要自行释放。
        /// </summary>
        /// <param name="virtualPath">资源虚拟路径。</param>
        /// <returns>JSON 文档。</returns>
        public JsonDocument LoadJson(string virtualPath)
        {
            return this.Load<JsonDocument>(virtualPath);
        }

        /// <summary>
        /// 按类型加载资源。路径与修改时间都相同时直接返回缓存实例。
        /// </summary>
        /// <typeparam name="TResource">资源类型。</typeparam>
        /// <param name="virtualPath">资源虚拟路径。</param>
        /// <returns>缓存或新加载的资源。</returns>
        /// <exception cref="ObjectDisposedException">管理器已释放时抛出。</exception>
        /// <exception cref="InvalidOperationException">类型没有注册加载器时抛出。</exception>
        /// <exception cref="FileNotFoundException">资源文件不存在时抛出。</exception>
        public TResource Load<TResource>(string virtualPath) where TResource : class
        {
            if (this.disposed)
            {
                throw new ObjectDisposedException(nameof(ResourceManager));
            }

            this.ProcessPendingInvalidations();

            Type resourceType = typeof(TResource);
            object? loaderObject;
            if (this.loaders.TryGetValue(resourceType, out loaderObject) == false || loaderObject == null)
            {
                throw new InvalidOperationException("资源类型没有注册加载器：" + resourceType.FullName);
            }

            IResourceLoader<TResource>? loader = loaderObject as IResourceLoader<TResource>;
            if (loader == null)
            {
                throw new InvalidOperationException("资源加载器类型不匹配：" + resourceType.FullName);
            }

            string fullPath = this.contentRoot.Resolve(virtualPath);
            FileInfo fileInfo = new FileInfo(fullPath);
            if (fileInfo.Exists == false)
            {
                TResource? fallback;
                if (this.TryGetFallback(virtualPath, out fallback) && fallback != null)
                {
                    return fallback;
                }

                throw new FileNotFoundException("资源文件不存在。", fullPath);
            }

            DateTime lastWriteTimeUtc = fileInfo.LastWriteTimeUtc;
            ResourceKey key = new ResourceKey(fullPath, resourceType);
            CacheEntry? existingEntry;
            if (this.entries.TryGetValue(key, out existingEntry) && existingEntry != null)
            {
                if (existingEntry.LastWriteTimeUtc == lastWriteTimeUtc)
                {
                    TResource? cached = existingEntry.Value as TResource;
                    if (cached != null)
                    {
                        return cached;
                    }
                }
            }

            TResource loaded = loader.Load(fullPath);
            if (loaded == null)
            {
                throw new InvalidOperationException("资源加载器返回了 null：" + resourceType.FullName);
            }

            if (existingEntry != null)
            {
                DisposeValue(existingEntry.Value);
            }

            this.entries[key] = new CacheEntry(lastWriteTimeUtc, loaded);
            return loaded;
        }

        /// <summary>
        /// 释放所有缓存资源并清空加载器注册。重复调用安全。
        /// </summary>
        public void Dispose()
        {
            if (this.disposed)
            {
                return;
            }

            this.disposed = true;
            this.DisableHotReloadCore();

            foreach (KeyValuePair<ResourceKey, CacheEntry> pair in this.entries)
            {
                DisposeValue(pair.Value.Value);
            }

            foreach (KeyValuePair<Type, object> pair in this.fallbacks)
            {
                DisposeValue(pair.Value);
            }

            this.entries.Clear();
            this.fallbacks.Clear();
            this.loaders.Clear();
        }

        /// <summary>停止并释放文件系统监视器。</summary>
        private void DisableHotReloadCore()
        {
            FileSystemWatcher? current = this.watcher;
            if (current == null)
            {
                this.hotReloadEnabled = false;
                return;
            }

            this.watcher = null;
            this.hotReloadEnabled = false;
            current.EnableRaisingEvents = false;
            current.Changed -= this.OnWatcherChanged;
            current.Created -= this.OnWatcherChanged;
            current.Deleted -= this.OnWatcherChanged;
            current.Renamed -= this.OnWatcherRenamed;
            current.Error -= this.OnWatcherError;
            current.Dispose();
        }

        /// <summary>文件变化时只排队路径，不在此线程释放资源。</summary>
        /// <param name="sender">事件源。</param>
        /// <param name="eventArgs">文件事件。</param>
        private void OnWatcherChanged(object sender, FileSystemEventArgs eventArgs)
        {
            this.QueueInvalidation(eventArgs.FullPath);
        }

        /// <summary>重命名时同时失效旧路径和新路径。</summary>
        /// <param name="sender">事件源。</param>
        /// <param name="eventArgs">重命名事件。</param>
        private void OnWatcherRenamed(object sender, RenamedEventArgs eventArgs)
        {
            this.QueueInvalidation(eventArgs.OldFullPath);
            this.QueueInvalidation(eventArgs.FullPath);
        }

        /// <summary>Watcher 缓冲溢出等错误发生时失效全部缓存。</summary>
        /// <param name="sender">事件源。</param>
        /// <param name="eventArgs">错误事件。</param>
        private void OnWatcherError(object sender, ErrorEventArgs eventArgs)
        {
            this.logger.LogWarning(eventArgs.GetException(), "文件监视器发生错误，将失效全部资源缓存。");
            lock (this.invalidationGate)
            {
                this.pendingInvalidations.Add(string.Empty);
            }
        }

        /// <summary>把规范化文件路径加入待失效集合。</summary>
        /// <param name="path">文件或目录路径。</param>
        private void QueueInvalidation(string path)
        {
            string fullPath = Path.GetFullPath(path);
            lock (this.invalidationGate)
            {
                this.pendingInvalidations.Add(fullPath);
            }
        }

        /// <summary>判断缓存路径是否命中待失效集合。</summary>
        /// <param name="cachedPath">缓存绝对路径。</param>
        /// <param name="invalidatedPaths">待失效路径。</param>
        /// <returns>需要失效时为 true。</returns>
        private bool IsInvalidated(string cachedPath, List<string> invalidatedPaths)
        {
            for (int index = 0; index < invalidatedPaths.Count; index++)
            {
                string invalidatedPath = invalidatedPaths[index];
                if (invalidatedPath.Length == 0)
                {
                    return true;
                }

                if (string.Equals(cachedPath, invalidatedPath, this.pathComparison))
                {
                    return true;
                }

                string directoryPrefix = invalidatedPath + Path.DirectorySeparatorChar;
                if (cachedPath.StartsWith(directoryPrefix, this.pathComparison))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// 尝试取得缺失资源的类型回退并记录警告。
        /// </summary>
        /// <typeparam name="TResource">资源类型。</typeparam>
        /// <param name="virtualPath">原请求虚拟路径。</param>
        /// <param name="fallback">取得的回退实例。</param>
        /// <returns>找到回退时为 true。</returns>
        private bool TryGetFallback<TResource>(string virtualPath, out TResource? fallback) where TResource : class
        {
            object? value;
            if (this.fallbacks.TryGetValue(typeof(TResource), out value) && value != null)
            {
                fallback = value as TResource;
                if (fallback != null)
                {
                    this.logger.LogWarning(
                        "资源缺失，返回类型 {ResourceType} 的占位资源：{VirtualPath}",
                        typeof(TResource).FullName,
                        virtualPath);
                    return true;
                }
            }

            fallback = null;
            return false;
        }

        /// <summary>
        /// 如果值是 <see cref="IDisposable"/>，释放它。
        /// </summary>
        /// <param name="value">缓存值。</param>
        private static void DisposeValue(object value)
        {
            IDisposable? disposable = value as IDisposable;
            if (disposable != null)
            {
                disposable.Dispose();
            }
        }

        /// <summary>缓存查找键：绝对路径 + 资源类型。</summary>
        private readonly struct ResourceKey : IEquatable<ResourceKey>
        {
            private readonly string fullPath;
            private readonly Type resourceType;

            /// <summary>创建缓存键。</summary>
            /// <param name="fullPath">绝对路径。</param>
            /// <param name="resourceType">资源类型。</param>
            public ResourceKey(string fullPath, Type resourceType)
            {
                this.fullPath = fullPath;
                this.resourceType = resourceType;
            }

            /// <summary>缓存文件的绝对路径。</summary>
            public string FullPath
            {
                get
                {
                    return this.fullPath;
                }
            }

            /// <summary>判断两个缓存键是否相同。</summary>
            /// <param name="other">另一个键。</param>
            /// <returns>路径与类型都相同时为 true。</returns>
            public bool Equals(ResourceKey other)
            {
                return string.Equals(this.fullPath, other.fullPath, StringComparison.Ordinal)
                    && this.resourceType == other.resourceType;
            }

            /// <summary>判断与任意对象是否相等。</summary>
            /// <param name="obj">待比较对象。</param>
            /// <returns>类型与内容都相同时为 true。</returns>
            public override bool Equals(object? obj)
            {
                if (obj == null)
                {
                    return false;
                }

                if (obj.GetType() != typeof(ResourceKey))
                {
                    return false;
                }

                ResourceKey other = (ResourceKey)obj;
                return this.Equals(other);
            }

            /// <summary>计算哈希值。</summary>
            /// <returns>哈希值。</returns>
            public override int GetHashCode()
            {
                return HashCode.Combine(this.fullPath, this.resourceType);
            }
        }

        /// <summary>缓存条目：修改时间与资源实例。</summary>
        private sealed class CacheEntry
        {
            private readonly DateTime lastWriteTimeUtc;
            private readonly object value;

            /// <summary>创建缓存条目。</summary>
            /// <param name="lastWriteTimeUtc">文件修改时间。</param>
            /// <param name="value">资源实例。</param>
            public CacheEntry(DateTime lastWriteTimeUtc, object value)
            {
                this.lastWriteTimeUtc = lastWriteTimeUtc;
                this.value = value;
            }

            /// <summary>文件修改时间。</summary>
            public DateTime LastWriteTimeUtc
            {
                get
                {
                    return this.lastWriteTimeUtc;
                }
            }

            /// <summary>资源实例。</summary>
            public object Value
            {
                get
                {
                    return this.value;
                }
            }
        }

        /// <summary>原始字节加载器。</summary>
        private sealed class ByteArrayResourceLoader : IResourceLoader<byte[]>
        {
            /// <summary>读取全部字节。</summary>
            /// <param name="fullPath">绝对文件路径。</param>
            /// <returns>文件内容。</returns>
            public byte[] Load(string fullPath)
            {
                return File.ReadAllBytes(fullPath);
            }
        }

        /// <summary>JSON 文档加载器。</summary>
        private sealed class JsonDocumentResourceLoader : IResourceLoader<JsonDocument>
        {
            /// <summary>解析 JSON 文档。</summary>
            /// <param name="fullPath">绝对文件路径。</param>
            /// <returns>JSON 文档。</returns>
            public JsonDocument Load(string fullPath)
            {
                using (FileStream stream = File.OpenRead(fullPath))
                {
                    return JsonDocument.Parse(stream);
                }
            }
        }
    }
}
