using System;

namespace ScienceFramework.UI
{
    /// <summary>可拖动、可折叠 Panel 的位置、尺寸与折叠状态。</summary>
    public sealed class PanelState
    {
        private float x;
        private float y;
        private float width;
        private float height;
        private bool collapsed;

        /// <summary>创建 Panel 状态。</summary>
        /// <param name="x">左上角 x。</param>
        /// <param name="y">左上角 y。</param>
        /// <param name="width">宽度。</param>
        /// <param name="height">展开高度。</param>
        public PanelState(float x, float y, float width, float height)
        {
            if (width <= 0.0f || height <= 0.0f)
            {
                throw new ArgumentOutOfRangeException(nameof(width), "Panel 宽高必须大于 0。");
            }

            this.x = x;
            this.y = y;
            this.width = width;
            this.height = height;
            this.collapsed = false;
        }

        /// <summary>左上角 x。</summary>
        public float X
        {
            get
            {
                return this.x;
            }
        }

        /// <summary>左上角 y。</summary>
        public float Y
        {
            get
            {
                return this.y;
            }
        }

        /// <summary>宽度。</summary>
        public float Width
        {
            get
            {
                return this.width;
            }
        }

        /// <summary>展开高度。</summary>
        public float Height
        {
            get
            {
                return this.height;
            }
        }

        /// <summary>是否折叠。</summary>
        public bool Collapsed
        {
            get
            {
                return this.collapsed;
            }
            set
            {
                this.collapsed = value;
            }
        }

        /// <summary>按屏幕逻辑像素移动。</summary>
        /// <param name="delta">移动量。</param>
        public void MoveBy(System.Numerics.Vector2 delta)
        {
            this.x = this.x + delta.X;
            this.y = this.y + delta.Y;
        }
    }
}
