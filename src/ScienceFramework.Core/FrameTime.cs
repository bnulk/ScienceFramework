namespace ScienceFramework.Core
{
    /// <summary>
    /// 一帧的时间信息：只描述"用户运行了多久"。
    /// <para>
    /// 该类型只描述运行时长，不承载任何其他时间语义；
    /// 需要其他时间概念的系统应在自己的层内定义。
    /// </para>
    /// <para>
    /// 这是值类型，随方法参数传递：图层、控件与测试只依赖这一个值，
    /// 不需要持有应用实例，因此可以单独测试，也可以在无主循环的离屏导出中直接构造。
    /// </para>
    /// </summary>
    public readonly struct FrameTime
    {
        /// <summary>
        /// 本次更新或绘制所对应的时间增量（秒）。
        /// <para>
        /// 可变步长时为真实帧间隔；固定步长时，<c>OnUpdate</c> 收到的是固定步长本身，
        /// 而 <c>OnRender</c> 收到的仍是真实帧间隔。
        /// </para>
        /// </summary>
        public readonly double DeltaSeconds;

        /// <summary>
        /// 主循环启动到当前帧的累计秒数，单调递增。
        /// <para>
        /// 固定步长模式下同一帧内可能发生多次更新，这些更新共享同一个累计值；
        /// 需要逐次累加时间请使用 <see cref="DeltaSeconds"/>。
        /// </para>
        /// </summary>
        public readonly double TotalSeconds;

        /// <summary>帧序号，从 0 开始，每呈现一帧加一。</summary>
        public readonly long FrameIndex;

        /// <summary>平滑后的帧率（帧/秒）。启动第一帧时直接取瞬时值，之后按时间常数平滑。</summary>
        public readonly double FramesPerSecond;

        /// <summary>
        /// 构造一帧的时间信息。
        /// </summary>
        /// <param name="deltaSeconds">时间增量（秒）。</param>
        /// <param name="totalSeconds">累计秒数。</param>
        /// <param name="frameIndex">帧序号，从 0 开始。</param>
        /// <param name="framesPerSecond">平滑后的帧率。</param>
        public FrameTime(double deltaSeconds, double totalSeconds, long frameIndex, double framesPerSecond)
        {
            this.DeltaSeconds = deltaSeconds;
            this.TotalSeconds = totalSeconds;
            this.FrameIndex = frameIndex;
            this.FramesPerSecond = framesPerSecond;
        }
    }
}