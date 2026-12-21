namespace ScienceFramework.UI
{
    /// <summary>属性面板支持的编辑器种类。</summary>
    public enum PropertyEditorKind
    {
        /// <summary>单行文本编辑器。</summary>
        Text = 0,

        /// <summary>布尔开关编辑器。</summary>
        Boolean = 1,

        /// <summary>有界浮点数滑块编辑器。</summary>
        Number = 2,

        /// <summary>固定选项选择编辑器。</summary>
        Choice = 3
    }
}
