using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.InteropServices;
using ScienceFramework.Core;

namespace ScienceFramework.Graphics
{
    /// <summary>
    /// 绘图门面：提供点、线、矩形、圆、折线与多边形的绘制，并维护变换栈。
    /// <para>
    /// 所有坐标都是**屏幕空间逻辑像素**；世界坐标到屏幕坐标的换算由
    /// <c>Camera2D</c>（步骤 15）通过 <see cref="PushTransform"/> 注入。
    /// 线宽与半径按屏幕像素解释，不随缩放变化——这是科学绘图与界面的一致约定。
    /// </para>
    /// <para>
    /// 每帧开始时调用 <see cref="Reset"/> 清空变换栈，然后按需绘制；
    /// 所有图元最终都变成三角形，交给 <see cref="IRenderer.DrawTriangles"/>。
    /// </para>
    /// </summary>
    public sealed class Canvas
    {
        private readonly IRenderer renderer;
        private readonly Stack<Matrix3x2> transforms;
        private readonly List<Vertex> vertices;
        private readonly List<int> indices;
        private readonly List<Vector2> transformedPoints;

        /// <summary>圆角连接使用的固定段数。</summary>
        private const int JoinSegments = 8;

        private readonly Stack<RectF> clips;
        private int[] triangulationIndices;

        /// <summary>
        /// 创建画布。
        /// </summary>
        /// <param name="renderer">目标渲染器。无窗口场景可传 <see cref="NullRenderer"/>。</param>
        /// <exception cref="ArgumentNullException"><paramref name="renderer"/> 为 null 时抛出。</exception>
        public Canvas(IRenderer renderer)
        {
            if (renderer == null)
            {
                throw new ArgumentNullException(nameof(renderer));
            }

            this.renderer = renderer;
            this.transforms = new Stack<Matrix3x2>();
            this.transforms.Push(Matrix3x2.Identity);
            this.vertices = new List<Vertex>();
            this.indices = new List<int>();
            this.transformedPoints = new List<Vector2>();
            this.clips = new Stack<RectF>();
            this.triangulationIndices = new int[48];
        }

        /// <summary>底层渲染器。</summary>
        public IRenderer Renderer
        {
            get
            {
                return this.renderer;
            }
        }

        /// <summary>当前累积变换（栈顶）。</summary>
        public Matrix3x2 Transform
        {
            get
            {
                return this.transforms.Peek();
            }
        }

        /// <summary>
        /// 清空变换栈，回到单位矩阵。每帧开始时应调用一次。
        /// </summary>
        public void Reset()
        {
            this.transforms.Clear();
            this.transforms.Push(Matrix3x2.Identity);
            this.clips.Clear();
            this.renderer.SetClipRectangle(null);
        }

        /// <summary>
        /// 压入一层局部变换。新变换作用在已有变换**之内**：
        /// 先应用 <paramref name="local"/>，再应用当前栈顶。
        /// </summary>
        /// <param name="local">局部变换（缩放、旋转、平移的任意组合）。</param>
        public void PushTransform(Matrix3x2 local)
        {
            // 行向量约定：p * local * current。顺序写反会导致平移量被缩放。
            Matrix3x2 combined = Matrix3x2.Multiply(local, this.Transform);
            this.transforms.Push(combined);
        }

        /// <summary>
        /// 弹出最近压入的变换。
        /// </summary>
        /// <exception cref="InvalidOperationException">栈中只剩单位矩阵时抛出。</exception>
        public void PopTransform()
        {
            if (this.transforms.Count <= 1)
            {
                throw new InvalidOperationException("变换栈已到栈底，不能继续弹出。");
            }

            this.transforms.Pop();
        }

        /// <summary>
        /// 压入裁剪矩形（屏幕逻辑像素）。与当前裁剪区域求交后生效，
        /// 因此子区域的裁剪不会超出父区域。
        /// </summary>
        /// <param name="rectangle">新的裁剪矩形。</param>
        public void PushClip(RectF rectangle)
        {
            RectF effective = rectangle;
            if (this.clips.Count > 0)
            {
                effective = Intersect(this.clips.Peek(), rectangle);
            }

            this.clips.Push(effective);
            this.renderer.SetClipRectangle(effective);
        }

