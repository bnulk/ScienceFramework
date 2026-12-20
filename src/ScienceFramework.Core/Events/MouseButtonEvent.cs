using System.Numerics;

namespace ScienceFramework.Core.Events
{
    /// <summary>
    /// 鼠标按键状态变化。
    /// </summary>
    public readonly struct MouseButtonEvent
    {
        /// <summary>按键。</summary>
        public readonly MouseButton Button;

        /// <summary>true 表示按下，false 表示松开。</summary>
        public readonly bool IsDown;

        /// <summary>事件发生时的鼠标位置。</summary>
        public readonly Vector2 Position;

        /// <summary>
        /// 创建事件。
        /// </summary>
        /// <param name="button">按键。</param>
        /// <param name="isDown">按下或松开。</param>
        /// <param name="position">鼠标位置。</param>
        public MouseButtonEvent(MouseButton button, bool isDown, Vector2 position)
        {
            this.Button = button;
            this.IsDown = isDown;
            this.Position = position;
        }
    }
}