using ScienceFramework.Core;

namespace ScienceFramework.UI
{
    /// <summary>
    /// UI 语义颜色表。控件只引用语义槽位，不直接写颜色常量。
    /// </summary>
    public readonly struct UiPalette
    {
        /// <summary>窗口背景。</summary>
        public readonly Color WindowBackground;

        /// <summary>面板背景。</summary>
        public readonly Color PanelBackground;

        /// <summary>普通控件背景。</summary>
        public readonly Color ControlBackground;

        /// <summary>悬停控件背景。</summary>
        public readonly Color ControlHovered;

        /// <summary>按下/活动控件背景。</summary>
        public readonly Color ControlActive;

        /// <summary>主要文字。</summary>
        public readonly Color Text;

        /// <summary>次要文字。</summary>
        public readonly Color MutedText;

        /// <summary>边框。</summary>
        public readonly Color Border;

        /// <summary>焦点框。</summary>
        public readonly Color Focus;

        /// <summary>禁用状态。</summary>
        public readonly Color Disabled;

        /// <summary>占位文本。</summary>
        public readonly Color Placeholder;

        /// <summary>成功语义色。</summary>
        public readonly Color Success;

        /// <summary>警告语义色。</summary>
        public readonly Color Warning;

        /// <summary>危险或错误语义色。</summary>
        public readonly Color Danger;

        /// <summary>信息语义色。</summary>
        public readonly Color Info;

        /// <summary>
        /// 创建调色板。
        /// </summary>
        /// <param name="windowBackground">窗口背景。</param>
        /// <param name="panelBackground">面板背景。</param>
        /// <param name="controlBackground">控件背景。</param>
        /// <param name="controlHovered">悬停背景。</param>
        /// <param name="controlActive">活动背景。</param>
        /// <param name="text">主要文字。</param>
        /// <param name="mutedText">次要文字。</param>
        /// <param name="border">边框。</param>
        /// <param name="focus">焦点框。</param>
        /// <param name="disabled">禁用状态。</param>
        /// <param name="placeholder">占位文本。</param>
        /// <param name="success">成功色。</param>
        /// <param name="warning">警告色。</param>
        /// <param name="danger">危险色。</param>
        /// <param name="info">信息色。</param>
        public UiPalette(
            Color windowBackground,
            Color panelBackground,
            Color controlBackground,
            Color controlHovered,
            Color controlActive,
            Color text,
            Color mutedText,
            Color border,
            Color focus,
            Color disabled,
            Color placeholder,
            Color success,
            Color warning,
            Color danger,
            Color info)
        {
            this.WindowBackground = windowBackground;
            this.PanelBackground = panelBackground;
            this.ControlBackground = controlBackground;
            this.ControlHovered = controlHovered;
            this.ControlActive = controlActive;
            this.Text = text;
            this.MutedText = mutedText;
            this.Border = border;
            this.Focus = focus;
            this.Disabled = disabled;
            this.Placeholder = placeholder;
            this.Success = success;
            this.Warning = warning;
            this.Danger = danger;
            this.Info = info;
        }
    }
}
