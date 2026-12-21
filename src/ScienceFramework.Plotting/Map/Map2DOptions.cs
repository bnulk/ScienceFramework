using System;
using ScienceFramework.Core;

namespace ScienceFramework.Plotting
{
    /// <summary>Map2D 的背景、裁剪和大图渲染选项。图层自身保存颜色与几何尺寸。</summary>
    public sealed class Map2DOptions
    {
        private Color backgroundColor;
        private float clipPaddingPixels;
        private int maximumPolygonRenderingBudget;
        private float minimumPolygonScreenArea;

        /// <summary>创建默认地图渲染选项。</summary>
        public Map2DOptions()
        {
            this.backgroundColor = Color.FromRgb(18, 25, 36);
            this.clipPaddingPixels = 2.0f;
            this.maximumPolygonRenderingBudget = 12000;
            this.minimumPolygonScreenArea = 0.5f;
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

        /// <summary>
        /// 多边形在屏幕空间的最小面积（逻辑像素平方）。小于该值的多边形不提交
        /// 填充，避免在低缩放级别三角化不可见的退化面。
        /// </summary>
        public float MinimumPolygonScreenArea
        {
            get
            {
                return this.minimumPolygonScreenArea;
            }

            set
            {
                if (float.IsFinite(value) == false || value < 0.0f)
                {
                    throw new ArgumentOutOfRangeException(nameof(this.MinimumPolygonScreenArea), value, "多边形最小屏幕面积必须是非负有限值。");
                }

                this.minimumPolygonScreenArea = value;
            }
        }

        /// <summary>
        /// 每个多边形图层每帧最多提交的多边形数量。超过预算时按候选列表固定步长抽样，
        /// 用于大小地图的稳定帧时间；原始图层数据不被修改。
        /// </summary>
        public int MaximumPolygonRenderingBudget
        {
            get
            {
                return this.maximumPolygonRenderingBudget;
            }

            set
            {
                if (value <= 0)
                {
                    throw new ArgumentOutOfRangeException(nameof(this.MaximumPolygonRenderingBudget), value, "多边形渲染预算必须大于 0。");
                }

                this.maximumPolygonRenderingBudget = value;
            }
        }
    }
}