using System.Numerics;

namespace ScienceFramework.Core.Events
{
    /// <summary>
    /// 鼠标移动。
    /// </summary>
    public readonly struct MouseMovedEvent
    {
        /// <summary>当前位置（逻辑像素）。</summary>
        public readonly Vector2 Position;

        /// <summary>本次事件的位移。</summary>
        public readonly Vector2 Delta;

        /// <summary>
        /// 创建事件。
        /// </summary>
        /// <param name="position">当前位置。</param>
        /// <param name="delta">本次位移。</param>
        public MouseMovedEvent(Vector2 position, Vector2 delta)
        {
            this.Position = position;
            this.Delta = delta;
        }
    }
}