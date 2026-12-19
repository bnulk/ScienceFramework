using System;
using System.Numerics;

namespace ScienceFramework.Graphics
{
    /// <summary>
    /// 二维相机：把世界坐标映射到屏幕逻辑像素。
    /// <para>
    /// 世界坐标默认 y 轴向上（科学绘图习惯），屏幕坐标 y 轴向下；
    /// 这个翻转**只在这里发生**。其他任何位置出现手写的 y 翻转都是缺陷。
    /// </para>
    /// <para>
    /// 缩放单位是"每世界单位对应多少屏幕像素"。缩放与平移都以视口中心为基准，
    /// 需要保持某个屏幕点不动时使用 <see cref="ZoomAt"/>。
    /// </para>
    /// </summary>
    public sealed class Camera2D
    {
        /// <summary>最小缩放（每世界单位对应的屏幕像素）。</summary>
        public const float MinZoom = 0.01f;

        /// <summary>最大缩放。</summary>
        public const float MaxZoom = 1000.0f;

        private Vector2 position;
        private float zoom;
        private Vector2 viewportSize;
        private bool flipY;

        /// <summary>
        /// 创建默认相机：位置原点、缩放 1、视口 800×600、世界 y 向上。
        /// </summary>
        public Camera2D()
        {
            this.position = Vector2.Zero;
            this.zoom = 1.0f;
            this.viewportSize = new Vector2(800.0f, 600.0f);
            this.flipY = true;
        }

        /// <summary>视口中心对准的世界坐标。</summary>
        public Vector2 Position
        {
            get
            {
                return this.position;
            }

            set
            {
                this.position = value;
            }
        }

        /// <summary>每世界单位对应的屏幕像素数，必须大于 0。</summary>
        /// <exception cref="ArgumentOutOfRangeException">赋值为小于等于 0 时抛出。</exception>
        public float Zoom
        {
            get
            {
                return this.zoom;
            }

            set
            {
                if (value <= 0.0f)
                {
                    throw new ArgumentOutOfRangeException(nameof(this.Zoom), value, "缩放必须大于 0。");
                }

                this.zoom = value;
            }
        }

        /// <summary>视口尺寸（屏幕逻辑像素）。</summary>
        public Vector2 ViewportSize
        {
            get
            {
                return this.viewportSize;
            }
        }

        /// <summary>
        /// 是否把世界 y 轴翻转为屏幕向下。默认 true（科学绘图习惯）。
        /// </summary>
        public bool FlipY
        {
            get
            {
                return this.flipY;
            }

            set
            {
                this.flipY = value;
            }
        }

        /// <summary>
        /// 设置视口尺寸。窗口缩放后必须调用。
        /// </summary>
        /// <param name="width">宽度（逻辑像素），必须大于 0。</param>
        /// <param name="height">高度（逻辑像素），必须大于 0。</param>
        /// <exception cref="ArgumentOutOfRangeException">宽或高小于等于 0 时抛出。</exception>
        public void SetViewport(float width, float height)
        {
            if (width <= 0.0f || height <= 0.0f)
            {
                throw new ArgumentOutOfRangeException(nameof(width), "视口尺寸必须大于 0。");
            }

            this.viewportSize = new Vector2(width, height);
        }

        /// <summary>
        /// 计算世界到屏幕的变换矩阵，可直接传给 <see cref="Canvas.PushTransform"/>。
        /// </summary>
        /// <returns>行向量约定的变换矩阵。</returns>
        public Matrix3x2 GetTransform()
        {
            Vector2 half = this.viewportSize * 0.5f;
            float verticalScale = this.zoom;
            float verticalOffset = half.Y - this.position.Y * this.zoom;

            if (this.flipY)
            {
                verticalScale = -this.zoom;
                verticalOffset = half.Y + this.position.Y * this.zoom;
            }

            Matrix3x2 matrix = default(Matrix3x2);
            matrix.M11 = this.zoom;
            matrix.M12 = 0.0f;
            matrix.M21 = 0.0f;
            matrix.M22 = verticalScale;
            matrix.M31 = half.X - this.position.X * this.zoom;
            matrix.M32 = verticalOffset;
            return matrix;
        }

