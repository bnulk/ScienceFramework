namespace ScienceFramework.Samples.ScienceAtlas
{
    /// <summary>属性面板与地图高亮当前指向的实体类型。</summary>
    internal enum AtlasSelectionKind
    {
        /// <summary>没有选择。</summary>
        None = 0,

        /// <summary>选择科学家或事件参与者。</summary>
        Person = 1,

        /// <summary>选择事件。</summary>
        Event = 2
    }
}
