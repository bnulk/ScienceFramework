using System.Collections.Generic;
using System.Numerics;

namespace ScienceFramework.Core
{
    /// <summary>
    /// 每帧的输入快照：按键、鼠标、修饰键与窗口焦点。
    /// <para>
    /// 帧边界由宿主驱动：<see cref="BeginFrame"/> 清空本帧的瞬时量（按下、松开、滚轮、位移），
    /// 随后事件填充状态，应用在 <c>OnUpdate</c> / <c>OnRender</c> 中只读查询。
    /// 这样"是否按下"与"这一帧是否刚按下"是两种不同的问题，暴露为两组方法。
    /// </para>
    /// <para>
    /// 状态存储复用集合对象，每帧只 <c>Clear</c> 不重新分配，避免输入线程产生垃圾。
    /// 约定只在主线程访问。
    /// </para>
    /// </summary>
    public sealed class InputState
    {
        private readonly HashSet<KeyCode> keysDown;
        private readonly HashSet<KeyCode> keysPressed;
        private readonly HashSet<KeyCode> keysReleased;
        private readonly HashSet<MouseButton> buttonsDown;
        private readonly HashSet<MouseButton> buttonsPressed;
        private readonly HashSet<MouseButton> buttonsReleased;

        private Vector2 mousePosition;
        private Vector2 mouseDelta;
        private float wheelDelta;
        private bool keyboardFocus;
        private bool mouseFocus;

        /// <summary>
        /// 创建一份空状态：没有按键、鼠标在原点、无焦点。
        /// </summary>
        public InputState()
        {
            this.keysDown = new HashSet<KeyCode>();
            this.keysPressed = new HashSet<KeyCode>();
            this.keysReleased = new HashSet<KeyCode>();
            this.buttonsDown = new HashSet<MouseButton>();
            this.buttonsPressed = new HashSet<MouseButton>();
            this.buttonsReleased = new HashSet<MouseButton>();
            this.mousePosition = Vector2.Zero;
            this.mouseDelta = Vector2.Zero;
            this.wheelDelta = 0.0f;
            this.keyboardFocus = false;
            this.mouseFocus = false;
        }

        /// <summary>
        /// 开始新的一帧：清空瞬时状态（按下/松开/滚轮/位移），保留持续的按下状态。
        /// 由宿主在泵事件之前调用。
        /// </summary>
        public void BeginFrame()
        {
            this.keysPressed.Clear();
            this.keysReleased.Clear();
            this.buttonsPressed.Clear();
            this.buttonsReleased.Clear();
            this.mouseDelta = Vector2.Zero;
            this.wheelDelta = 0.0f;
        }

        /// <summary>某个按键当前是否按住。</summary>
        /// <param name="key">按键。</param>
        /// <returns>按住时为 true。</returns>
        public bool IsKeyDown(KeyCode key)
        {
            return this.keysDown.Contains(key);
        }

        /// <summary>某个按键是否在本帧被按下（仅本帧为 true）。</summary>
        /// <param name="key">按键。</param>
        /// <returns>本帧刚按下时为 true。</returns>
        public bool WasKeyPressed(KeyCode key)
        {
            return this.keysPressed.Contains(key);
        }

        /// <summary>某个按键是否在本帧被松开（仅本帧为 true）。</summary>
        /// <param name="key">按键。</param>
        /// <returns>本帧刚松开时为 true。</returns>
        public bool WasKeyReleased(KeyCode key)
        {
            return this.keysReleased.Contains(key);
        }

        /// <summary>当前修饰键组合。</summary>
        public KeyModifiers Modifiers
        {
            get
            {
                KeyModifiers modifiers = KeyModifiers.None;

                if (this.keysDown.Contains(KeyCode.LeftShift) || this.keysDown.Contains(KeyCode.RightShift))
                {
                    modifiers = modifiers | KeyModifiers.Shift;
                }

                if (this.keysDown.Contains(KeyCode.LeftControl) || this.keysDown.Contains(KeyCode.RightControl))
                {
                    modifiers = modifiers | KeyModifiers.Control;
                }

                if (this.keysDown.Contains(KeyCode.LeftAlt) || this.keysDown.Contains(KeyCode.RightAlt))
                {
                    modifiers = modifiers | KeyModifiers.Alt;
                }

                return modifiers;
            }
        }

        /// <summary>鼠标位置（窗口逻辑像素，左上角为原点）。</summary>
        public Vector2 MousePosition
        {
            get
            {
                return this.mousePosition;
            }
        }