        /// <summary>
        /// 弹出最近压入的裁剪矩形。栈空表示回到无裁剪状态。
        /// </summary>
        /// <exception cref="InvalidOperationException">裁剪栈为空时抛出。</exception>
        public void PopClip()
        {
            if (this.clips.Count == 0)
            {
                throw new InvalidOperationException("裁剪栈为空，不能继续弹出。");
            }

            this.clips.Pop();

            if (this.clips.Count == 0)
            {
                this.renderer.SetClipRectangle(null);
                return;
            }

            this.renderer.SetClipRectangle(this.clips.Peek());
        }

        /// <summary>
        /// 画一条线段。
        /// </summary>
        /// <param name="start">起点（屏幕逻辑像素）。</param>
        /// <param name="end">终点（屏幕逻辑像素）。</param>
        /// <param name="thickness">线宽（像素），必须为正数。</param>
        /// <param name="color">颜色。</param>
        public void DrawLine(Vector2 start, Vector2 end, float thickness, Color color)
        {
            if (thickness <= 0.0f)
            {
                return;
            }

            Vector2 a = Vector2.Transform(start, this.Transform);
            Vector2 b = Vector2.Transform(end, this.Transform);
            this.AddThickSegment(a, b, thickness, color);
            this.Submit();
        }

        /// <summary>
        /// 画矩形边框（四条粗线）。
        /// </summary>
        /// <param name="rect">矩形（屏幕逻辑像素）。</param>
        /// <param name="thickness">线宽（像素）。</param>
        /// <param name="color">颜色。</param>
        public void DrawRectangle(RectF rect, float thickness, Color color)
        {
            if (thickness <= 0.0f || rect.IsEmpty)
            {
                return;
            }

            Vector2 topLeft = new Vector2(rect.X, rect.Y);
            Vector2 topRight = new Vector2(rect.Right, rect.Y);
            Vector2 bottomRight = new Vector2(rect.Right, rect.Bottom);
            Vector2 bottomLeft = new Vector2(rect.X, rect.Bottom);

            this.AddThickSegment(Vector2.Transform(topLeft, this.Transform), Vector2.Transform(topRight, this.Transform), thickness, color);
            this.AddThickSegment(Vector2.Transform(topRight, this.Transform), Vector2.Transform(bottomRight, this.Transform), thickness, color);
            this.AddThickSegment(Vector2.Transform(bottomRight, this.Transform), Vector2.Transform(bottomLeft, this.Transform), thickness, color);
            this.AddThickSegment(Vector2.Transform(bottomLeft, this.Transform), Vector2.Transform(topLeft, this.Transform), thickness, color);

            float joinRadius = thickness * 0.5f;
            this.AddRoundJoin(Vector2.Transform(topLeft, this.Transform), joinRadius, color);
            this.AddRoundJoin(Vector2.Transform(topRight, this.Transform), joinRadius, color);
            this.AddRoundJoin(Vector2.Transform(bottomRight, this.Transform), joinRadius, color);
            this.AddRoundJoin(Vector2.Transform(bottomLeft, this.Transform), joinRadius, color);

            this.Submit();
        }

        /// <summary>
        /// 填充矩形。
        /// </summary>
        /// <param name="rect">矩形（屏幕逻辑像素）。</param>
        /// <param name="color">颜色。</param>
        public void FillRectangle(RectF rect, Color color)
        {
            if (rect.IsEmpty)
            {
                return;
            }

            Vector2 topLeft = Vector2.Transform(new Vector2(rect.X, rect.Y), this.Transform);
            Vector2 topRight = Vector2.Transform(new Vector2(rect.Right, rect.Y), this.Transform);
            Vector2 bottomRight = Vector2.Transform(new Vector2(rect.Right, rect.Bottom), this.Transform);
            Vector2 bottomLeft = Vector2.Transform(new Vector2(rect.X, rect.Bottom), this.Transform);

            this.AddQuad(topLeft, topRight, bottomRight, bottomLeft, color);
            this.Submit();
        }

        /// <summary>
        /// 画圆环（粗折线近似）。
        /// </summary>
        /// <param name="center">圆心（屏幕逻辑像素）。</param>
        /// <param name="radius">半径（像素），必须大于 0。</param>
        /// <param name="thickness">线宽（像素）。</param>
        /// <param name="color">颜色。</param>
        public void DrawCircle(Vector2 center, float radius, float thickness, Color color)
        {
            if (radius <= 0.0f || thickness <= 0.0f)
            {
                return;
            }

            int segments = this.GetCircleSegments(radius);
            this.BuildCirclePoints(center, radius, segments);
            this.AddThickPolyline(this.transformedPoints, thickness, color, true);
            this.transformedPoints.Clear();
            this.Submit();
        }

