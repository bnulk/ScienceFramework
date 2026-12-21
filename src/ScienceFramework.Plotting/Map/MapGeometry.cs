using System;
using System.Collections.Generic;
using System.Numerics;
using ScienceFramework.Core;

namespace ScienceFramework.Plotting
{
    /// <summary>地图渲染与命中测试使用的平面几何工具。</summary>
    internal static class MapGeometry
    {
        /// <summary>多边形裁剪边界。</summary>
        private enum ClipEdge
        {
            Left,
            Right,
            Top,
            Bottom
        }

        /// <summary>
        /// 用 Liang-Barsky 算法把一条线段裁剪到矩形内。
        /// </summary>
        /// <param name="start">线段起点。</param>
        /// <param name="end">线段终点。</param>
        /// <param name="bounds">裁剪矩形。</param>
        /// <param name="clippedStart">裁剪后的起点。</param>
        /// <param name="clippedEnd">裁剪后的终点。</param>
        /// <returns>线段与矩形有交集时为 true。</returns>
        internal static bool ClipLineToRectangle(
            Vector2 start,
            Vector2 end,
            RectF bounds,
            out Vector2 clippedStart,
            out Vector2 clippedEnd)
        {
            clippedStart = Vector2.Zero;
            clippedEnd = Vector2.Zero;
            double t0 = 0.0;
            double t1 = 1.0;
            double deltaX = (double)end.X - (double)start.X;
            double deltaY = (double)end.Y - (double)start.Y;

            if (ClipTest(-deltaX, (double)start.X - (double)bounds.X, ref t0, ref t1) == false)
            {
                return false;
            }

            if (ClipTest(deltaX, (double)bounds.Right - (double)start.X, ref t0, ref t1) == false)
            {
                return false;
            }

            if (ClipTest(-deltaY, (double)start.Y - (double)bounds.Y, ref t0, ref t1) == false)
            {
                return false;
            }

            if (ClipTest(deltaY, (double)bounds.Bottom - (double)start.Y, ref t0, ref t1) == false)
            {
                return false;
            }

            clippedStart = new Vector2(
                (float)((double)start.X + t0 * deltaX),
                (float)((double)start.Y + t0 * deltaY));
            clippedEnd = new Vector2(
                (float)((double)start.X + t1 * deltaX),
                (float)((double)start.Y + t1 * deltaY));
            return true;
        }

        /// <summary>
        /// 用 Sutherland-Hodgman 算法把简单多边形裁剪到矩形内。
        /// 输入不支持自相交和有洞的轮廓。
        /// </summary>
        /// <param name="polygon">屏幕空间多边形顶点。</param>
        /// <param name="bounds">裁剪矩形。</param>
        /// <returns>裁剪后的多边形顶点；少于三个表示没有可见面积。</returns>
        internal static List<Vector2> ClipPolygonToRectangle(
            IReadOnlyList<Vector2> polygon,
            RectF bounds)
        {
            List<Vector2> current = new List<Vector2>(polygon.Count);
            for (int index = 0; index < polygon.Count; index++)
            {
                current.Add(polygon[index]);
            }

            current = ClipPolygonAgainstEdge(current, bounds, ClipEdge.Left);
            current = ClipPolygonAgainstEdge(current, bounds, ClipEdge.Right);
            current = ClipPolygonAgainstEdge(current, bounds, ClipEdge.Top);
            current = ClipPolygonAgainstEdge(current, bounds, ClipEdge.Bottom);
            return current;
        }

