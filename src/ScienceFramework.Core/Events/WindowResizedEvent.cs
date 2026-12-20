namespace ScienceFramework.Core.Events
{
    /// <summary>
    /// 窗口尺寸变化。
    /// </summary>
    public readonly struct WindowResizedEvent
    {
        /// <summary>新的逻辑宽度。</summary>
        public readonly int Width;

        /// <summary>新的逻辑高度。</summary>
        public readonly int Height;

        /// <summary>
        /// 创建事件。
        /// </summary>
        /// <param name="width">逻辑宽度。</param>
        /// <param name="height">逻辑高度。</param>
        public WindowResizedEvent(int width, int height)
        {
            this.Width = width;
            this.Height = height;
        }
    }
}