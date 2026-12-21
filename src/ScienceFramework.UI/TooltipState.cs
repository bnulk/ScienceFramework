using System;

namespace ScienceFramework.UI
{
    /// <summary>单个提示目标的悬停累计时间与显示状态。</summary>
    public sealed class TooltipState
    {
        private float elapsedSeconds;
        private bool visible;

        /// <summary>创建未显示的提示状态。</summary>
        public TooltipState()
        {
            this.elapsedSeconds = 0.0f;
            this.visible = false;
        }

        /// <summary>是否已达到延迟并显示。</summary>
        public bool Visible
        {
            get
            {
                return this.visible;
            }
        }

        /// <summary>当前连续悬停累计秒数。</summary>
        public float ElapsedSeconds
        {
            get
            {
                return this.elapsedSeconds;
            }
        }

        /// <summary>更新悬停计时。</summary>
        /// <param name="hovered">目标本帧是否被鼠标悬停。</param>
        /// <param name="deltaSeconds">本帧经过的秒数。</param>
        /// <param name="delaySeconds">显示前需要连续悬停的秒数。</param>
        /// <returns>更新后是否显示。</returns>
        /// <exception cref="ArgumentOutOfRangeException">时间参数非法时抛出。</exception>
        public bool Update(bool hovered, float deltaSeconds, float delaySeconds)
        {
            if (float.IsFinite(deltaSeconds) == false || deltaSeconds < 0.0f)
            {
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds), deltaSeconds, "帧间隔必须是非负有限值。");
            }

            if (float.IsFinite(delaySeconds) == false || delaySeconds < 0.0f)
            {
                throw new ArgumentOutOfRangeException(nameof(delaySeconds), delaySeconds, "提示延迟必须是非负有限值。");
            }

            if (hovered == false)
            {
                this.elapsedSeconds = 0.0f;
                this.visible = false;
                return false;
            }

            this.elapsedSeconds = this.elapsedSeconds + deltaSeconds;
            this.visible = this.elapsedSeconds >= delaySeconds;
            return this.visible;
        }
    }
}
