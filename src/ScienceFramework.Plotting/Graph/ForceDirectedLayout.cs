using System;
using System.Collections.Generic;

namespace ScienceFramework.Plotting
{
    /// <summary>
    /// 确定性的 Fruchterman-Reingold 力导向布局。
    /// 为避免 O(N²) 无界运行，v0.1 对超过 2000 个节点的图明确拒绝布局。
    /// </summary>
    public static class ForceDirectedLayout
    {
        /// <summary>允许参与 O(N²) 布局的最大节点数。</summary>
        public const int MaximumNodeCount = 2000;

        /// <summary>计算力导向布局并写入节点坐标，结果位于 0 到 1。</summary>
        /// <param name="graph">图。</param>
        /// <param name="iterations">迭代次数，范围 1 到 10000。</param>
        /// <exception cref="ArgumentNullException"><paramref name="graph"/> 为 null 时抛出。</exception>
        /// <exception cref="ArgumentOutOfRangeException">迭代次数非法时抛出。</exception>
        /// <exception cref="InvalidOperationException">节点数超过布局上限时抛出。</exception>
        public static void Apply(Graph graph, int iterations)
        {
            if (graph == null)
            {
                throw new ArgumentNullException(nameof(graph));
            }

            if (iterations < 1 || iterations > 10000)
            {
                throw new ArgumentOutOfRangeException(nameof(iterations), iterations, "力导向迭代次数必须在 1 到 10000 之间。");
            }

            int count = graph.NodeCount;
            if (count == 0)
            {
                return;
            }

            if (count > MaximumNodeCount)
            {
                throw new InvalidOperationException("力导向布局最多支持 " + MaximumNodeCount.ToString(System.Globalization.CultureInfo.InvariantCulture) + " 个节点。");
            }

            if (count == 1)
            {
                graph.Nodes[0].SetPosition(0.5f, 0.5f);
                return;
            }

            float[] x = new float[count];
            float[] y = new float[count];
            float[] displacementX = new float[count];
            float[] displacementY = new float[count];
            Dictionary<string, int> indices = new Dictionary<string, int>(count, StringComparer.Ordinal);
            for (int index = 0; index < count; index++)
            {
                double angle = Math.PI * 2.0 * index / count;
                x[index] = 0.5f + 0.4f * (float)Math.Cos(angle);
                y[index] = 0.5f + 0.4f * (float)Math.Sin(angle);
                indices.Add(graph.Nodes[index].Id, index);
            }

            double k = Math.Sqrt(1.0 / count);
            for (int iteration = 0; iteration < iterations; iteration++)
            {
                for (int index = 0; index < count; index++)
                {
                    displacementX[index] = 0.0f;
                    displacementY[index] = 0.0f;
                }

                for (int first = 0; first < count; first++)
                {
                    for (int second = first + 1; second < count; second++)
                    {
                        double deltaX = x[first] - x[second];
                        double deltaY = y[first] - y[second];
                        double distance = Math.Sqrt(deltaX * deltaX + deltaY * deltaY);
                        if (distance < 1.0e-6)
                        {
                            deltaX = 1.0e-6;
                            deltaY = 1.0e-6;
                            distance = Math.Sqrt(2.0) * 1.0e-6;
                        }

                        double force = k * k / distance;
                        double forceX = deltaX / distance * force;
                        double forceY = deltaY / distance * force;
                        displacementX[first] += (float)forceX;
                        displacementY[first] += (float)forceY;
                        displacementX[second] -= (float)forceX;
                        displacementY[second] -= (float)forceY;
                    }
                }

                for (int edgeIndex = 0; edgeIndex < graph.Edges.Count; edgeIndex++)
                {
                    GraphEdge edge = graph.Edges[edgeIndex];
                    int source = indices[edge.SourceId];
                    int target = indices[edge.TargetId];
                    double deltaX = x[source] - x[target];
                    double deltaY = y[source] - y[target];
                    double distance = Math.Sqrt(deltaX * deltaX + deltaY * deltaY);
                    if (distance < 1.0e-6)
                    {
                        continue;
                    }

                    double force = distance * distance / k;
                    double forceX = deltaX / distance * force;
                    double forceY = deltaY / distance * force;
                    displacementX[source] -= (float)forceX;
                    displacementY[source] -= (float)forceY;
                    displacementX[target] += (float)forceX;
                    displacementY[target] += (float)forceY;
                }

                double temperature = 0.12 * (1.0 - (double)iteration / iterations);
                for (int index = 0; index < count; index++)
                {
                    double length = Math.Sqrt(
                        displacementX[index] * displacementX[index] +
                        displacementY[index] * displacementY[index]);
                    if (length > 1.0e-9)
                    {
                        double movement = Math.Min(length, temperature);
                        x[index] += (float)(displacementX[index] / length * movement);
                        y[index] += (float)(displacementY[index] / length * movement);
                    }

                    x[index] = Math.Clamp(x[index], 0.01f, 0.99f);
                    y[index] = Math.Clamp(y[index], 0.01f, 0.99f);
                }
            }

            for (int index = 0; index < count; index++)
            {
                graph.Nodes[index].SetPosition(x[index], y[index]);
            }
        }
    }
}
