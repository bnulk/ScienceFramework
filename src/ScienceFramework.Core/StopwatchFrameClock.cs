using System.Diagnostics;

namespace ScienceFramework.Core
{
    /// <summary>
    /// 基于 <see cref="Stopwatch"/> 的帧时钟，单调递增且不受系统时间调整影响。
    /// </summary>
    public sealed class StopwatchFrameClock : IFrameClock
    {
        private readonly Stopwatch stopwatch;

        /// <summary>
        /// 创建时钟并立即开始计时。
        /// </summary>
        public StopwatchFrameClock()
        {
            this.stopwatch = new Stopwatch();
            this.stopwatch.Start();
        }

        /// <summary>从时钟创建到当前时刻经过的秒数。</summary>
        public double ElapsedSeconds
        {
            get
            {
                return this.stopwatch.Elapsed.TotalSeconds;
            }
        }
    }
}