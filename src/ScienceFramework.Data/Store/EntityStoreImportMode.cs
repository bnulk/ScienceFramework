namespace ScienceFramework.Data.Store
{
    /// <summary>批量导入遇到既有 Id 时的处理策略。</summary>
    public enum EntityStoreImportMode
    {
        /// <summary>存在相同 Id 时拒绝整个批次。</summary>
        RejectExisting = 0,

        /// <summary>用导入项替换既有实体。</summary>
        ReplaceExisting = 1
    }
}
