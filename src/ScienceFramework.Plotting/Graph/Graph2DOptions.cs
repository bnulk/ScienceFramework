using System;
using ScienceFramework.Core;

namespace ScienceFramework.Plotting
{
    /// <summary>Graph2D 的颜色、节点尺寸、标签和 LOD 阈值。</summary>
    public sealed class Graph2DOptions
    {
        private Color backgroundColor;
        private Color edgeColor;
        private Color nodeColor;
        private Color aggregatedNodeColor;
        private Color labelColor;
        private float nodeRadius;
        private float edgeThickness;
        private float padding;
        private bool showLabels;
        private int labelNodeLimit;
        private int fullDetailNodeLimit;
        private int nodeRenderingBudget;
        private int edgeRenderingBudget;
        private float aggregationCellSize;

        /// <summary>创建默认大图渲染选项。</summary>
        public Graph2DOptions()
        {
            this.backgroundColor = Color.FromRgb(16, 18, 25);
            this.edgeColor = new Color(130, 145, 170, 110);
            this.nodeColor = Color.FromRgb(90, 165, 240);
            this.aggregatedNodeColor = Color.FromRgb(235, 170, 80);
            this.labelColor = Color.FromRgb(230, 235, 244);
            this.nodeRadius = 4.0f;
            this.edgeThickness = 1.0f;
            this.padding = 12.0f;
            this.showLabels = true;
            this.labelNodeLimit = 500;
            this.fullDetailNodeLimit = 2000;
            this.nodeRenderingBudget = 8000;
            this.edgeRenderingBudget = 10000;
            this.aggregationCellSize = 8.0f;
        }

        /// <summary>背景颜色。</summary>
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

        /// <summary>边颜色。</summary>
        public Color EdgeColor
        {
            get
            {
                return this.edgeColor;
            }

            set
            {
                this.edgeColor = value;
            }
        }

        /// <summary>普通节点颜色。</summary>
        public Color NodeColor
        {
            get
            {
                return this.nodeColor;
            }

            set
            {
                this.nodeColor = value;
            }
        }

        /// <summary>聚合节点颜色。</summary>
        public Color AggregatedNodeColor
        {
            get
            {
                return this.aggregatedNodeColor;
            }

            set
            {
                this.aggregatedNodeColor = value;
            }
        }

        /// <summary>标签颜色。</summary>
        public Color LabelColor
        {
            get
            {
                return this.labelColor;
            }

            set
            {
                this.labelColor = value;
            }
        }

        /// <summary>节点标记半径。</summary>
        public float NodeRadius
        {
            get
            {
                return this.nodeRadius;
            }

            set
            {
                ValidatePositive(value, nameof(this.NodeRadius));
                this.nodeRadius = value;
            }
        }

        /// <summary>边线宽。</summary>
        public float EdgeThickness
        {
            get
            {
                return this.edgeThickness;
            }

            set
            {
                ValidatePositive(value, nameof(this.EdgeThickness));
                this.edgeThickness = value;
            }
        }

        /// <summary>图形四周内边距。</summary>
        public float Padding
        {
            get
            {
                return this.padding;
            }

            set
            {
                if (float.IsFinite(value) == false || value < 0.0f)
                {
                    throw new ArgumentOutOfRangeException(nameof(this.Padding), value, "内边距必须是非负有限值。");
                }

                this.padding = value;
            }
        }

        /// <summary>是否允许在 Full LOD 下绘制标签。</summary>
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
        /// <summary>允许绘制标签的最大节点数。</summary>
        public int LabelNodeLimit
        {
            get
            {
                return this.labelNodeLimit;
            }

            set
            {
                ValidatePositiveInt(value, nameof(this.LabelNodeLimit));
                this.labelNodeLimit = value;
            }
        }

        /// <summary>使用 Full LOD 的最大节点数。</summary>
        public int FullDetailNodeLimit
        {
            get
            {
                return this.fullDetailNodeLimit;
            }

            set
            {
                ValidatePositiveInt(value, nameof(this.FullDetailNodeLimit));
                this.fullDetailNodeLimit = value;
            }
        }

        /// <summary>超过该节点数后启用屏幕网格聚合。</summary>
        public int NodeRenderingBudget
        {
            get
            {
                return this.nodeRenderingBudget;
            }

            set
            {
                ValidatePositiveInt(value, nameof(this.NodeRenderingBudget));
                this.nodeRenderingBudget = value;
            }
        }

        /// <summary>每帧最多绘制的边数。</summary>
        public int EdgeRenderingBudget
        {
            get
            {
                return this.edgeRenderingBudget;
            }

            set
            {
                ValidatePositiveInt(value, nameof(this.EdgeRenderingBudget));
                this.edgeRenderingBudget = value;
            }
        }

        /// <summary>大图聚合的屏幕网格尺寸。</summary>
        public float AggregationCellSize
        {
            get
            {
                return this.aggregationCellSize;
            }

            set
            {
                if (float.IsFinite(value) == false || value <= 0.0f)
                {
                    throw new ArgumentOutOfRangeException(nameof(this.AggregationCellSize), value, "聚合网格尺寸必须是正有限值。");
                }

                this.aggregationCellSize = value;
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

        /// <summary>验证正整数。</summary>
        private static void ValidatePositiveInt(int value, string parameterName)
        {
            if (value <= 0)
            {
                throw new ArgumentOutOfRangeException(parameterName, value, "值必须大于 0。");
            }
        }
    }
}
