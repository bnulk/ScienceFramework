using System.Numerics;

namespace ScienceFramework.Core
{
    /// <summary>
    /// 一个三角形顶点：位置、颜色与纹理坐标。
    /// <para>
    /// 位置使用物理像素坐标（帧缓冲空间）。纹理坐标的约定在 M2 的纹理里程碑中确定，
    /// 当前统一填 <see cref="Vector2.Zero"/>。
    /// </para>
    /// <para>
    /// 这是纯数据值类型：不包含任何平台类型，渲染后端负责把它转换成自己的顶点格式。
    /// </para>
    /// </summary>
    public readonly struct Vertex
    {
        /// <summary>位置（物理像素）。</summary>
        public readonly Vector2 Position;

        /// <summary>顶点颜色，支持逐顶点插值。</summary>
        public readonly Color Color;

        /// <summary>纹理坐标。</summary>
        public readonly Vector2 TextureCoordinate;

        /// <summary>
        /// 构造顶点。
        /// </summary>
        /// <param name="position">位置（物理像素）。</param>
        /// <param name="color">颜色。</param>
        /// <param name="textureCoordinate">纹理坐标。</param>
        public Vertex(Vector2 position, Color color, Vector2 textureCoordinate)
        {
            this.Position = position;
            this.Color = color;
            this.TextureCoordinate = textureCoordinate;
        }

        /// <summary>
        /// 用纯色顶点构造（纹理坐标为零）。
        /// </summary>
        /// <param name="position">位置（物理像素）。</param>
        /// <param name="color">颜色。</param>
        /// <returns>顶点。</returns>
        public static Vertex Create(Vector2 position, Color color)
        {
            return new Vertex(position, color, Vector2.Zero);
        }
    }
}