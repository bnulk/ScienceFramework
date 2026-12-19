using System.Drawing;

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
        /// 提交本帧，把结果显示到窗口。由宿主在帧末调用。
        /// </summary>
        void EndFrame();
    }
}