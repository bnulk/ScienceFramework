namespace ScienceFramework.Data.Store
{
    /// <summary>EntityStore 变更类别。</summary>
    public enum EntityStoreChangeKind
    {
        /// <summary>新增一个实体。</summary>
        Added = 0,

        /// <summary>实体内容或索引信息已刷新。</summary>
        Updated = 1,

        /// <summary>移除一个实体。</summary>
        Removed = 2,

        /// <summary>批量导入完成。</summary>
        BatchImported = 3,

        /// <summary>清空整个存储。</summary>
        Cleared = 4
    }
}
