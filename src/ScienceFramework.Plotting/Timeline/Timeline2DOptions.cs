using System;
using ScienceFramework.Core;

namespace ScienceFramework.Plotting
{
    /// <summary>时间轴的颜色、排版、刻度和刷选样式。</summary>
    public sealed class Timeline2DOptions
    {
        private Color backgroundColor;
        private Color headerBackgroundColor;
        private Color plotBackgroundColor;
        private Color axisColor;
        private Color gridColor;
        private Color textColor;
        private Color intervalBorderColor;
        private Color brushFillColor;
        private Color brushBorderColor;
        private float headerHeight;
        private float laneHeight;
        private float laneGap;
        private int tickCount;
        private bool showGrid;
        private bool showLabels;
        private float intervalBorderThickness;
        private float brushBorderThickness;
        private float brushHandleWidth;

        /// <summary>创建默认时间轴选项。</summary>
        public Timeline2DOptions()
        {
            this.backgroundColor = Color.FromRgb(18, 22, 30);
            this.headerBackgroundColor = Color.FromRgb(25, 31, 42);
            this.plotBackgroundColor = Color.FromRgb(14, 18, 25);
            this.axisColor = Color.FromRgb(150, 165, 185);
            this.gridColor = new Color(75, 88, 108, 110);
            this.textColor = Color.FromRgb(225, 232, 242);
            this.intervalBorderColor = Color.FromRgb(175, 205, 235);
            this.brushFillColor = new Color(85, 145, 230, 55);
            this.brushBorderColor = Color.FromRgb(120, 185, 255);
            this.headerHeight = 42.0f;
            this.laneHeight = 28.0f;
            this.laneGap = 4.0f;
            this.tickCount = 8;
            this.showGrid = true;
            this.showLabels = true;
            this.intervalBorderThickness = 1.0f;
            this.brushBorderThickness = 2.0f;
            this.brushHandleWidth = 5.0f;
        }

        /// <summary>时间轴外围背景颜色。</summary>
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

        /// <summary>刻度标题区域背景颜色。</summary>
        public Color HeaderBackgroundColor
        {
            get
            {
                return this.headerBackgroundColor;
            }

            set
            {
                this.headerBackgroundColor = value;
            }
        }

        /// <summary>区间主体背景颜色。</summary>
        public Color PlotBackgroundColor
        {
            get
            {
                return this.plotBackgroundColor;
            }

            set
            {
                this.plotBackgroundColor = value;
            }
        }

        /// <summary>时间轴线和刻度线颜色。</summary>
        public Color AxisColor
        {
            get
            {
                return this.axisColor;
            }

            set
            {
                this.axisColor = value;
            }
        }

        /// <summary>网格线颜色。</summary>
        public Color GridColor
        {
            get
            {
                return this.gridColor;
            }

            set
            {
                this.gridColor = value;
            }
        }

        /// <summary>刻度和区间标签文字颜色。</summary>
        public Color TextColor
        {
            get
            {
                return this.textColor;
            }

            set
            {
                this.textColor = value;
            }
        }

        /// <summary>区间边框颜色。</summary>
        public Color IntervalBorderColor
        {
            get
            {
                return this.intervalBorderColor;
            }

            set
            {
                this.intervalBorderColor = value;
            }
        }

        /// <summary>刷选矩形填充颜色。</summary>
        public Color BrushFillColor
        {
            get
            {
                return this.brushFillColor;
            }

            set
            {
                this.brushFillColor = value;
            }
        }

        /// <summary>刷选边框和手柄颜色。</summary>
        public Color BrushBorderColor
        {
            get
            {
                return this.brushBorderColor;
            }

            set
            {
                this.brushBorderColor = value;
            }
        }

        /// <summary>顶部时间刻度区域高度。</summary>
        public float HeaderHeight
        {
            get
            {
                return this.headerHeight;
            }

            set
            {
                ValidatePositive(value, nameof(this.HeaderHeight));
                this.headerHeight = value;
            }
        }

        /// <summary>每条区间泳道的完整高度。</summary>
        public float LaneHeight
        {
            get
            {
                return this.laneHeight;
            }

            set
            {
                ValidatePositive(value, nameof(this.LaneHeight));
                this.laneHeight = value;
            }
        }

        /// <summary>相邻泳道之间的间距。</summary>
        public float LaneGap
        {
            get
            {
                return this.laneGap;
            }

            set
            {
                if (float.IsFinite(value) == false || value < 0.0f)
                {
                    throw new ArgumentOutOfRangeException(nameof(this.LaneGap), value, "泳道间距必须是非负有限值。");
                }

                this.laneGap = value;
            }
        }

        /// <summary>期望主刻度数量。</summary>
        public int TickCount
        {
            get
            {
                return this.tickCount;
            }

            set
            {
                if (value < 2)
                {
                    throw new ArgumentOutOfRangeException(nameof(this.TickCount), value, "时间刻度数量至少为 2。");
                }

                this.tickCount = value;
            }
        }

        /// <summary>是否绘制垂直网格线。</summary>
        public bool ShowGrid
        {
            get
            {
                return this.showGrid;
            }

            set
            {
                this.showGrid = value;
            }
        }

        /// <summary>是否绘制区间标签。</summary>
        public bool ShowLabels
        {
            get
            {
                return this.showLabels;
            }

            set
            {
                this.showLabels = value;
            }
        }

        /// <summary>区间边框宽度。</summary>
        public float IntervalBorderThickness
        {
            get
            {
                return this.intervalBorderThickness;
            }

            set
            {
                if (float.IsFinite(value) == false || value < 0.0f)
                {
                    throw new ArgumentOutOfRangeException(nameof(this.IntervalBorderThickness), value, "区间边框宽度必须是非负有限值。");
                }

                this.intervalBorderThickness = value;
            }
        }

        /// <summary>刷选边框宽度。</summary>
        public float BrushBorderThickness
        {
            get
            {
                return this.brushBorderThickness;
            }

            set
            {
                if (float.IsFinite(value) == false || value < 0.0f)
                {
                    throw new ArgumentOutOfRangeException(nameof(this.BrushBorderThickness), value, "刷选边框宽度必须是非负有限值。");
                }

                this.brushBorderThickness = value;
            }
        }

        /// <summary>刷选左右手柄的宽度。</summary>
        public float BrushHandleWidth
        {
            get
            {
                return this.brushHandleWidth;
            }

            set
            {
                ValidatePositive(value, nameof(this.BrushHandleWidth));
                this.brushHandleWidth = value;
            }
        }

        /// <summary>验证正有限浮点值。</summary>
        private static void ValidatePositive(float value, string parameterName)
        {
            if (float.IsFinite(value) == false || value <= 0.0f)
            {
                throw new ArgumentOutOfRangeException(parameterName, value, "值必须是正有限值。");
            }
        }
    }
}