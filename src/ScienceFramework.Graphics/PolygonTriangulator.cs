using System;
using System.Collections.Generic;
using System.Numerics;

namespace ScienceFramework.Graphics
{
    /// <summary>
    /// 多边形三角化：用耳切法（ear clipping）把简单多边形拆成三角形。
    /// <para>
    /// 为什么不用"从第一个顶点扇形划分"：扇形只对凸多边形成立，
    /// 地图边界这类凹多边形会被填出错误的区域。耳切法对任意简单多边形都正确。
    /// </para>
    /// <para>
    /// 输入可以是顺时针或逆时针，内部会统一为逆时针；不支持自相交多边形，
    /// 遇到无法找到耳朵的情况会抛异常而不是静默产出错误结果。
    /// </para>
    /// </summary>
    public static class PolygonTriangulator
    {
        /// <summary>
        /// 计算三角化所需的索引数量。
        /// </summary>
        /// <param name="pointCount">多边形顶点数。</param>
        /// <returns>索引数量；顶点数少于 3 时为 0。</returns>
        public static int GetIndexCount(int pointCount)
        {
            if (pointCount < 3)
            {
                return 0;
            }

            return (pointCount - 2) * 3;
        }

        /// <summary>
        /// 把多边形三角化，结果写入调用方提供的索引缓冲区。
        /// </summary>
        /// <param name="points">多边形顶点。</param>
        /// <param name="indices">输出索引缓冲区，长度至少为 <see cref="GetIndexCount"/>。</param>
        /// <returns>实际写入的索引数量。</returns>
        /// <exception cref="ArgumentException">输出缓冲区太小时抛出。</exception>
        /// <exception cref="InvalidOperationException">多边形退化或自相交时抛出。</exception>
        public static int Triangulate(ReadOnlySpan<Vector2> points, Span<int> indices)
        {
            int pointCount = points.Length;
            int required = GetIndexCount(pointCount);
            if (required == 0)
            {
                return 0;
            }

            if (indices.Length < required)
            {
                throw new ArgumentException("索引缓冲区太小。", nameof(indices));
            }

            List<int> remaining = new List<int>(pointCount);
            for (int index = 0; index < pointCount; index++)
            {
                remaining.Add(index);
            }

            if (SignedArea(points) < 0.0f)
            {
                remaining.Reverse();
            }

            int written = 0;
            int guard = 0;
            int maxIterations = pointCount * pointCount;

            while (remaining.Count > 3)
            {
                bool clipped = false;

                for (int cursor = 0; cursor < remaining.Count; cursor++)
                {
                    int previous = remaining[(cursor + remaining.Count - 1) % remaining.Count];
                    int current = remaining[cursor];
                    int next = remaining[(cursor + 1) % remaining.Count];

                    if (IsEar(points, remaining, previous, current, next) == false)
                    {
                        continue;
                    }

                    indices[written] = previous;
                    indices[written + 1] = current;
                    indices[written + 2] = next;
                    written = written + 3;

                    remaining.RemoveAt(cursor);
                    clipped = true;
                    break;
                }

                guard = guard + 1;

                if (clipped == false)
                {
                    throw new InvalidOperationException("多边形无法三角化：可能自相交或退化。");
                }

                if (guard > maxIterations)
                {
                    throw new InvalidOperationException("多边形三角化超出迭代上限。");
                }
            }

            indices[written] = remaining[0];
            indices[written + 1] = remaining[1];
            indices[written + 2] = remaining[2];
            written = written + 3;
            return written;
        }

        /// <summary>
        /// 计算带符号面积（逆时针为正）。
        /// </summary>
        /// <param name="points">多边形顶点。</param>
        /// <returns>带符号面积。</returns>
        private static float SignedArea(ReadOnlySpan<Vector2> points)
        {
            float sum = 0.0f;
            for (int index = 0; index < points.Length; index++)
            {
                Vector2 current = points[index];
                Vector2 next = points[(index + 1) % points.Length];
                sum = sum + (current.X * next.Y - next.X * current.Y);
            }

            return sum * 0.5f;
        }

        /// <summary>
        /// 判断某个顶点是否为耳朵：凸顶点，且三角形内不含其他剩余顶点。
        /// </summary>
        /// <param name="points">全部顶点。</param>
        /// <param name="remaining">尚未处理的顶点索引。</param>
        /// <param name="previous">前一个顶点索引。</param>
        /// <param name="current">当前顶点索引。</param>
        /// <param name="next">后一个顶点索引。</param>
        /// <returns>是耳朵时为 true。</returns>
        private static bool IsEar(ReadOnlySpan<Vector2> points, List<int> remaining, int previous, int current, int next)
        {
            Vector2 a = points[previous];
            Vector2 b = points[current];
            Vector2 c = points[next];

            if (Cross(b - a, c - b) <= 0.0f)
            {
                // 凹顶点或共线顶点不能作为耳朵。
                return false;
            }

            for (int index = 0; index < remaining.Count; index++)
            {
                int candidate = remaining[index];
                if (candidate == previous || candidate == current || candidate == next)
                {
                    continue;
                }

                if (IsPointInTriangle(points[candidate], a, b, c))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// 二维叉积的 z 分量。
        /// </summary>
        /// <param name="a">第一个向量。</param>
        /// <param name="b">第二个向量。</param>
        /// <returns>叉积。</returns>
        private static float Cross(Vector2 a, Vector2 b)
        {
            return a.X * b.Y - a.Y * b.X;
        }

        /// <summary>
        /// 判断点是否在三角形内（含边界，使用微小容差）。
        /// </summary>
        /// <param name="point">待判断点。</param>
        /// <param name="a">三角形顶点 A。</param>
        /// <param name="b">三角形顶点 B。</param>
        /// <param name="c">三角形顶点 C。</param>
        /// <returns>在三角形内时为 true。</returns>
        private static bool IsPointInTriangle(Vector2 point, Vector2 a, Vector2 b, Vector2 c)
        {
            float areaAbc = Cross(b - a, c - a);
            if (areaAbc == 0.0f)
            {
                return false;
            }

            float alpha = Cross(b - point, c - point) / areaAbc;
            float beta = Cross(c - point, a - point) / areaAbc;
            float gamma = Cross(a - point, b - point) / areaAbc;

            const float epsilon = -1e-6f;
            return alpha >= epsilon && beta >= epsilon && gamma >= epsilon;
        }
    }
}