namespace ScienceFramework.Core
{
    /// <summary>
    /// 帧时钟抽象：主循环通过它获取单调递增的秒数。
    /// <para>
    /// 抽象存在的理由是可测试性：主循环的时间行为（步长累加、巨帧钳制、死亡螺旋保护）
    /// 必须能用确定性数据验证，而不能依赖真实系统时钟与机器性能。
    /// 生产环境使用 <see cref="StopwatchFrameClock"/>，测试使用脚本化时钟。
    /// </para>
    /// </summary>
    public interface IFrameClock
    {
        /// <summary>从时钟启动到当前时刻经过的秒数，必须单调不减。</summary>
        double ElapsedSeconds { get; }
    }
}
