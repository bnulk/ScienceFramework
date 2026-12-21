namespace ScienceFramework.Plotting
{
    /// <summary>刷选矩形上被命中的部分。</summary>
    public enum TimelineBrushPart
    {
        /// <summary>没有命中。</summary>
        None,

        /// <summary>命中左边界手柄。</summary>
        Start,

        /// <summary>命中右边界手柄。</summary>
        End,

        /// <summary>命中刷选主体。</summary>
        Body
    }
}