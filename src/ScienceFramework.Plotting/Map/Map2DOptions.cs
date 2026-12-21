using System;
using ScienceFramework.Core;

namespace ScienceFramework.Plotting
{
    /// <summary>Map2D 的背景和裁剪选项。图层自身保存颜色与几何尺寸。</summary>
    public sealed class Map2DOptions
    {
        private Color backgroundColor;
        private float clipPaddingPixels;

        /// <summary>创建默认地图渲染选项。</summary>
        public Map2DOptions()
        {
            this.backgroundColor = Color.FromRgb(18, 25, 36);
            this.clipPaddingPixels = 2.0f;
        }

        /// <summary>视口背景颜色。</summary>
        public Color BackgroundColor
        {
            get
            {
                return this.backgroundColor;
            }

            set
            {
                this.backgroundColor = value;
            }
        }

        /// <summary>
        /// 视口外扩的裁剪余量（屏幕逻辑像素）。用于避免线宽和点半径在边界处
        /// 被过早剔除；最终仍由 Canvas 裁剪栈裁到视口。
        /// </summary>
        public float ClipPaddingPixels
        {
            get
            {
                return this.clipPaddingPixels;
            }

            set
            {
                if (float.IsFinite(value) == false || value < 0.0f)
                {
                    throw new ArgumentOutOfRangeException(nameof(this.ClipPaddingPixels), value, "裁剪余量必须是非负有限值。");
                }

                this.clipPaddingPixels = value;
            }
        }
    }
}