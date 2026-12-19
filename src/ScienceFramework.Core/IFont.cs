using System.Numerics;

namespace ScienceFramework.Core
{
    /// <summary>
    /// 字体：负责文字度量与纹理生成。
    /// <para>
    /// 度量与排版使用**逻辑像素**；纹理按逻辑尺寸乘以 <see cref="PixelScale"/> 生成，
    /// 因此高 DPI 下文字依然清晰。纹理内容为白色，绘制时通过染色得到目标颜色，
    /// 这样同一段文字只需要缓存一份。
    /// </para>
    /// </summary>
    public interface IFont
    {
        /// <summary>逻辑字号（像素）。</summary>
        float LogicalSize { get; }

        /// <summary>逻辑像素到纹理像素的缩放系数（通常等于窗口 DPI 缩放）。</summary>
        float PixelScale { get; }

        /// <summary>
        /// 测量文本的排版尺寸（逻辑像素）。
        /// </summary>
        /// <param name="text">待测量文本；空字符串返回零尺寸。</param>
        /// <returns>宽高（逻辑像素）。</returns>
        Vector2 MeasureText(string text);

        /// <summary>
        /// 取得文本纹理（白色字形）。实现应缓存结果，相同文本不重复渲染。
        /// </summary>
        /// <param name="text">非空文本。</param>
        /// <returns>纹理句柄。</returns>
        ITexture GetTexture(string text);
    }
}