using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;

namespace ScienceFramework.Data.Entities
{
    /// <summary>
    /// 无反射的类型化属性袋。
    /// <para>
    /// 每个键在第一次写入时绑定到精确的 .NET 类型；之后用不同类型读写同一键会立即失败。
    /// 值是普通 CLR 对象，不进行对象成员扫描、特性读取或动态代码生成，因此兼容裁剪与
    /// NativeAOT。持久化时由应用显式决定每种类型的序列化方式。
    /// </para>
    /// <para>本类不是线程安全的，只应在所属 Entity 的使用线程访问。</para>
    /// </summary>
    public sealed class EntityPropertyBag
    {
        private readonly Dictionary<string, Entry> entries;

        /// <summary>创建空属性袋。</summary>
        public EntityPropertyBag()
        {
            this.entries = new Dictionary<string, Entry>(StringComparer.Ordinal);
        }

        /// <summary>当前属性数量。</summary>
        public int Count
        {
            get
            {
                return this.entries.Count;
            }
        }

        /// <summary>当前全部稳定键名。</summary>
        public IReadOnlyCollection<string> Keys
        {
            get
            {
                return this.entries.Keys;
            }
        }

        /// <summary>判断属性键是否存在。</summary>
        /// <param name="name">稳定键名。</param>
        /// <returns>存在时为 true。</returns>
        /// <exception cref="ArgumentException"><paramref name="name"/> 为空时抛出。</exception>
        public bool Contains(string name)
        {
            ValidateName(name);
            return this.entries.ContainsKey(name);
        }

        /// <summary>写入一个类型化属性值；相同值不会产生变化。</summary>
        /// <typeparam name="T">值的精确类型。</typeparam>
        /// <param name="key">类型化属性键。</param>
        /// <param name="value">非 null 属性值。</param>
        /// <returns>值实际发生变化时为 true。</returns>
        /// <exception cref="ArgumentNullException"><paramref name="key"/> 或 <paramref name="value"/> 为 null 时抛出。</exception>
        /// <exception cref="InvalidOperationException">同一键名已绑定到其他类型时抛出。</exception>
        public bool Set<T>(EntityPropertyKey<T> key, T value)
        {
            if (key == null)
            {
                throw new ArgumentNullException(nameof(key));
            }

            object? boxedValue = value;
            if (boxedValue == null)
            {
                throw new ArgumentNullException(nameof(value), "属性值不能为 null。");
            }

            Type valueType = typeof(T);
            Entry? existing;
            if (this.entries.TryGetValue(key.Name, out existing))
            {
                if (existing.ValueType != valueType)
                {
                    throw CreateTypeMismatchException(key.Name, existing.ValueType, valueType);
                }

                T existingValue = (T)existing.Value;
                if (EqualityComparer<T>.Default.Equals(existingValue, value))
                {
                    return false;
                }

                this.entries[key.Name] = new Entry(valueType, boxedValue);
                return true;
            }

            this.entries.Add(key.Name, new Entry(valueType, boxedValue));
            return true;
        }

        /// <summary>尝试读取类型化属性值。</summary>
        /// <typeparam name="T">请求的精确类型。</typeparam>
        /// <param name="key">类型化属性键。</param>
        /// <param name="value">找到时写入属性值，否则写入默认值。</param>
        /// <returns>属性键存在时为 true。</returns>
        /// <exception cref="ArgumentNullException"><paramref name="key"/> 为 null 时抛出。</exception>
        /// <exception cref="InvalidOperationException">键的实际类型与 <typeparamref name="T"/> 不一致时抛出。</exception>
        public bool TryGet<T>(EntityPropertyKey<T> key, [NotNullWhen(true)] out T? value)
        {
            if (key == null)
            {
                throw new ArgumentNullException(nameof(key));
            }

            Entry? entry;
            if (this.entries.TryGetValue(key.Name, out entry) == false)
            {
                value = default(T);
                return false;
            }

            if (entry.ValueType != typeof(T))
            {
                throw CreateTypeMismatchException(key.Name, entry.ValueType, typeof(T));
            }

            value = (T)entry.Value;
            return true;
        }

        /// <summary>读取类型化属性值。</summary>
        /// <typeparam name="T">请求的精确类型。</typeparam>
        /// <param name="key">类型化属性键。</param>
        /// <returns>属性值。</returns>
        /// <exception cref="ArgumentNullException"><paramref name="key"/> 为 null 时抛出。</exception>
        /// <exception cref="KeyNotFoundException">属性键不存在时抛出。</exception>
        /// <exception cref="InvalidOperationException">键的实际类型与 <typeparamref name="T"/> 不一致时抛出。</exception>
        public T Get<T>(EntityPropertyKey<T> key)
        {
            T? value;
            if (this.TryGet(key, out value) == false)
            {
                throw new KeyNotFoundException("属性键不存在：" + key.Name);
            }

            return value;
        }

        /// <summary>移除类型化属性值。</summary>
        /// <typeparam name="T">属性的精确类型。</typeparam>
        /// <param name="key">类型化属性键。</param>
        /// <returns>属性实际被移除时为 true。</returns>
        /// <exception cref="ArgumentNullException"><paramref name="key"/> 为 null 时抛出。</exception>
        /// <exception cref="InvalidOperationException">键的实际类型与 <typeparamref name="T"/> 不一致时抛出。</exception>
        public bool Remove<T>(EntityPropertyKey<T> key)
        {
            if (key == null)
            {
                throw new ArgumentNullException(nameof(key));
            }

            Entry? entry;
            if (this.entries.TryGetValue(key.Name, out entry) == false)
            {
                return false;
            }

            if (entry.ValueType != typeof(T))
            {
                throw CreateTypeMismatchException(key.Name, entry.ValueType, typeof(T));
            }

            return this.entries.Remove(key.Name);
        }

        /// <summary>清空全部属性。</summary>
        /// <returns>至少移除一个属性时为 true。</returns>
        public bool Clear()
        {
            if (this.entries.Count == 0)
            {
                return false;
            }

            this.entries.Clear();
            return true;
        }

        /// <summary>验证非空键名。</summary>
        private static void ValidateName(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("属性键名不能为空。", nameof(name));
            }
        }

        /// <summary>创建统一的类型不匹配异常。</summary>
        private static InvalidOperationException CreateTypeMismatchException(string name, Type actualType, Type requestedType)
        {
            return new InvalidOperationException(
                "属性键 '" + name + "' 已绑定到类型 " + actualType.FullName +
                "，不能按类型 " + requestedType.FullName + " 访问。");
        }

        /// <summary>属性袋内部条目：精确类型和非 null 值。</summary>
        private sealed class Entry
        {
            private readonly Type valueType;
            private readonly object value;

            /// <summary>创建条目。</summary>
            /// <param name="valueType">精确值类型。</param>
            /// <param name="value">非 null 值。</param>
            public Entry(Type valueType, object value)
            {
                this.valueType = valueType;
                this.value = value;
            }

            /// <summary>精确值类型。</summary>
            public Type ValueType
            {
                get
                {
                    return this.valueType;
                }
            }

            /// <summary>非 null 值。</summary>
            public object Value
            {
                get
                {
                    return this.value;
                }
            }
        }
    }
}
