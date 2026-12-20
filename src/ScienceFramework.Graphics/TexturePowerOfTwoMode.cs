namespace ScienceFramework.Graphics
{
    /// <summary>
    /// 纹理加载时对非 POT 图像采取的处理方式。
    /// </summary>
    public enum TexturePowerOfTwoMode
    {
        /// <summary>保持原始尺寸。</summary>
        None = 0,

        /// <summary>用最近邻缩放扩展到下一个 POT 尺寸，保持整张图像内容。</summary>
        Scale = 1
    }
}
