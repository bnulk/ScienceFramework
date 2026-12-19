namespace ScienceFramework.Core
{
    /// <summary>
    /// 纹理句柄：只读的像素位图，由渲染后端创建与释放。
    /// <para>
    /// 上层只关心尺寸；具体存储（GPU 纹理、CPU 位图）由平台实现决定。
    /// </para>
    /// </summary>
    public interface ITexture
    {
        /// <summary>像素宽度。</summary>
        int PixelWidth { get; }

        /// <summary>像素高度。</summary>
        int PixelHeight { get; }
    }
}