using System;
using ScienceFramework.Core;

namespace ScienceFramework.Input
{
    /// <summary>
    /// 一个具体的输入绑定：按键或鼠标事件加上修饰键。
    /// <para>
    /// 值类型，可直接作为字典键；相等性由种类、具体按键与修饰键共同决定。
    /// </para>
    /// </summary>
    public readonly struct InputBinding : IEquatable<InputBinding>
    {
        /// <summary>绑定种类。</summary>
        public readonly InputBindingKind Kind;

        /// <summary>键盘按键；仅在 <see cref="Kind"/> 为 Key 时有效。</summary>
        public readonly KeyCode Key;

        /// <summary>鼠标按键；仅在 <see cref="Kind"/> 为 MouseButton 时有效。</summary>
        public readonly MouseButton Button;

        /// <summary>要求同时按住的修饰键。</summary>
        public readonly KeyModifiers Modifiers;

        private InputBinding(InputBindingKind kind, KeyCode key, MouseButton button, KeyModifiers modifiers)
        {
            this.Kind = kind;
            this.Key = key;
            this.Button = button;
            this.Modifiers = modifiers;
        }

        /// <summary>
        /// 创建键盘绑定。
        /// </summary>
        /// <param name="key">按键。</param>
        /// <param name="modifiers">要求按住的修饰键。</param>
        /// <returns>绑定。</returns>
        public static InputBinding FromKey(KeyCode key, KeyModifiers modifiers)
        {
            return new InputBinding(InputBindingKind.Key, key, MouseButton.Left, modifiers);
        }

        /// <summary>
        /// 创建鼠标按键绑定。
        /// </summary>
        /// <param name="button">鼠标按键。</param>
        /// <param name="modifiers">要求按住的修饰键（当前鼠标事件不带修饰键，通常为 None）。</param>
        /// <returns>绑定。</returns>
        public static InputBinding FromMouseButton(MouseButton button, KeyModifiers modifiers)
        {
            return new InputBinding(InputBindingKind.MouseButton, KeyCode.Unknown, button, modifiers);
        }

        /// <summary>
        /// 创建滚轮绑定。
        /// </summary>
        /// <param name="up">true 表示向上滚动。</param>
        /// <returns>绑定。</returns>
        public static InputBinding CreateWheel(bool up)
        {
            InputBindingKind kind = InputBindingKind.WheelDown;
            if (up)
            {
                kind = InputBindingKind.WheelUp;
            }

            return new InputBinding(kind, KeyCode.Unknown, MouseButton.Left, KeyModifiers.None);
        }

        /// <summary>判断两个绑定是否相同。</summary>
        /// <param name="other">另一个绑定。</param>
        /// <returns>相同时为 true。</returns>
        public bool Equals(InputBinding other)
        {
            return this.Kind == other.Kind
                && this.Key == other.Key
                && this.Button == other.Button
                && this.Modifiers == other.Modifiers;
        }

        /// <summary>判断与任意对象是否相等。</summary>
        /// <param name="obj">待比较对象。</param>
        /// <returns>类型与内容都相同时为 true。</returns>
        public override bool Equals(object? obj)
        {
            if (obj == null)
            {
                return false;
            }

            if (obj.GetType() != typeof(InputBinding))
            {
                return false;
            }

            InputBinding other = (InputBinding)obj;
            return this.Equals(other);
        }

        /// <summary>计算哈希值。</summary>
        /// <returns>哈希值。</returns>
        public override int GetHashCode()
        {
            return HashCode.Combine(this.Kind, this.Key, this.Button, this.Modifiers);
        }

        /// <summary>返回便于调试的文本。</summary>
        /// <returns>形如 Key:A+Shift 的字符串。</returns>
        public override string ToString()
        {
            if (this.Kind == InputBindingKind.Key)
            {
                return "Key:" + this.Key.ToString() + (this.Modifiers == KeyModifiers.None ? string.Empty : "+" + this.Modifiers.ToString());
            }

            if (this.Kind == InputBindingKind.MouseButton)
            {
                return "Mouse:" + this.Button.ToString();
            }

            return this.Kind == InputBindingKind.WheelUp ? "Wheel:Up" : "Wheel:Down";
        }
    }
}
