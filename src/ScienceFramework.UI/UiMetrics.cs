using System;

namespace ScienceFramework.UI
{
    /// <summary>
    /// UI 逻辑像素度量：内边距、字号、行高和常用高度集中在此。
    /// </summary>
    public readonly struct UiMetrics
    {
        /// <summary>小字号（逻辑像素）。</summary>
        public readonly float SmallFontSize;

        /// <summary>正常字号（逻辑像素）。</summary>
        public readonly float NormalFontSize;

        /// <summary>大字号（逻辑像素）。</summary>
        public readonly float LargeFontSize;

        /// <summary>小字号行高。</summary>
        public readonly float SmallLineHeight;

        /// <summary>正常字号行高。</summary>
        public readonly float NormalLineHeight;

        /// <summary>大字号行高。</summary>
        public readonly float LargeLineHeight;

        /// <summary>控件水平内边距。</summary>
        public readonly float ControlPaddingX;

        /// <summary>控件垂直内边距。</summary>
        public readonly float ControlPaddingY;

        /// <summary>面板水平内边距。</summary>
        public readonly float PanelPaddingX;

        /// <summary>面板垂直内边距。</summary>
        public readonly float PanelPaddingY;

        /// <summary>项间距。</summary>
        public readonly float ItemSpacing;

        /// <summary>标准行高/控件高度。</summary>
        public readonly float RowHeight;

        /// <summary>边框粗细。</summary>
        public readonly float BorderThickness;

        /// <summary>圆角半径。</summary>
        public readonly float CornerRadius;

        /// <summary>
        /// 创建度量表。
        /// </summary>
        /// <param name="smallFontSize">小字号。</param>
        /// <param name="normalFontSize">正常字号。</param>
        /// <param name="largeFontSize">大字号。</param>
        /// <param name="smallLineHeight">小字号行高。</param>
        /// <param name="normalLineHeight">正常字号行高。</param>
        /// <param name="largeLineHeight">大字号行高。</param>
        /// <param name="controlPaddingX">控件水平内边距。</param>
        /// <param name="controlPaddingY">控件垂直内边距。</param>
        /// <param name="panelPaddingX">面板水平内边距。</param>
        /// <param name="panelPaddingY">面板垂直内边距。</param>
        /// <param name="itemSpacing">项间距。</param>
        /// <param name="rowHeight">标准行高。</param>
        /// <param name="borderThickness">边框粗细。</param>
        /// <param name="cornerRadius">圆角半径。</param>
        /// <exception cref="ArgumentOutOfRangeException">尺寸非法或行高小于字号时抛出。</exception>
        public UiMetrics(
            float smallFontSize,
            float normalFontSize,
            float largeFontSize,
            float smallLineHeight,
            float normalLineHeight,
            float largeLineHeight,
            float controlPaddingX,
            float controlPaddingY,
            float panelPaddingX,
            float panelPaddingY,
            float itemSpacing,
            float rowHeight,
            float borderThickness,
            float cornerRadius)
        {
            ValidatePositive(smallFontSize, nameof(smallFontSize));
            ValidatePositive(normalFontSize, nameof(normalFontSize));
            ValidatePositive(largeFontSize, nameof(largeFontSize));
            ValidateLineHeight(smallLineHeight, smallFontSize, nameof(smallLineHeight));
            ValidateLineHeight(normalLineHeight, normalFontSize, nameof(normalLineHeight));
            ValidateLineHeight(largeLineHeight, largeFontSize, nameof(largeLineHeight));
            ValidatePositive(controlPaddingX, nameof(controlPaddingX));
            ValidatePositive(controlPaddingY, nameof(controlPaddingY));
            ValidatePositive(panelPaddingX, nameof(panelPaddingX));
            ValidatePositive(panelPaddingY, nameof(panelPaddingY));
            ValidatePositive(itemSpacing, nameof(itemSpacing));
            ValidatePositive(rowHeight, nameof(rowHeight));
            ValidatePositive(borderThickness, nameof(borderThickness));
            if (cornerRadius < 0.0f)
            {
                throw new ArgumentOutOfRangeException(nameof(cornerRadius), cornerRadius, "圆角半径不能为负数。");
            }

            this.SmallFontSize = smallFontSize;
            this.NormalFontSize = normalFontSize;
            this.LargeFontSize = largeFontSize;
            this.SmallLineHeight = smallLineHeight;
            this.NormalLineHeight = normalLineHeight;
            this.LargeLineHeight = largeLineHeight;
            this.ControlPaddingX = controlPaddingX;
            this.ControlPaddingY = controlPaddingY;
            this.PanelPaddingX = panelPaddingX;
            this.PanelPaddingY = panelPaddingY;
            this.ItemSpacing = itemSpacing;
            this.RowHeight = rowHeight;
            this.BorderThickness = borderThickness;
            this.CornerRadius = cornerRadius;
        }

        /// <summary>检查正数。</summary>
        /// <param name="value">待检查值。</param>
        /// <param name="parameterName">参数名。</param>
        private static void ValidatePositive(float value, string parameterName)
        {
            if (value <= 0.0f)
            {
                throw new ArgumentOutOfRangeException(parameterName, value, "UI 度量必须大于 0。");
            }
        }

        /// <summary>检查行高不小于字号。</summary>
        /// <param name="lineHeight">行高。</param>
        /// <param name="fontSize">字号。</param>
        /// <param name="parameterName">参数名。</param>
        private static void ValidateLineHeight(float lineHeight, float fontSize, string parameterName)
        {
            if (lineHeight < fontSize)
            {
                throw new ArgumentOutOfRangeException(parameterName, lineHeight, "行高不能小于字号。");
            }
        }
    }
}
