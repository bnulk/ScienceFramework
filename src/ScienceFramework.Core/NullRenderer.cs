using System;

namespace ScienceFramework.Core
{
    /// <summary>
    /// 不做任何实际绘制的渲染器，供无窗口宿主与测试使用。
    /// <para>
    /// 有了它，应用代码不必到处判断"有没有渲染器"：
    /// 无窗口运行时调用 <see cref="Clear"/> 只会被静默忽略。
    /// </para>
    /// </summary>
    public sealed class NullRenderer : IRenderer
    {
        /// <summary>帧缓冲宽度；无窗口时为 0。</summary>
        public int PixelWidth
        {
            get
            {
                return 0;
            }
        }

        /// <summary>帧缓冲高度；无窗口时为 0。</summary>
        public int PixelHeight
        {
            get
            {
                return 0;
            }
        }

        /// <summary>空渲染器没有垂直同步，恒为 false。</summary>
        public bool IsVSyncEnabled
        {
            get
            {
                return false;
            }
        }

        /// <summary>空操作。</summary>
        public void BeginFrame()
        {
        }

        /// <summary>空操作。</summary>
        /// <param name="color">被忽略的颜色。</param>
        public void Clear(Color color)
        {
        }

        /// <summary>空操作。</summary>
        /// <param name="vertices">被忽略的顶点。</param>
        /// <param name="indices">被忽略的索引。</param>
        public void DrawTriangles(ReadOnlySpan<Vertex> vertices, ReadOnlySpan<int> indices)
        {
        }

        /// <summary>空操作。</summary>
        /// <summary>空操作。</summary>
        /// <param name="texture">被忽略的纹理。</param>
        /// <param name="destination">被忽略的目标矩形。</param>
        /// <param name="source">被忽略的源矩形。</param>
        /// <param name="tint">被忽略的染色。</param>
        public void DrawTexture(ITexture texture, RectF? source, RectF destination, Color tint)
        {
        }

        /// <param name="rectangle">被忽略的裁剪矩形。</param>
        public void SetClipRectangle(RectF? rectangle)
        {
        }

        /// <summary>空操作。</summary>
        public void EndFrame()
        {
        }
    }
}
