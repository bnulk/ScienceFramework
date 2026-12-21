namespace ScienceFramework.Plotting
{
    /// <summary>坐标轴值到屏幕位置的变换类型。</summary>
    public enum PlotScale
    {
        /// <summary>线性刻度。</summary>
        Linear = 0,

        /// <summary>以 10 为底的对数刻度，只接受正值。</summary>
        Logarithmic = 1
    }
}