        /// <summary>计算简单多边形的有向面积绝对值，单位为屏幕像素平方。</summary>
        /// <param name="polygon">多边形顶点。</param>
        /// <returns>面积；顶点不足三个时为 0。</returns>
        internal static float PolygonArea(IReadOnlyList<Vector2> polygon)
        {
            if (polygon.Count < 3)
            {
                return 0.0f;
            }

            double twiceArea = 0.0;
            int previous = polygon.Count - 1;
            for (int index = 0; index < polygon.Count; index++)
            {
                Vector2 first = polygon[previous];
                Vector2 second = polygon[index];
                twiceArea += (double)first.X * (double)second.Y - (double)second.X * (double)first.Y;
                previous = index;
            }

            return (float)Math.Abs(twiceArea * 0.5);
        }
        /// <summary>判断点是否落在多边形内部或边界上。</summary>
        /// <param name="point">待测试点。</param>
        /// <param name="polygon">多边形顶点。</param>
        /// <returns>点在多边形内部或边界上时为 true。</returns>
        internal static bool PointInPolygon(Vector2 point, IReadOnlyList<Vector2> polygon)
        {
            if (polygon.Count < 3)
            {
                return false;
            }

            bool inside = false;
            int previous = polygon.Count - 1;
            for (int current = 0; current < polygon.Count; current++)
            {
                Vector2 first = polygon[previous];
                Vector2 second = polygon[current];
                bool crosses = (first.Y > point.Y) != (second.Y > point.Y);
                if (crosses)
                {
                    double denominator = (double)second.Y - (double)first.Y;
                    double intersectionX = (double)first.X
                        + ((double)point.Y - (double)first.Y)
                        * ((double)second.X - (double)first.X) / denominator;
                    if ((double)point.X < intersectionX)
                    {
                        inside = !inside;
                    }
                }

                previous = current;
            }

            return inside;
        }

        /// <summary>计算点到线段的最短距离平方。</summary>
        /// <param name="point">测试点。</param>
        /// <param name="start">线段起点。</param>
        /// <param name="end">线段终点。</param>
        /// <returns>距离平方。</returns>
        internal static float DistanceSquaredToSegment(Vector2 point, Vector2 start, Vector2 end)
        {
            float deltaX = end.X - start.X;
            float deltaY = end.Y - start.Y;
            float lengthSquared = deltaX * deltaX + deltaY * deltaY;
            if (lengthSquared <= 1.0e-12f)
            {
                float pointDeltaX = point.X - start.X;
                float pointDeltaY = point.Y - start.Y;
                return pointDeltaX * pointDeltaX + pointDeltaY * pointDeltaY;
            }

            float projection = ((point.X - start.X) * deltaX + (point.Y - start.Y) * deltaY) / lengthSquared;
            if (projection < 0.0f)
            {
                projection = 0.0f;
            }
            else if (projection > 1.0f)
            {
                projection = 1.0f;
            }

            float closestX = start.X + projection * deltaX;
            float closestY = start.Y + projection * deltaY;
            float closestDeltaX = point.X - closestX;
            float closestDeltaY = point.Y - closestY;
            return closestDeltaX * closestDeltaX + closestDeltaY * closestDeltaY;
        }

        /// <summary>判断一组屏幕点的包围盒是否与矩形相交。</summary>
        /// <param name="points">屏幕点。</param>
        /// <param name="bounds">屏幕矩形。</param>
        /// <returns>包围盒与矩形相交时返回 true。</returns>
        internal static bool Intersects(IReadOnlyList<Vector2> points, RectF bounds)
        {
            if (points.Count == 0)
            {
                return false;
            }

            float minimumX = points[0].X;
            float maximumX = points[0].X;
            float minimumY = points[0].Y;
            float maximumY = points[0].Y;
            for (int index = 1; index < points.Count; index++)
            {
                Vector2 point = points[index];
                if (point.X < minimumX)
                {
                    minimumX = point.X;
                }

                if (point.X > maximumX)
                {
                    maximumX = point.X;
                }

                if (point.Y < minimumY)
                {
                    minimumY = point.Y;
                }

                if (point.Y > maximumY)
                {
                    maximumY = point.Y;
                }
            }

            return maximumX >= bounds.X
                && minimumX <= bounds.Right
                && maximumY >= bounds.Y
                && minimumY <= bounds.Bottom;
        }

        /// <summary>判断点是否位于矩形内或边界上。</summary>
        /// <param name="point">测试点。</param>
        /// <param name="bounds">矩形。</param>
        /// <returns>包含边界时返回 true。</returns>
        internal static bool ContainsInclusive(Vector2 point, RectF bounds)
        {
            return point.X >= bounds.X
                && point.X <= bounds.Right
                && point.Y >= bounds.Y
                && point.Y <= bounds.Bottom;
        }

