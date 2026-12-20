using System;

namespace ScienceFramework.Core
{
    /// <summary>
    /// 修饰键状态，可组合。
    /// </summary>
    [Flags]
    public enum KeyModifiers
    {
        /// <summary>没有修饰键按下。</summary>
        None = 0,

        /// <summary>Shift 按下（左或右）。</summary>
        Shift = 1,

        /// <summary>Ctrl 按下（左或右）。</summary>
        Control = 2,

        /// <summary>Alt 按下（左或右）。</summary>
        Alt = 4,

        /// <summary>Windows / Command 键按下。</summary>
        Super = 8
    }
}