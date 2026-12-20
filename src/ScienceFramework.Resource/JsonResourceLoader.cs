using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

namespace ScienceFramework.Resource
{
    /// <summary>
    /// 基于 System.Text.Json source generator 元数据的强类型 JSON 加载器。
    /// <para>
    /// 构造函数要求传入 <see cref="JsonTypeInfo{T}"/>，因此不会在运行时通过反射
    /// 推导序列化元数据，适用于 Native AOT。典型用法：
    /// <c>new JsonResourceLoader&lt;MyConfig&gt;(MyJsonContext.Default.MyConfig)</c>。
    /// </para>
    /// </summary>
    /// <typeparam name="T">JSON 目标类型。</typeparam>
    public sealed class JsonResourceLoader<T> : IResourceLoader<T> where T : class
    {
        private readonly JsonTypeInfo<T> typeInfo;

        /// <summary>
        /// 创建强类型 JSON 加载器。
        /// </summary>
        /// <param name="typeInfo">source generator 生成的类型元数据。</param>
        /// <exception cref="ArgumentNullException"><paramref name="typeInfo"/> 为 null 时抛出。</exception>
        public JsonResourceLoader(JsonTypeInfo<T> typeInfo)
        {
            if (typeInfo == null)
            {
                throw new ArgumentNullException(nameof(typeInfo));
            }

            this.typeInfo = typeInfo;
        }

        /// <summary>
        /// 从文件反序列化强类型 JSON 对象。
        /// </summary>
        /// <param name="fullPath">绝对文件路径。</param>
        /// <returns>反序列化结果。</returns>
        /// <exception cref="InvalidDataException">JSON 内容反序列化为 null 时抛出。</exception>
        /// <exception cref="JsonException">JSON 内容非法时抛出。</exception>
        public T Load(string fullPath)
        {
            using (FileStream stream = File.OpenRead(fullPath))
            {
                T? value = JsonSerializer.Deserialize(stream, this.typeInfo);
                if (value == null)
                {
                    throw new InvalidDataException("JSON 内容为空或反序列化结果为 null：" + fullPath);
                }

                return value;
            }
        }
    }
}