        /// <summary>判断点是否位于扩大边距后的矩形内。</summary>
        /// <param name="point">测试点。</param>
        /// <param name="bounds">原始矩形。</param>
        /// <param name="margin">四周边距。</param>
        /// <returns>包含边界时返回 true。</returns>
        internal static bool ContainsWithMargin(Vector2 point, RectF bounds, float margin)
        {
            return point.X >= bounds.X - margin
                && point.X <= bounds.Right + margin
                && point.Y >= bounds.Y - margin
                && point.Y <= bounds.Bottom + margin;
        }

        /// <summary>Liang-Barsky 的单边界裁剪测试。</summary>
        private static bool ClipTest(double p, double q, ref double t0, ref double t1)
        {
            if (p == 0.0)
            {
                return q >= 0.0;
            }

            double ratio = q / p;
            if (p < 0.0)
            {
                if (ratio > t1)
                {
                    return false;
                }

                if (ratio > t0)
                {
                    t0 = ratio;
                }
            }
            else
            {
                if (ratio < t0)
                {
                    return false;
                }

                if (ratio < t1)
                {
                    t1 = ratio;
                }
            }

            return true;
        }

        /// <summary>对多边形执行单条矩形边界的裁剪。</summary>
        private static List<Vector2> ClipPolygonAgainstEdge(
            IReadOnlyList<Vector2> input,
            RectF bounds,
            ClipEdge edge)
        {
            List<Vector2> output = new List<Vector2>(input.Count + 4);
            if (input.Count == 0)
            {
                return output;
            }

            Vector2 previous = input[input.Count - 1];
            bool previousInside = IsInside(previous, bounds, edge);
            for (int index = 0; index < input.Count; index++)
            {
                Vector2 current = input[index];
                bool currentInside = IsInside(current, bounds, edge);
                if (currentInside)
                {
                    if (previousInside == false)
                    {
                        output.Add(Intersect(previous, current, bounds, edge));
                    }

                    output.Add(current);
                }
                else if (previousInside)
                {
                    output.Add(Intersect(previous, current, bounds, edge));
                }

                previous = current;
                previousInside = currentInside;
            }

            return output;
        }

        /// <summary>判断点是否位于指定裁剪边界内侧。</summary>
        private static bool IsInside(Vector2 point, RectF bounds, ClipEdge edge)
        {
            switch (edge)
            {
                case ClipEdge.Left:
                    return point.X >= bounds.X;
                case ClipEdge.Right:
                    return point.X <= bounds.Right;
                case ClipEdge.Top:
                    return point.Y >= bounds.Y;
                case ClipEdge.Bottom:
                    return point.Y <= bounds.Bottom;
                default:
                    return false;
            }
        }

        /// <summary>计算线段与裁剪边界的交点。</summary>
        private static Vector2 Intersect(Vector2 previous, Vector2 current, RectF bounds, ClipEdge edge)
        {
            double deltaX = (double)current.X - (double)previous.X;
            double deltaY = (double)current.Y - (double)previous.Y;
            double parameter;

            switch (edge)
            {
                case ClipEdge.Left:
                    if (Math.Abs(deltaX) <= 1.0e-12)
                    {
                        return current;
                    }

                    parameter = ((double)bounds.X - (double)previous.X) / deltaX;
                    break;
                case ClipEdge.Right:
                    if (Math.Abs(deltaX) <= 1.0e-12)
                    {
                        return current;
                    }

                    parameter = ((double)bounds.Right - (double)previous.X) / deltaX;
                    break;
                case ClipEdge.Top:
                    if (Math.Abs(deltaY) <= 1.0e-12)
                    {
                        return current;
                    }

                    parameter = ((double)bounds.Y - (double)previous.Y) / deltaY;
                    break;
                case ClipEdge.Bottom:
                    if (Math.Abs(deltaY) <= 1.0e-12)
                    {
                        return current;
                    }

                    parameter = ((double)bounds.Bottom - (double)previous.Y) / deltaY;
                    break;
                default:
                    return current;
            }

            if (parameter < 0.0)
            {
                parameter = 0.0;
            }
            else if (parameter > 1.0)
            {
                parameter = 1.0;
            }

            return new Vector2(
                (float)((double)previous.X + parameter * deltaX),
                (float)((double)previous.Y + parameter * deltaY));
        }
    }
}