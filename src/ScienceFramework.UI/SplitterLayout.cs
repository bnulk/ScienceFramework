using ScienceFramework.Core;

namespace ScienceFramework.UI
{
    /// <summary>一次分隔布局计算得到的两个面板与分隔条矩形。</summary>
    public readonly struct SplitterLayout
    {
        /// <summary>第一个面板。</summary>
        public readonly RectF FirstPane;

        /// <summary>第二个面板。</summary>
        public readonly RectF SecondPane;

        /// <summary>可交互分隔条。</summary>
        public readonly RectF Divider;

        /// <summary>创建分隔布局结果。</summary>
        /// <param name="firstPane">第一个面板。</param>
        /// <param name="secondPane">第二个面板。</param>
        /// <param name="divider">分隔条。</param>
        public SplitterLayout(RectF firstPane, RectF secondPane, RectF divider)
        {
            this.FirstPane = firstPane;
            this.SecondPane = secondPane;
            this.Divider = divider;
        }
    }
}
