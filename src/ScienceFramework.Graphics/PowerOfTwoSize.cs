using System;

namespace ScienceFramework.Graphics
{
    /// <summary>
    /// 2 的整数次幂尺寸计算。用于需要 POT 纹理的旧式渲染或兼容路径。
    /// </summary>
    public static class PowerOfTwoSize
    {
        /// <summary>
        /// 判断一个正整数是否恰好是 2 的整数次幂。
        /// </summary>
        /// <param name="value">待检查值。</param>
        /// <returns>是 2 的整数次幂时为 true。</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="value"/> 小于等于 0 时抛出。</exception>
        public static bool IsPowerOfTwo(int value)
        {
            if (value <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(value), value, "尺寸必须大于 0。");
            }

            return (value & (value - 1)) == 0;
        }

        /// <summary>
        /// 返回大于等于指定值的最小 2 的整数次幂。
        /// </summary>
        /// <param name="value">原始尺寸，必须大于 0。</param>
        /// <returns>POT 尺寸。</returns>
        /// <exception cref="ArgumentOutOfRangeException">尺寸非法或超过可安全计算范围时抛出。</exception>
        public static int Next(int value)
        {
            if (value <= 0 || value > 1073741824)
            {
                throw new ArgumentOutOfRangeException(nameof(value), value, "尺寸必须在 1..1073741824 之间。");
            }

            int result = 1;
            while (result < value)
            {
                result = result << 1;
            }

            return result;
        }
    }
}
