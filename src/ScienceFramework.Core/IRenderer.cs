using System;

namespace ScienceFramework.Core
{
    /// <summary>
    /// 帧级渲染接口：开始一帧、清屏、提交本帧。
    /// <para>
    /// 这里只包含"呈现一帧"所需的动作。具体绘图（线、矩形、文字）
    /// 由后续里程碑的 Canvas 建立在这些动作之上，因此接口保持窄小。
    /// </para>
    /// <para>
    /// 调用顺序约定：应用在 <c>OnRender</c> 中调用 <see cref="BeginFrame"/> 与
    /// <see cref="Clear"/>；宿主在帧末调用 <see cref="EndFrame"/> 提交。
    /// </para>
    /// </summary>
    public interface IRenderer
    {
        /// <summary>帧缓冲宽度（物理像素）。</summary>
        int PixelWidth { get; }

        /// <summary>帧缓冲高度（物理像素）。</summary>
        int PixelHeight { get; }

        /// <summary>垂直同步是否已成功启用。</summary>
        bool IsVSyncEnabled { get; }

        /// <summary>
        /// 开始一帧，重置每帧状态。应当在一帧的所有绘制调用之前调用。
        /// </summary>
        void BeginFrame();

        /// <summary>
        /// 用指定颜色清空当前帧。
        /// </summary>
        /// <param name="color">背景颜色。</param>
        void Clear(Color color);

        /// <summary>
        /// 提交一组三角形。
        /// <para>
        /// 顶点与索引都是瞬时数据：实现既可以立即绘制，也可以攒批后统一提交。
        /// 上层不需要关心批次边界。
        /// </para>
        /// </summary>
        /// <param name="vertices">顶点数据。</param>
        /// <param name="indices">索引，每三个一组构成一个三角形。</param>
        void DrawTriangles(ReadOnlySpan<Vertex> vertices, ReadOnlySpan<int> indices);

        /// <summary>
        /// 设置裁剪矩形（屏幕逻辑像素）；传 null 表示取消裁剪。
        /// <para>
        /// 裁剪属于渲染器的全局状态：实现应在切换裁剪前先提交已攒的图元，
        /// 保证批次边界与绘制顺序一致。
        /// </para>
        /// </summary>
        /// <param name="rectangle">裁剪矩形，或 null。</param>
        void SetClipRectangle(RectF? rectangle);

        /// <summary>
        /// 把纹理绘制到目标矩形。纹理由平台后端创建（文字、图片等）。
        /// </summary>
        /// <param name="texture">纹理句柄。</param>
        /// <param name="source">源矩形（纹理像素）；null 表示整张纹理。</param>
        /// <param name="destination">目标矩形（屏幕逻辑像素）。</param>
        /// <param name="tint">染色；白色表示原样绘制。</param>
        void DrawTexture(ITexture texture, RectF? source, RectF destination, Color tint);

        /// <summary>
        /// 提交本帧，把结果显示到窗口。由宿主在帧末调用。
        /// </summary>
        void EndFrame();
    }
}
