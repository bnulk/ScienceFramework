namespace ScienceFramework.Core
{
    /// <summary>
    /// 平台窗口抽象：应用通过它查询尺寸、缩放、全屏与关闭状态，并修改窗口级属性。
    /// <para>
    /// 只有平台层负责实现（M1 为 SDL）。应用不接触任何平台句柄，
    /// 因此切换后端时这层接口保持不变。
    /// </para>
    /// <para>
    /// 尺寸有两套单位：逻辑像素（与界面布局一致，受系统缩放影响）与
    /// 物理像素（帧缓冲真实大小）。两者的比值即 DPI 缩放。
    /// </para>
    /// </summary>
    public interface IWindow
    {
        /// <summary>当前窗口标题（不含框架附加的帧率信息）。</summary>
        string Title { get; }

        /// <summary>客户区宽度，单位为逻辑像素。</summary>
        int Width { get; }

        /// <summary>客户区高度，单位为逻辑像素。</summary>
        int Height { get; }

        /// <summary>帧缓冲宽度，单位为物理像素。</summary>
        int PixelWidth { get; }

        /// <summary>帧缓冲高度，单位为物理像素。</summary>
        int PixelHeight { get; }

        /// <summary>
        /// DPI 缩放比例，例如 1.25 表示系统缩放 125%。
        /// 渲染层用它把逻辑尺寸换算为物理尺寸。
        /// </summary>
        float DpiScale { get; }

        /// <summary>窗口是否允许用户缩放。</summary>
        bool IsResizable { get; }

        /// <summary>窗口当前是否处于全屏状态。</summary>
        bool IsFullscreen { get; }

        /// <summary>
        /// 用户是否已请求关闭窗口（点关闭按钮或按 ESC）。
        /// 宿主每帧读取该值决定是否结束主循环。
        /// </summary>
        bool IsCloseRequested { get; }

        /// <summary>
        /// 设置窗口标题。
        /// </summary>
        /// <param name="title">新标题，不能为空。</param>
        void SetTitle(string title);

        /// <summary>
        /// 切换窗口的全屏状态。重复设置同一状态必须保持幂等。
        /// </summary>
        /// <param name="fullscreen">true 表示进入全屏，false 表示退出全屏。</param>
        void SetFullscreen(bool fullscreen);
    }
}
