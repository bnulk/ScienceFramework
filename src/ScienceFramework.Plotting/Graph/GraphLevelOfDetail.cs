namespace ScienceFramework.Plotting
{
    /// <summary>大图渲染细节级别。</summary>
    public enum GraphLevelOfDetail
    {
        /// <summary>全部节点、边和允许数量的标签。</summary>
        Full = 0,

        /// <summary>全部节点和抽样边，但不绘制标签。</summary>
        Reduced = 1,

        /// <summary>按屏幕网格聚合格子，显著减少绘制图元。</summary>
        Aggregated = 2
    }
}
