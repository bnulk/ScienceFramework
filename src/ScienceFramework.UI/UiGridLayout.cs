using System;
using ScienceFramework.Core;

namespace ScienceFramework.UI
{
    /// <summary>
    /// 等分 Grid 布局：按固定行列数计算单元格尺寸，提供列宽、行高和 Cell 查询。
    /// 不支持跨行、跨列、比例或自适应内容。
    /// </summary>
    public struct UiGridLayout
    {
        private readonly RectF bounds;
        private readonly int columns;
        private readonly int rows;
        private readonly float columnSpacing;
        private readonly float rowSpacing;
        private readonly float cellWidth;
        private readonly float cellHeight;

        /// <summary>创建等分 Grid。</summary>
        /// <param name="bounds">布局总区域。</param>
        /// <param name="columns">列数，必须大于 0。</param>
        /// <param name="rows">行数，必须大于 0。</param>
        /// <param name="columnSpacing">列间距。</param>
        /// <param name="rowSpacing">行间距。</param>
        /// <exception cref="ArgumentOutOfRangeException">行列数或间距非法时抛出。</exception>
        public UiGridLayout(RectF bounds, int columns, int rows, float columnSpacing, float rowSpacing)
        {
            if (columns <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(columns), columns, "列数必须大于 0。");
            }

            if (rows <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(rows), rows, "行数必须大于 0。");
            }

            ValidateSpacing(columnSpacing, nameof(columnSpacing));
            ValidateSpacing(rowSpacing, nameof(rowSpacing));
            this.bounds = bounds;
            this.columns = columns;
            this.rows = rows;
            this.columnSpacing = columnSpacing;
            this.rowSpacing = rowSpacing;

            float totalColumnSpacing = columnSpacing * (columns - 1);
            float totalRowSpacing = rowSpacing * (rows - 1);
            this.cellWidth = MathF.Max(0.0f, (bounds.Width - totalColumnSpacing) / columns);
            this.cellHeight = MathF.Max(0.0f, (bounds.Height - totalRowSpacing) / rows);
        }

        /// <summary>列数。</summary>
        public int ColumnCount
        {
            get
            {
                return this.columns;
            }
        }

        /// <summary>行数。</summary>
        public int RowCount
        {
            get
            {
                return this.rows;
            }
        }

        /// <summary>等分单元格宽度。</summary>
        public float CellWidth
        {
            get
            {
                return this.cellWidth;
            }
        }

        /// <summary>等分单元格高度。</summary>
        public float CellHeight
        {
            get
            {
                return this.cellHeight;
            }
        }

        /// <summary>取得指定行列的单元格。</summary>
        /// <param name="column">从 0 开始的列索引。</param>
        /// <param name="row">从 0 开始的行索引。</param>
        /// <returns>单元格矩形。</returns>
        /// <exception cref="ArgumentOutOfRangeException">索引越界时抛出。</exception>
        public RectF Cell(int column, int row)
        {
            if (column < 0 || column >= this.columns)
            {
                throw new ArgumentOutOfRangeException(nameof(column), column, "列索引越界。");
            }

            if (row < 0 || row >= this.rows)
            {
                throw new ArgumentOutOfRangeException(nameof(row), row, "行索引越界。");
            }

            float x = this.bounds.X + column * (this.cellWidth + this.columnSpacing);
            float y = this.bounds.Y + row * (this.cellHeight + this.rowSpacing);
            if (x > this.bounds.Right)
            {
                x = this.bounds.Right;
            }

            if (y > this.bounds.Bottom)
            {
                y = this.bounds.Bottom;
            }

            float width = MathF.Min(this.cellWidth, this.bounds.Right - x);
            float height = MathF.Min(this.cellHeight, this.bounds.Bottom - y);
            return new RectF(x, y, width, height);
        }

        /// <summary>检查间距。</summary>
        /// <param name="value">间距。</param>
        /// <param name="parameterName">参数名。</param>
        private static void ValidateSpacing(float value, string parameterName)
        {
            if (float.IsFinite(value) == false || value < 0.0f)
            {
                throw new ArgumentOutOfRangeException(parameterName, value, "间距必须是非负有限值。");
            }
        }
    }
}
