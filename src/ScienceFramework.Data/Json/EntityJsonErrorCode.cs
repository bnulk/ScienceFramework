namespace ScienceFramework.Data.Json
{
    /// <summary>实体 JSON 解析与校验错误类别。</summary>
    public enum EntityJsonErrorCode
    {
        /// <summary>输入不是合法 JSON。</summary>
        InvalidJson = 0,

        /// <summary>文档结构缺少必需成员或成员类型错误。</summary>
        InvalidDocument = 1,

        /// <summary>schemaVersion 高于当前支持版本。</summary>
        UnsupportedSchemaVersion = 2,

        /// <summary>缺少从旧版本到当前版本的迁移函数。</summary>
        MissingMigration = 3,

        /// <summary>typeId 未在注册表中注册。</summary>
        UnknownEntityType = 4,

        /// <summary>字段未在当前 EntityType 中定义。</summary>
        UnknownField = 5,

        /// <summary>同一字段名出现多次。</summary>
        DuplicateField = 6,

        /// <summary>JSON 值类型与 EntityFieldType 不一致。</summary>
        TypeMismatch = 7,

        /// <summary>数值超出字段范围。</summary>
        RangeViolation = 8,

        /// <summary>标签重复。</summary>
        DuplicateTag = 9,

        /// <summary>Entity 构造或基础字段校验失败。</summary>
        InvalidEntity = 10,

        /// <summary>字符串列表包含 null 元素。</summary>
        InvalidStringList = 11
    }
}