        /// <summary>本帧鼠标位移（逻辑像素）；帧开始时归零。</summary>
        public Vector2 MouseDelta
        {
            get
            {
                return this.mouseDelta;
            }
        }

        /// <summary>本帧滚轮增量；向上为正。帧开始时归零。</summary>
        public float WheelDelta
        {
            get
            {
                return this.wheelDelta;
            }
        }

        /// <summary>某个鼠标按键当前是否按住。</summary>
        /// <param name="button">按键。</param>
        /// <returns>按住时为 true。</returns>
        public bool IsMouseButtonDown(MouseButton button)
        {
            return this.buttonsDown.Contains(button);
        }

        /// <summary>某个鼠标按键是否在本帧被按下。</summary>
        /// <param name="button">按键。</param>
        /// <returns>本帧刚按下时为 true。</returns>
        public bool WasMouseButtonPressed(MouseButton button)
        {
            return this.buttonsPressed.Contains(button);
        }

        /// <summary>某个鼠标按键是否在本帧被松开。</summary>
        /// <param name="button">按键。</param>
        /// <returns>本帧刚松开时为 true。</returns>
        public bool WasMouseButtonReleased(MouseButton button)
        {
            return this.buttonsReleased.Contains(button);
        }

        /// <summary>窗口当前是否拥有键盘焦点。</summary>
        public bool HasKeyboardFocus
        {
            get
            {
                return this.keyboardFocus;
            }
        }

        /// <summary>鼠标当前是否位于窗口内。</summary>
        public bool HasMouseFocus
        {
            get
            {
                return this.mouseFocus;
            }
        }

        /// <summary>
        /// 设置按键状态。由宿主在事件转换时调用。
        /// </summary>
        /// <param name="key">按键。</param>
        /// <param name="isDown">true 表示按下，false 表示松开。</param>
        public void SetKey(KeyCode key, bool isDown)
        {
            if (isDown)
            {
                if (this.keysDown.Add(key))
                {
                    this.keysPressed.Add(key);
                }

                return;
            }

            if (this.keysDown.Remove(key))
            {
                this.keysReleased.Add(key);
            }
        }

        /// <summary>
        /// 设置鼠标位置。由宿主在收到移动事件时调用。
        /// </summary>
        /// <param name="position">新的位置（逻辑像素）。</param>
        public void SetMousePosition(Vector2 position)
        {
            this.mousePosition = position;
        }

        /// <summary>
        /// 累加本帧鼠标位移。由宿主在收到移动事件时调用。
        /// </summary>
        /// <param name="delta">位移（逻辑像素）。</param>
        public void AddMouseDelta(Vector2 delta)
        {
            this.mouseDelta = this.mouseDelta + delta;
        }

        /// <summary>
        /// 累加本帧滚轮增量。由宿主在收到滚轮事件时调用。
        /// </summary>
        /// <param name="delta">增量，向上为正。</param>
        public void AddWheelDelta(float delta)
        {
            this.wheelDelta = this.wheelDelta + delta;
        }

        /// <summary>
        /// 设置鼠标按键状态。由宿主在事件转换时调用。
        /// </summary>
        /// <param name="button">按键。</param>
        /// <param name="isDown">true 表示按下，false 表示松开。</param>
        public void SetMouseButton(MouseButton button, bool isDown)
        {
            if (isDown)
            {
                if (this.buttonsDown.Add(button))
                {
                    this.buttonsPressed.Add(button);
                }

                return;
            }

            if (this.buttonsDown.Remove(button))
            {
                this.buttonsReleased.Add(button);
            }
        }

        /// <summary>
        /// 设置键盘焦点。失焦时应同时调用 <see cref="ReleaseAllKeys"/>，
        /// 否则切换窗口后按键会"卡住"。
        /// </summary>
        /// <param name="hasFocus">是否拥有焦点。</param>
        public void SetKeyboardFocus(bool hasFocus)
        {
            this.keyboardFocus = hasFocus;
        }

        /// <summary>设置鼠标是否位于窗口内。</summary>
        /// <param name="hasFocus">鼠标是否在窗口内。</param>
        public void SetMouseFocus(bool hasFocus)
        {
            this.mouseFocus = hasFocus;
        }

        /// <summary>
        /// 松开所有按键并记录为"本帧松开"。用于窗口失焦。
        /// </summary>
        public void ReleaseAllKeys()
        {
            foreach (KeyCode key in this.keysDown)
            {
                this.keysReleased.Add(key);
            }

            this.keysDown.Clear();
        }
    }
}