        /// <summary>
        /// 填充圆。
        /// </summary>
        /// <param name="center">圆心（屏幕逻辑像素）。</param>
        /// <param name="radius">半径（像素），必须大于 0。</param>
        /// <param name="color">颜色。</param>
        public void FillCircle(Vector2 center, float radius, Color color)
        {
            if (radius <= 0.0f)
            {
                return;
            }

            int segments = this.GetCircleSegments(radius);
            Vector2 transformedCenter = Vector2.Transform(center, this.Transform);

            this.AddVertex(transformedCenter, color);
            int centerIndex = 0;

            for (int index = 0; index < segments; index++)
            {
                float angle = 2.0f * MathF.PI * index / segments;
                Vector2 rim = new Vector2(
                    center.X + MathF.Cos(angle) * radius,
                    center.Y + MathF.Sin(angle) * radius);
                this.AddVertex(Vector2.Transform(rim, this.Transform), color);
            }

            for (int index = 0; index < segments; index++)
            {
                int current = 1 + index;
                int next = 1 + (index + 1) % segments;
                this.indices.Add(centerIndex);
                this.indices.Add(current);
                this.indices.Add(next);
            }

            this.Submit();
        }

        /// <summary>
        /// 画折线（可闭合）。拐角处没有圆角或斜接，线宽较大时会有小缺口。
        /// </summary>
        /// <param name="points">折线顶点（屏幕逻辑像素）。</param>
        /// <param name="thickness">线宽（像素）。</param>
        /// <param name="color">颜色。</param>
        /// <param name="closed">是否首尾相连。</param>
        public void DrawPolyline(ReadOnlySpan<Vector2> points, float thickness, Color color, bool closed)
        {
            if (points.Length < 2 || thickness <= 0.0f)
            {
                return;
            }

            this.transformedPoints.Clear();
            for (int index = 0; index < points.Length; index++)
            {
                this.transformedPoints.Add(Vector2.Transform(points[index], this.Transform));
            }

            this.AddThickPolyline(this.transformedPoints, thickness, color, closed);
            this.transformedPoints.Clear();
            this.Submit();
        }

        /// <summary>
        /// 填充多边形。支持凹多边形（耳切法）；不支持自相交，遇到时会抛异常。
        /// </summary>
        /// <param name="points">多边形顶点（屏幕逻辑像素）。</param>
        /// <param name="color">颜色。</param>
        /// <exception cref="InvalidOperationException">多边形自相交或退化时抛出。</exception>
        public void FillPolygon(ReadOnlySpan<Vector2> points, Color color)
        {
            if (points.Length < 3)
            {
                return;
            }

            this.transformedPoints.Clear();
            for (int index = 0; index < points.Length; index++)
            {
                this.transformedPoints.Add(Vector2.Transform(points[index], this.Transform));
            }

            int required = PolygonTriangulator.GetIndexCount(this.transformedPoints.Count);
            if (this.triangulationIndices.Length < required)
            {
                this.triangulationIndices = new int[required];
            }

            int written = PolygonTriangulator.Triangulate(
                CollectionsMarshal.AsSpan(this.transformedPoints),
                this.triangulationIndices);

            for (int index = 0; index < this.transformedPoints.Count; index++)
            {
                this.AddVertex(this.transformedPoints[index], color);
            }

            for (int index = 0; index < written; index++)
            {
                this.indices.Add(this.triangulationIndices[index]);
            }

            this.transformedPoints.Clear();
            this.Submit();
        }

        /// <summary>
        /// 绘制整张图片。
        /// </summary>
        /// <param name="texture">图片纹理。</param>
        /// <param name="destination">目标矩形（屏幕逻辑像素）。</param>
        /// <param name="tint">染色；白色表示原样。</param>
        /// <exception cref="ArgumentNullException"><paramref name="texture"/> 为 null 时抛出。</exception>
        public void DrawImage(ITexture texture, RectF destination, Color tint)
        {
            this.DrawImage(texture, null, destination, tint);
        }

