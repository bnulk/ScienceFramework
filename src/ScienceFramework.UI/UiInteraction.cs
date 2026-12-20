using ScienceFramework.Core;

namespace ScienceFramework.UI
{
    /// <summary>
    /// 单个 UI 项在当前帧的交互状态快照。
    /// </summary>
    public readonly struct UiInteraction
    {
        /// <summary>稳定 UI id。</summary>
        public readonly ulong Id;

        /// <summary>屏幕逻辑像素边界。</summary>
        public readonly RectF Bounds;

        /// <summary>当前 z 值。</summary>
        public readonly float Z;

        /// <summary>鼠标当前是否悬停在该项上。</summary>
        public readonly bool IsHot;

        /// <summary>该项是否处于按下保持状态。</summary>
        public readonly bool IsActive;

        /// <summary>该项是否拥有键盘焦点。</summary>
        public readonly bool IsFocused;

        /// <summary>鼠标本帧是否在该项上按下。</summary>
        public readonly bool WasPressed;

        /// <summary>鼠标本帧是否释放了该项的 active 状态。</summary>
        public readonly bool WasReleased;

        /// <summary>本帧是否完成了按下并在该项上释放。</summary>
        public readonly bool WasClicked;

        /// <summary>拥有焦点时，本帧是否按下 Enter 或 Space。</summary>
        public readonly bool WasActivated;

        /// <summary>
        /// 创建交互快照。由 <see cref="UiContext"/> 使用。
        /// </summary>
        /// <param name="id">稳定 id。</param>
        /// <param name="bounds">边界。</param>
        /// <param name="z">z 值。</param>
        /// <param name="isHot">是否悬停。</param>
        /// <param name="isActive">是否 active。</param>
        /// <param name="isFocused">是否获得焦点。</param>
        /// <param name="wasPressed">是否刚按下。</param>
        /// <param name="wasReleased">是否刚释放。</param>
        /// <param name="wasClicked">是否完成点击。</param>
        /// <param name="wasActivated">是否通过键盘激活。</param>
        internal UiInteraction(
            ulong id,
            RectF bounds,
            float z,
            bool isHot,
            bool isActive,
            bool isFocused,
            bool wasPressed,
            bool wasReleased,
            bool wasClicked,
            bool wasActivated)
        {
            this.Id = id;
            this.Bounds = bounds;
            this.Z = z;
            this.IsHot = isHot;
            this.IsActive = isActive;
            this.IsFocused = isFocused;
            this.WasPressed = wasPressed;
            this.WasReleased = wasReleased;
            this.WasClicked = wasClicked;
            this.WasActivated = wasActivated;
        }
    }
}
