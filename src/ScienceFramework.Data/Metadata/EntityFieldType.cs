namespace ScienceFramework.Data.Metadata
{
    /// <summary>
    /// 实体字段的规范值类型。
    /// <para>
    /// 该枚举属于 Data 层，不引用 UI 编辑器类型或 JSON 类型。PropertyPanel 适配器与
    /// JSON 校验器各自把它映射到本层所需的概念，从而避免 Data 反向依赖 UI。
    /// </para>
    /// </summary>
    public enum EntityFieldType
    {
        /// <summary>字符串。</summary>
        String = 0,

        /// <summary>64 位有符号整数。</summary>
        Integer = 1,

        /// <summary>双精度浮点数。</summary>
        Number = 2,

        /// <summary>布尔值。</summary>
        Boolean = 3,

        /// <summary>带时区偏移的时间值，持久化建议使用 ISO 8601。</summary>
        DateTime = 4,

        /// <summary>字符串列表。</summary>
        StringList = 5
    }
}
