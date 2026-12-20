using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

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
        private readonly Dictionary<Type, object> loaders;
        private readonly Dictionary<ResourceKey, CacheEntry> entries;
        private bool disposed;

        /// <summary>
        /// 创建资源管理器并注册内置的字节与 JSON 加载器。
        /// </summary>
        /// <param name="contentRoot">内容根。</param>
        /// <exception cref="ArgumentNullException"><paramref name="contentRoot"/> 为 null 时抛出。</exception>
        public ResourceManager(ContentRoot contentRoot)
        {
            if (contentRoot == null)
            {
                throw new ArgumentNullException(nameof(contentRoot));
            }

            this.contentRoot = contentRoot;
            this.loaders = new Dictionary<Type, object>();
            this.entries = new Dictionary<ResourceKey, CacheEntry>();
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

            foreach (KeyValuePair<ResourceKey, CacheEntry> pair in this.entries)
            {
                DisposeValue(pair.Value.Value);
            }

            this.entries.Clear();
            this.loaders.Clear();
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