        /// <summary>
        /// 绘制图片的指定区域。图片只支持平移与缩放（经由变换栈映射两个角点），不支持旋转。
        /// </summary>
        /// <param name="texture">图片纹理。</param>
        /// <param name="source">源矩形（纹理像素）；null 表示整张。</param>
        /// <param name="destination">目标矩形（屏幕逻辑像素）。</param>
        /// <param name="tint">染色；白色表示原样。</param>
        /// <exception cref="ArgumentNullException"><paramref name="texture"/> 为 null 时抛出。</exception>
        public void DrawImage(ITexture texture, RectF? source, RectF destination, Color tint)
        {
            if (texture == null)
            {
                throw new ArgumentNullException(nameof(texture));
            }

            if (destination.IsEmpty)
            {
                return;
            }

            Vector2 topLeft = Vector2.Transform(new Vector2(destination.X, destination.Y), this.Transform);
            Vector2 bottomRight = Vector2.Transform(new Vector2(destination.Right, destination.Bottom), this.Transform);

            float x = MathF.Min(topLeft.X, bottomRight.X);
            float y = MathF.Min(topLeft.Y, bottomRight.Y);
            float width = MathF.Abs(bottomRight.X - topLeft.X);
            float height = MathF.Abs(bottomRight.Y - topLeft.Y);

            this.renderer.DrawTexture(texture, source, new RectF(x, y, width, height), tint);
        }

        /// <summary>
        /// 绘制一行文字。文字按逻辑像素排版，不随变换栈的缩放变化（v0.1 限制）。
        /// </summary>
        /// <param name="text">文本；空字符串直接返回。</param>
        /// <param name="position">左上角位置（屏幕逻辑像素）。</param>
        /// <param name="font">字体。</param>
        /// <param name="color">颜色（对白色字形染色）。</param>
        /// <exception cref="ArgumentNullException"><paramref name="font"/> 为 null 时抛出。</exception>
        public void DrawText(string text, Vector2 position, IFont font, Color color)
        {
            if (string.IsNullOrEmpty(text))
            {
                return;
            }

            if (font == null)
            {
                throw new ArgumentNullException(nameof(font));
            }

            ITexture texture = font.GetTexture(text);
            float width = texture.PixelWidth / font.PixelScale;
            float height = texture.PixelHeight / font.PixelScale;
            Vector2 origin = Vector2.Transform(position, this.Transform);
            this.renderer.DrawTexture(texture, null, new RectF(origin.X, origin.Y, width, height), color);
        }

        /// <summary>
        /// 追加一个顶点；位置已经是屏幕坐标。
        /// </summary>
        /// <param name="position">屏幕坐标。</param>
        /// <param name="color">颜色。</param>
        private void AddVertex(Vector2 position, Color color)
        {
            this.vertices.Add(Vertex.Create(position, color));
        }

        /// <summary>
        /// 追加一个四边形（两个三角形）。
        /// </summary>
        /// <param name="a">顶点 A。</param>
        /// <param name="b">顶点 B。</param>
        /// <param name="c">顶点 C。</param>
        /// <param name="d">顶点 D。</param>
        /// <param name="color">颜色。</param>
        private void AddQuad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color color)
        {
            int offset = this.vertices.Count;
            this.AddVertex(a, color);
            this.AddVertex(b, color);
            this.AddVertex(c, color);
            this.AddVertex(d, color);

            this.indices.Add(offset);
            this.indices.Add(offset + 1);
            this.indices.Add(offset + 2);
            this.indices.Add(offset);
            this.indices.Add(offset + 2);
            this.indices.Add(offset + 3);
        }

        /// <summary>
        /// 追加一段粗线（以四边形表示）。
        /// </summary>
        /// <param name="a">起点（屏幕坐标）。</param>
        /// <param name="b">终点（屏幕坐标）。</param>
        /// <param name="thickness">线宽。</param>
        /// <param name="color">颜色。</param>
        private void AddThickSegment(Vector2 a, Vector2 b, float thickness, Color color)
        {
            Vector2 delta = b - a;
            float length = delta.Length();
            if (length <= 1e-6f)
            {
                return;
            }

            Vector2 direction = delta / length;
            Vector2 normal = new Vector2(-direction.Y, direction.X) * (thickness * 0.5f);

            this.AddQuad(a + normal, b + normal, b - normal, a - normal, color);
        }

