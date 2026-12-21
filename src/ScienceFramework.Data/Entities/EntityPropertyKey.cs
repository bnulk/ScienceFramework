using System;

namespace ScienceFramework.Data.Entities
{
    /// <summary>
    /// 类型化属性键。键名用于稳定存储，泛型参数用于编译期和运行期类型校验。
    /// <para>
    /// 应用应把键定义为长期稳定的常量或静态字段，例如命名空间形式的
    /// <c>project.entity.birth-year</c>。同一键名不得被不同类型重复定义。
    /// </para>
    /// </summary>
    /// <typeparam name="T">属性值的精确类型。</typeparam>
    public sealed class EntityPropertyKey<T>
    {
        private readonly string name;

        /// <summary>创建类型化属性键。</summary>
        /// <param name="name">稳定键名，不能为空。</param>
        /// <exception cref="ArgumentException"><paramref name="name"/> 为空时抛出。</exception>
        public EntityPropertyKey(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("属性键名不能为空。", nameof(name));
            }

            this.name = name;
        }

        /// <summary>稳定键名。</summary>
        public string Name
        {
            get
            {
                return this.name;
            }
        }

        /// <summary>返回键名，便于日志与调试。</summary>
        /// <returns>稳定键名。</returns>
        public override string ToString()
        {
            return this.name;
        }
    }
}
