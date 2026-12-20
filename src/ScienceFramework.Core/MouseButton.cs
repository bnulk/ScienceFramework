namespace ScienceFramework.Core
{
    /// <summary>
    /// 鼠标按键。数值与 SDL 的按钮编号一致（1 为左键）。
    /// </summary>
    public enum MouseButton
    {
        /// <summary>左键。</summary>
        Left = 1,

        /// <summary>中键（滚轮按下）。</summary>
        Middle = 2,

        /// <summary>右键。</summary>
        Right = 3,

        /// <summary>侧键 1。</summary>
        X1 = 4,

        /// <summary>侧键 2。</summary>
        X2 = 5
    }
}