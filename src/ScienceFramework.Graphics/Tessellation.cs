using System;

namespace ScienceFramework.Graphics
{
    /// <summary>
    /// 曲线离散化参数：按屏幕上的实际长度决定段数。
    /// <para>
    /// 固定段数（例如永远是 32 段）在放大后会出现明显折线，缩小后又浪费顶点。
    /// 这里以"每段目标长度 8 像素"为基准计算段数，并限制在 8 到 128 之间：
    /// 小圆不会被过度细分，大圆也不会出现折角。
    /// </para>
    /// </summary>
    public static class Tessellation
    {
        /// <summary>圆的最小段数。</summary>
        public const int MinCircleSegments = 8;

        /// <summary>圆的最大段数。</summary>
        public const int MaxCircleSegments = 128;

        /// <summary>每段的目标长度（屏幕像素）。数值越小越圆，顶点越多。</summary>
        public const float TargetSegmentLengthPixels = 8.0f;

        /// <summary>
        /// 按屏幕半径计算圆周需要的段数。
        /// </summary>
        /// <param name="radiusInPixels">圆在屏幕上的实际半径（已乘缩放）。</param>
        /// <returns>段数，范围 8..128。</returns>
        /// <exception cref="ArgumentOutOfRangeException">半径小于等于 0 时抛出。</exception>
        public static int CircleSegments(float radiusInPixels)
        {
            if (radiusInPixels <= 0.0f)
            {
                throw new ArgumentOutOfRangeException(nameof(radiusInPixels), radiusInPixels, "半径必须大于 0。");
            }

            float circumference = 2.0f * MathF.PI * radiusInPixels;
            float rawSegments = circumference / TargetSegmentLengthPixels;
            int segments = (int)MathF.Ceiling(rawSegments);

            if (segments < MinCircleSegments)
            {
                return MinCircleSegments;
            }

            if (segments > MaxCircleSegments)
            {
                return MaxCircleSegments;
            }

            return segments;
        }
    }
}