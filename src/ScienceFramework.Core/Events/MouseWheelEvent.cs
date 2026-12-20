using System.Numerics;

namespace ScienceFramework.Core.Events
{
    /// <summary>
    /// 滚轮滚动。
    /// </summary>
    public readonly struct MouseWheelEvent
    {
        /// <summary>滚动量，向上为正。</summary>
        public readonly float Wheel;

        /// <summary>滚动时的鼠标位置。</summary>
        public readonly Vector2 MousePosition;

        /// <summary>
        /// 创建事件。
        /// </summary>
        /// <param name="wheel">滚动量。</param>
        /// <param name="mousePosition">鼠标位置。</param>
        public MouseWheelEvent(float wheel, Vector2 mousePosition)
        {
            this.Wheel = wheel;
            this.MousePosition = mousePosition;
        }
    }
}