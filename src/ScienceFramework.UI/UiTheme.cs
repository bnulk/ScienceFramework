using System;
using ScienceFramework.Core;

namespace ScienceFramework.UI
{
    /// <summary>
    /// UI 主题：把语义颜色和逻辑度量组合为一个不可变配置。
    /// <para>
    /// 内置浅色与深色主题。控件只读取 <see cref="Palette"/> 和 <see cref="Metrics"/>，
    /// 不直接散落颜色或尺寸常量。切换主题只需替换 UiContext.Theme 引用。
    /// </para>
    /// </summary>
    public sealed class UiTheme
    {
        private static readonly UiMetrics DefaultMetrics = new UiMetrics(
            12.0f,
            14.0f,
            18.0f,
            18.0f,
            21.0f,
            27.0f,
            8.0f,
            4.0f,
            12.0f,
            10.0f,
            6.0f,
            28.0f,
            1.0f,
            4.0f);

        private static readonly UiTheme LightTheme = new UiTheme(
            UiThemeKind.Light,
            "Light",
            CreateLightPalette(),
            DefaultMetrics);

        private static readonly UiTheme DarkTheme = new UiTheme(
            UiThemeKind.Dark,
            "Dark",
            CreateDarkPalette(),
            DefaultMetrics);

        private readonly UiThemeKind kind;
        private readonly string name;
        private readonly UiPalette palette;
        private readonly UiMetrics metrics;

        /// <summary>
        /// 创建自定义主题。
        /// </summary>
        /// <param name="kind">主题种类。</param>
        /// <param name="name">主题名称，不能为空。</param>
        /// <param name="palette">语义颜色表。</param>
        /// <param name="metrics">逻辑度量表。</param>
        /// <exception cref="ArgumentException"><paramref name="name"/> 为空时抛出。</exception>
        public UiTheme(UiThemeKind kind, string name, UiPalette palette, UiMetrics metrics)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("主题名称不能为空。", nameof(name));
            }

            this.kind = kind;
            this.name = name;
            this.palette = palette;
            this.metrics = metrics;
        }

        /// <summary>浅色主题。</summary>
        public static UiTheme Light
        {
            get
            {
                return LightTheme;
            }
        }

        /// <summary>深色主题。</summary>
        public static UiTheme Dark
        {
            get
            {
                return DarkTheme;
            }
        }

        /// <summary>主题种类。</summary>
        public UiThemeKind Kind
        {
            get
            {
                return this.kind;
            }
        }

        /// <summary>主题名称。</summary>
        public string Name
        {
            get
            {
                return this.name;
            }
        }

        /// <summary>语义颜色表。</summary>
        public UiPalette Palette
        {
            get
            {
                return this.palette;
            }
        }

        /// <summary>逻辑度量表。</summary>
        public UiMetrics Metrics
        {
            get
            {
                return this.metrics;
            }
        }

        /// <summary>创建浅色调色板。</summary>
        /// <returns>浅色调色板。</returns>
        private static UiPalette CreateLightPalette()
        {
            return new UiPalette(
                Color.FromRgb(245, 246, 248),
                Color.FromRgb(255, 255, 255),
                Color.FromRgb(238, 240, 243),
                Color.FromRgb(226, 230, 236),
                Color.FromRgb(212, 219, 229),
                Color.FromRgb(32, 36, 42),
                Color.FromRgb(107, 114, 128),
                Color.FromRgb(201, 206, 214),
                Color.FromRgb(47, 111, 237),
                Color.FromRgb(168, 175, 186),
                Color.FromRgb(176, 183, 195),
                Color.FromRgb(38, 140, 84),
                Color.FromRgb(201, 132, 20),
                Color.FromRgb(199, 62, 62),
                Color.FromRgb(44, 123, 194));
        }

        /// <summary>创建深色调色板。</summary>
        /// <returns>深色调色板。</returns>
        private static UiPalette CreateDarkPalette()
        {
            return new UiPalette(
                Color.FromRgb(27, 30, 36),
                Color.FromRgb(36, 40, 48),
                Color.FromRgb(46, 52, 61),
                Color.FromRgb(58, 66, 77),
                Color.FromRgb(70, 81, 95),
                Color.FromRgb(232, 235, 240),
                Color.FromRgb(162, 170, 183),
                Color.FromRgb(74, 82, 96),
                Color.FromRgb(110, 160, 255),
                Color.FromRgb(106, 114, 128),
                Color.FromRgb(114, 123, 136),
                Color.FromRgb(74, 190, 120),
                Color.FromRgb(235, 170, 60),
                Color.FromRgb(235, 95, 95),
                Color.FromRgb(90, 160, 230));
        }
    }
}
