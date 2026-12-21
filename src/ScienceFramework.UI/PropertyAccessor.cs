using System;

namespace ScienceFramework.UI
{
    /// <summary>
    /// 属性值的显式读写访问器。
    /// <para>
    /// 属性面板只通过调用方提供的读取和写入委托工作，不检查类型、不读取特性，也不使用
    /// <c>System.Reflection</c>。因此裁剪（AOT）和 NativeAOT 场景不依赖运行时反射元数据。
    /// 委托应由应用显式指向业务字段或属性，而不是按名称动态绑定。
    /// </para>
    /// </summary>
    public sealed class PropertyAccessor
    {
        private readonly Func<string> getter;
        private readonly Action<string> setter;

        /// <summary>创建显式属性访问器。</summary>
        /// <param name="getter">读取当前值文本的委托，不能为 null。</param>
        /// <param name="setter">写回新值文本的委托，不能为 null。</param>
        /// <exception cref="ArgumentNullException">任一委托为 null 时抛出。</exception>
        public PropertyAccessor(Func<string> getter, Action<string> setter)
        {
            if (getter == null)
            {
                throw new ArgumentNullException(nameof(getter));
            }

            if (setter == null)
            {
                throw new ArgumentNullException(nameof(setter));
            }

            this.getter = getter;
            this.setter = setter;
        }

        /// <summary>读取当前值的文本表示。</summary>
        /// <returns>当前文本；读取委托返回 null 时按空串处理。</returns>
        public string GetText()
        {
            string value = this.getter();
            if (value == null)
            {
                return string.Empty;
            }

            return value;
        }

        /// <summary>写入新的值文本。</summary>
        /// <param name="value">新文本，不能为 null。</param>
        /// <exception cref="ArgumentNullException"><paramref name="value"/> 为 null 时抛出。</exception>
        public void SetText(string value)
        {
            if (value == null)
            {
                throw new ArgumentNullException(nameof(value));
            }

            this.setter(value);
        }
    }
}
