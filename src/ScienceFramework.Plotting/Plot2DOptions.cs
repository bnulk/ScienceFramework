using System;
using ScienceFramework.Core;

namespace ScienceFramework.Plotting
{
    /// <summary>Plot2D 的显示、坐标轴、刻度和颜色选项。null 的最小/最大值表示自动范围。</summary>
    public sealed class Plot2DOptions
    {
        private string title;
        private string xAxisTitle;
        private string yAxisTitle;
        private PlotScale xScale;
        private PlotScale yScale;
        private double? xMinimum;
        private double? xMaximum;
        private double? yMinimum;
        private double? yMaximum;
        private int xTickCount;
        private int yTickCount;
        private bool showGrid;
        private bool showLegend;
        private Color background;
        private Color plotBackground;
        private Color axisColor;
        private Color gridColor;
        private Color textColor;
        private Color legendBackground;

        /// <summary>创建默认视觉效果和自动坐标范围。</summary>
        public Plot2DOptions()
        {
            this.title = string.Empty;
            this.xAxisTitle = string.Empty;
            this.yAxisTitle = string.Empty;
            this.xScale = PlotScale.Linear;
            this.yScale = PlotScale.Linear;
            this.xMinimum = null;
            this.xMaximum = null;
            this.yMinimum = null;
            this.yMaximum = null;
            this.xTickCount = 6;
            this.yTickCount = 6;
            this.showGrid = true;
            this.showLegend = true;
            this.background = Color.FromRgb(18, 20, 28);
            this.plotBackground = Color.FromRgb(24, 27, 35);
            this.axisColor = Color.FromRgb(170, 178, 192);
            this.gridColor = new Color(80, 88, 102, 120);
            this.textColor = Color.FromRgb(226, 231, 240);
            this.legendBackground = new Color(24, 27, 35, 220);
        }

        /// <summary>图表标题。</summary>
        public string Title
        {
            get
            {
                return this.title;
            }

            set
            {
                if (value == null)
                {
                    throw new ArgumentNullException(nameof(this.Title));
                }

                this.title = value;
            }
        }

        /// <summary>X 轴标题。</summary>
        public string XAxisTitle
        {
            get
            {
                return this.xAxisTitle;
            }

            set
            {
                if (value == null)
                {
                    throw new ArgumentNullException(nameof(this.XAxisTitle));
                }

                this.xAxisTitle = value;
            }
        }

        /// <summary>Y 轴标题。</summary>
        public string YAxisTitle
        {
            get
            {
                return this.yAxisTitle;
            }

            set
            {
                if (value == null)
                {
                    throw new ArgumentNullException(nameof(this.YAxisTitle));
                }

                this.yAxisTitle = value;
            }
        }

        /// <summary>X 轴线性或对数刻度。</summary>
        public PlotScale XScale
        {
            get
            {
                return this.xScale;
            }

            set
            {
                ValidateScale(value, nameof(this.XScale));
                this.xScale = value;
            }
        }

        /// <summary>Y 轴线性或对数刻度。</summary>
        public PlotScale YScale
        {
            get
            {
                return this.yScale;
            }

            set
            {
                ValidateScale(value, nameof(this.YScale));
                this.yScale = value;
            }
        }

        /// <summary>X 轴显式最小值；null 表示从数据自动计算。</summary>
        public double? XMinimum
        {
            get
            {
                return this.xMinimum;
            }

            set
            {
                ValidateNullableFinite(value, nameof(this.XMinimum));
                this.xMinimum = value;
            }
        }

        /// <summary>X 轴显式最大值；null 表示从数据自动计算。</summary>
        public double? XMaximum
        {
            get
            {
                return this.xMaximum;
            }

            set
            {
                ValidateNullableFinite(value, nameof(this.XMaximum));
                this.xMaximum = value;
            }
        }

        /// <summary>Y 轴显式最小值；null 表示从数据自动计算。</summary>
        public double? YMinimum
        {
            get
            {
                return this.yMinimum;
            }

            set
            {
                ValidateNullableFinite(value, nameof(this.YMinimum));
                this.yMinimum = value;
            }
        }

        /// <summary>Y 轴显式最大值；null 表示从数据自动计算。</summary>
        public double? YMaximum
        {
            get
            {
                return this.yMaximum;
            }

            set
            {
                ValidateNullableFinite(value, nameof(this.YMaximum));
                this.yMaximum = value;
            }
        }
        /// <summary>X 轴期望主刻度数。</summary>
        public int XTickCount
        {
            get
            {
                return this.xTickCount;
            }

            set
            {
                ValidateTickCount(value, nameof(this.XTickCount));
                this.xTickCount = value;
            }
        }

        /// <summary>Y 轴期望主刻度数。</summary>
        public int YTickCount
        {
            get
            {
                return this.yTickCount;
            }

            set
            {
                ValidateTickCount(value, nameof(this.YTickCount));
                this.yTickCount = value;
            }
        }

        /// <summary>是否绘制主网格线。</summary>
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

        /// <summary>是否绘制图例。</summary>
        public bool ShowLegend
        {
            get
            {
                return this.showLegend;
            }

            set
            {
                this.showLegend = value;
            }
        }

        /// <summary>图表外部背景颜色。</summary>
        public Color Background
        {
            get
            {
                return this.background;
            }

            set
            {
                this.background = value;
            }
        }

        /// <summary>绘图区背景颜色。</summary>
        public Color PlotBackground
        {
            get
            {
                return this.plotBackground;
            }

            set
            {
                this.plotBackground = value;
            }
        }

        /// <summary>坐标轴颜色。</summary>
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

        /// <summary>标题、轴标签和刻度文字颜色。</summary>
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

        /// <summary>图例背景颜色。</summary>
        public Color LegendBackground
        {
            get
            {
                return this.legendBackground;
            }

            set
            {
                this.legendBackground = value;
            }
        }

        /// <summary>验证已知坐标轴类型。</summary>
        private static void ValidateScale(PlotScale scale, string parameterName)
        {
            if (scale != PlotScale.Linear && scale != PlotScale.Logarithmic)
            {
                throw new ArgumentOutOfRangeException(parameterName, scale, "未知坐标轴类型。");
            }
        }

        /// <summary>验证可空轴边界。</summary>
        private static void ValidateNullableFinite(double? value, string parameterName)
        {
            if (value.HasValue && double.IsFinite(value.Value) == false)
            {
                throw new ArgumentOutOfRangeException(parameterName, value.Value, "轴边界必须是有限值。");
            }
        }

        /// <summary>验证期望刻度数。</summary>
        private static void ValidateTickCount(int value, string parameterName)
        {
            if (value < 2)
            {
                throw new ArgumentOutOfRangeException(parameterName, value, "期望刻度数至少为 2。");
            }
        }
    }
}