        /// <summary>
        /// 世界坐标转屏幕坐标。
        /// </summary>
        /// <param name="world">世界坐标。</param>
        /// <returns>屏幕坐标（逻辑像素）。</returns>
        public Vector2 WorldToScreen(Vector2 world)
        {
            return Vector2.Transform(world, this.GetTransform());
        }

        /// <summary>
        /// 屏幕坐标转世界坐标。
        /// </summary>
        /// <param name="screen">屏幕坐标（逻辑像素）。</param>
        /// <returns>世界坐标。</returns>
        public Vector2 ScreenToWorld(Vector2 screen)
        {
            Vector2 half = this.viewportSize * 0.5f;
            float worldX = (screen.X - half.X) / this.zoom + this.position.X;

            float worldY;
            if (this.flipY)
            {
                worldY = this.position.Y - (screen.Y - half.Y) / this.zoom;
            }
            else
            {
                worldY = (screen.Y - half.Y) / this.zoom + this.position.Y;
            }

            return new Vector2(worldX, worldY);
        }

        /// <summary>
        /// 以屏幕上的某个点为锚点缩放：缩放前后该点对应的世界坐标保持不变。
        /// <para>
        /// 这是滚轮缩放地图的常见行为——鼠标指向哪里，就放大哪里。
        /// 缩放结果会被限制在 <see cref="MinZoom"/> 与 <see cref="MaxZoom"/> 之间。
        /// </para>
        /// </summary>
        /// <param name="screenAnchor">屏幕锚点（逻辑像素）。</param>
        /// <param name="factor">缩放因子，大于 1 放大，小于 1 缩小；必须大于 0。</param>
        /// <exception cref="ArgumentOutOfRangeException">因子小于等于 0 时抛出。</exception>
        public void ZoomAt(Vector2 screenAnchor, float factor)
        {
            if (factor <= 0.0f)
            {
                throw new ArgumentOutOfRangeException(nameof(factor), factor, "缩放因子必须大于 0。");
            }

            Vector2 worldAnchor = this.ScreenToWorld(screenAnchor);

            float target = this.zoom * factor;
            if (target < MinZoom)
            {
                target = MinZoom;
            }

            if (target > MaxZoom)
            {
                target = MaxZoom;
            }

            this.zoom = target;

            Vector2 half = this.viewportSize * 0.5f;
            float positionX = worldAnchor.X - (screenAnchor.X - half.X) / this.zoom;

            float positionY;
            if (this.flipY)
            {
                positionY = worldAnchor.Y + (screenAnchor.Y - half.Y) / this.zoom;
            }
            else
            {
                positionY = worldAnchor.Y - (screenAnchor.Y - half.Y) / this.zoom;
            }

            this.position = new Vector2(positionX, positionY);
        }

        /// <summary>
        /// 按屏幕像素平移视野，使内容跟随鼠标拖动。
        /// </summary>
        /// <param name="screenDelta">鼠标在屏幕上移动的像素量。</param>
        public void Pan(Vector2 screenDelta)
        {
            float offsetX = screenDelta.X / this.zoom;
            float offsetY = screenDelta.Y / this.zoom;

            if (this.flipY)
            {
                this.position = new Vector2(this.position.X - offsetX, this.position.Y + offsetY);
            }
            else
            {
                this.position = new Vector2(this.position.X - offsetX, this.position.Y - offsetY);
            }
        }

        /// <summary>
        /// 让视口中心对准某个世界坐标。
        /// </summary>
        /// <param name="worldPoint">目标世界坐标。</param>
        public void CenterOn(Vector2 worldPoint)
        {
            this.position = worldPoint;
        }
    }
}