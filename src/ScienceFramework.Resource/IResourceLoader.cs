namespace ScienceFramework.Resource
{
    /// <summary>
    /// 单一类型资源的加载器。实现只负责把文件转换成目标类型，缓存由
    /// <see cref="ResourceManager"/> 统一管理。
    /// </summary>
    /// <typeparam name="TResource">资源类型。</typeparam>
    public interface IResourceLoader<TResource> where TResource : class
    {
        /// <summary>
        /// 加载资源文件。
        /// </summary>
        /// <param name="fullPath">已经过内容根校验的绝对文件路径。</param>
        /// <returns>加载完成的资源。</returns>
        TResource Load(string fullPath);
    }
}