        /// <summary>
        /// 追加一条粗折线。
        /// </summary>
        /// <param name="points">已变换的顶点。</param>
        /// <param name="thickness">线宽。</param>
        /// <param name="color">颜色。</param>
        /// <param name="closed">是否闭合。</param>
        private void AddThickPolyline(List<Vector2> points, float thickness, Color color, bool closed)
        {
            for (int index = 0; index < points.Count - 1; index++)
            {
                this.AddThickSegment(points[index], points[index + 1], thickness, color);
            }

            if (closed && points.Count > 2)
            {
                this.AddThickSegment(points[points.Count - 1], points[0], thickness, color);
            }

            float joinRadius = thickness * 0.5f;

            if (closed)
            {
                for (int index = 0; index < points.Count; index++)
                {
                    this.AddRoundJoin(points[index], joinRadius, color);
                }

                return;
            }

            for (int index = 1; index < points.Count - 1; index++)
            {
                this.AddRoundJoin(points[index], joinRadius, color);
            }
        }

        /// <summary>
        /// 在折线拐角处追加一个圆形连接，避免粗线在拐角出现缺口。
        /// </summary>
        /// <param name="center">拐角位置（屏幕坐标）。</param>
        /// <param name="radius">连接圆半径（通常为线宽的一半）。</param>
        /// <param name="color">颜色。</param>
        private void AddRoundJoin(Vector2 center, float radius, Color color)
        {
            if (radius <= 0.0f)
            {
                return;
            }

            int centerIndex = this.vertices.Count;
            this.AddVertex(center, color);

            for (int index = 0; index < JoinSegments; index++)
            {
                float angle = 2.0f * MathF.PI * index / JoinSegments;
                Vector2 rim = new Vector2(
                    center.X + MathF.Cos(angle) * radius,
                    center.Y + MathF.Sin(angle) * radius);
                this.AddVertex(rim, color);
            }

            for (int index = 0; index < JoinSegments; index++)
            {
                this.indices.Add(centerIndex);
                this.indices.Add(centerIndex + 1 + index);
                this.indices.Add(centerIndex + 1 + (index + 1) % JoinSegments);
            }
        }

        /// <summary>
        /// 计算两个矩形的交集；无交集时返回宽高为 0 的空矩形。
        /// </summary>
        /// <param name="a">第一个矩形。</param>
        /// <param name="b">第二个矩形。</param>
        /// <returns>交集矩形。</returns>
        private static RectF Intersect(RectF a, RectF b)
        {
            float x = MathF.Max(a.X, b.X);
            float y = MathF.Max(a.Y, b.Y);
            float right = MathF.Min(a.Right, b.Right);
            float bottom = MathF.Min(a.Bottom, b.Bottom);

            if (right <= x || bottom <= y)
            {
                return new RectF(x, y, 0.0f, 0.0f);
            }

            return new RectF(x, y, right - x, bottom - y);
        }

        /// <summary>
        /// 生成圆的轮廓点（已包含变换）。
        /// </summary>
        /// <param name="center">圆心（屏幕逻辑像素）。</param>
        /// <param name="radius">半径（像素）。</param>
        /// <param name="segments">段数。</param>
        private void BuildCirclePoints(Vector2 center, float radius, int segments)
        {
            for (int index = 0; index < segments; index++)
            {
                float angle = 2.0f * MathF.PI * index / segments;
                Vector2 rim = new Vector2(
                    center.X + MathF.Cos(angle) * radius,
                    center.Y + MathF.Sin(angle) * radius);
                this.transformedPoints.Add(Vector2.Transform(rim, this.Transform));
            }
        }

        /// <summary>
        /// 按当前变换的缩放计算圆周段数。
        /// <para>
        /// 用变换矩阵行列式的平方根估计平均缩放；非均匀缩放时取保守值即可，
        /// 段数只影响视觉平滑度，不影响几何正确性。
        /// </para>
        /// </summary>
        /// <param name="radius">逻辑半径。</param>
        /// <returns>段数。</returns>
        private int GetCircleSegments(float radius)
        {
            Matrix3x2 matrix = this.Transform;
            float determinant = matrix.M11 * matrix.M22 - matrix.M12 * matrix.M21;
            float scale = MathF.Sqrt(MathF.Abs(determinant));
            if (scale <= 0.0f)
            {
                scale = 1.0f;
            }

            return Tessellation.CircleSegments(radius * scale);
        }

        /// <summary>
        /// 把累积的三角形提交给渲染器，并清空缓冲。
        /// </summary>
        private void Submit()
        {
            if (this.indices.Count >= 3)
            {
                this.renderer.DrawTriangles(
                    CollectionsMarshal.AsSpan(this.vertices),
                    CollectionsMarshal.AsSpan(this.indices));
            }

            this.vertices.Clear();
            this.indices.Clear();
        }
    }
}
