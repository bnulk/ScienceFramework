using System;

namespace ScienceFramework.Core
{
    /// <summary>
    /// 应用程序的基础配置：窗口参数、渲染节奏与运行上限。
    /// <para>
    /// 该对象由框架创建并通过 <see cref="ScienceApplication.OnConfigure"/> 交给应用填写，
    /// 在平台初始化之前由 <see cref="ScienceApplication.Run"/> 统一校验。
    /// 所有属性均使用私有字段加手写访问器，不使用自动属性（见 docs/CONVENTIONS.md），
    /// 因此可以在赋值处直接拒绝非法值，让错误暴露在写错的那一行。
    /// </para>
    /// </summary>
    public sealed class AppConfig
    {
        /// <summary>窗口宽度与高度的最小允许值。</summary>
        public const int MinWindowSize = 1;

        /// <summary>窗口宽度与高度的最大允许值（防止误传像素级超大值导致分配失败）。</summary>
        public const int MaxWindowSize = 16384;

        /// <summary>默认固定步长：每秒 60 次更新。</summary>
        public const double DefaultFixedTimestepSeconds = 1.0 / 60.0;

        private string title;
        private int width;
        private int height;
        private bool resizable;
        private bool vsync;
        private bool useFixedTimestep;
        private double fixedTimestepSeconds;
        private int maxFrames;

        /// <summary>
        /// 创建一份默认配置：标题为 "ScienceFramework Application"，1280x720，
        /// 可缩放，开启垂直同步，使用可变步长，不限制帧数。
        /// </summary>
        public AppConfig()
        {
            this.title = "ScienceFramework Application";
            this.width = 1280;
            this.height = 720;
            this.resizable = true;
            this.vsync = true;
            this.useFixedTimestep = false;
            this.fixedTimestepSeconds = DefaultFixedTimestepSeconds;
            this.maxFrames = 0;
        }

        /// <summary>窗口标题。不能为空或纯空白。</summary>
        /// <exception cref="ArgumentException">赋值为 null、空串或纯空白时抛出。</exception>
        public string Title
        {
            get
            {
                return this.title;
            }

            set
            {
                if (string.IsNullOrWhiteSpace(value))
                {
                    throw new ArgumentException("窗口标题不能为空或纯空白。", nameof(this.Title));
                }

                this.title = value;
            }
        }

        /// <summary>窗口客户区宽度（逻辑像素），取值范围 1..16384。</summary>
        /// <exception cref="ArgumentOutOfRangeException">超出取值范围时抛出。</exception>
        public int Width
        {
            get
            {
                return this.width;
            }

            set
            {
                if (value < MinWindowSize || value > MaxWindowSize)
                {
                    throw new ArgumentOutOfRangeException(nameof(this.Width), value, "窗口宽度必须在 1..16384 之间。");
                }

                this.width = value;
            }
        }

        /// <summary>窗口客户区高度（逻辑像素），取值范围 1..16384。</summary>
        /// <exception cref="ArgumentOutOfRangeException">超出取值范围时抛出。</exception>
        public int Height
        {
            get
            {
                return this.height;
            }

            set
            {
                if (value < MinWindowSize || value > MaxWindowSize)
                {
                    throw new ArgumentOutOfRangeException(nameof(this.Height), value, "窗口高度必须在 1..16384 之间。");
                }

                this.height = value;
            }
        }

        /// <summary>窗口是否允许用户缩放。</summary>
        public bool Resizable
        {
            get
            {
                return this.resizable;
            }

            set
            {
                this.resizable = value;
            }
        }

        /// <summary>是否开启垂直同步。开启后帧率受显示器刷新率限制，是最省电的选择。</summary>
        public bool VSync
        {
            get
            {
                return this.vsync;
            }

            set
            {
                this.vsync = value;
            }
        }

        /// <summary>
        /// 是否使用固定步长更新。
        /// <para>
        /// 为 true 时，<see cref="ScienceApplication.OnUpdate"/> 始终收到同一个步长值，
        /// 一帧内可能被调用多次，数值模拟（积分、物理、动画曲线）因此具有确定性。
        /// 为 false 时，每帧调用一次，传入真实的帧间隔。
        /// </para>
        /// </summary>
        public bool UseFixedTimestep
        {
            get
            {
                return this.useFixedTimestep;
            }

            set
            {
                this.useFixedTimestep = value;
            }
        }

        /// <summary>
        /// 固定步长的大小（秒），仅在 <see cref="UseFixedTimestep"/> 为 true 时生效。
        /// 取值范围 (0, 1]。
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">超出取值范围时抛出。</exception>
        public double FixedTimestepSeconds
        {
            get
            {
                return this.fixedTimestepSeconds;
            }

            set
            {
                if (value <= 0.0 || value > 1.0)
                {
                    throw new ArgumentOutOfRangeException(nameof(this.FixedTimestepSeconds), value, "固定步长必须在 (0, 1] 秒之间。");
                }

                this.fixedTimestepSeconds = value;
            }
        }

        /// <summary>
        /// 最多运行的帧数，0 表示不限制。
        /// <para>
        /// 该上限用于无窗口批处理、自动化测试与基准测量：
        /// 没有用户关闭窗口的动作时，由它来决定循环何时自然结束。
        /// </para>
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">赋值为负数时抛出。</exception>
        public int MaxFrames
        {
            get
            {
                return this.maxFrames;
            }

            set
            {
                if (value < 0)
                {
                    throw new ArgumentOutOfRangeException(nameof(this.MaxFrames), value, "最大帧数不能为负数，0 表示不限制。");
                }

                this.maxFrames = value;
            }
        }

        /// <summary>
        /// 执行一次整体校验，在任何平台资源被创建之前调用。
        /// <para>
        /// 各属性在赋值时已做过范围检查，这里作为最后一道防线，
        /// 防止通过反射或其他方式绕过访问器写入非法值。
        /// </para>
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">存在非法取值时抛出。</exception>
        public void Validate()
        {
            if (string.IsNullOrWhiteSpace(this.title))
            {
                throw new ArgumentOutOfRangeException(nameof(this.Title), "窗口标题不能为空或纯空白。");
            }

            if (this.width < MinWindowSize || this.width > MaxWindowSize)
            {
                throw new ArgumentOutOfRangeException(nameof(this.Width), this.width, "窗口宽度必须在 1..16384 之间。");
            }

            if (this.height < MinWindowSize || this.height > MaxWindowSize)
            {
                throw new ArgumentOutOfRangeException(nameof(this.Height), this.height, "窗口高度必须在 1..16384 之间。");
            }

            if (this.fixedTimestepSeconds <= 0.0 || this.fixedTimestepSeconds > 1.0)
            {
                throw new ArgumentOutOfRangeException(nameof(this.FixedTimestepSeconds), this.fixedTimestepSeconds, "固定步长必须在 (0, 1] 秒之间。");
            }

            if (this.maxFrames < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(this.MaxFrames), this.maxFrames, "最大帧数不能为负数，0 表示不限制。");
            }
        }
    }
}