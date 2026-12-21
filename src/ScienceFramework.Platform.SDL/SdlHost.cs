using System;
using System.Globalization;
using System.Numerics;
using System.Runtime.InteropServices;
using SDL;
using ScienceFramework.Core;
using ScienceFramework.Core.Events;

namespace ScienceFramework.Platform.SDL
{
    /// <summary>
    /// 基于 SDL 的应用宿主：负责初始化 SDL、创建窗口、泵事件与呈现。
    /// <para>
    /// 本里程碑（M1 步骤 10）只实现窗口与事件；渲染器在步骤 11 接入，
    /// 因此 <see cref="Present"/> 目前只负责更新标题栏帧率。
    /// </para>
    /// <para>
    /// 垂直同步配置暂不生效：它属于渲染器属性，将在步骤 11 中应用。
    /// </para>
    /// </summary>
    public sealed unsafe class SdlHost : IApplicationHost
    {
        /// <summary>标题栏帧率的刷新间隔（秒）。</summary>
        private const double TitleRefreshIntervalSeconds = 0.5;

        private bool sdlInitialized;
        private SdlWindow? window;
        private SdlRenderer? renderer;
        private readonly InputState input = new InputState();
        private readonly EventBus eventBus = new EventBus();
        private readonly TextInputState textInput = new TextInputState();
        private string baseTitle;
        private double titleElapsedSeconds;

        /// <summary>
        /// 创建宿主。此时尚未初始化 SDL，窗口在 <see cref="Initialize"/> 中创建。
        /// </summary>
        public SdlHost()
        {
            this.baseTitle = string.Empty;
            this.titleElapsedSeconds = 0.0;
        }

        /// <summary>
        /// 当前窗口；初始化完成前为 null。应用可用它查询尺寸与 DPI。
        /// </summary>
        public IWindow? Window
        {
            get
            {
                return this.window;
            }
        }

        /// <summary>
        /// 当前渲染器。初始化完成后可用；在此之前的访问会抛异常。
        /// </summary>
        /// <exception cref="InvalidOperationException">尚未初始化时抛出。</exception>
        public IRenderer Renderer
        {
            get
            {
                SdlRenderer? current = this.renderer;
                if (current == null)
                {
                    throw new InvalidOperationException("渲染器只在 Initialize 之后可用。");
                }

                return current;
            }
        }

        /// <summary>每帧的输入快照，由 PumpEvents 更新。</summary>
        public InputState Input
        {
            get
            {
                return this.input;
            }
        }

        /// <summary>事件总线：PumpEvents 期间同步派发输入与窗口事件。</summary>
        public EventBus EventBus
        {
            get
            {
                return this.eventBus;
            }
        }

        /// <summary>文本输入状态：输入法预编辑串、选区与候选词。</summary>
        public TextInputState TextInput
        {
            get
            {
                return this.textInput;
            }
        }

        /// <summary>
        /// 初始化 SDL 视频子系统并创建窗口。
        /// </summary>
        /// <param name="config">已校验的应用配置。</param>
        /// <exception cref="InvalidOperationException">SDL 初始化失败时抛出。</exception>
        public void Initialize(AppConfig config)
        {
            bool initOk = SDL3.SDL_Init(SDL_InitFlags.SDL_INIT_VIDEO | SDL_InitFlags.SDL_INIT_EVENTS);
            if (initOk == false)
            {
                throw new InvalidOperationException("SDL 初始化失败：" + SDL3.SDL_GetError());
            }

            this.sdlInitialized = true;
            this.baseTitle = config.Title;

            try
            {
                this.window = new SdlWindow(config);
                this.renderer = new SdlRenderer(this.window, config.VSync);
            }
            catch (Exception)
            {
                if (this.renderer != null)
                {
                    this.renderer.Dispose();
                    this.renderer = null;
                }

                if (this.window != null)
                {
                    this.window.Dispose();
                    this.window = null;
                }

                SDL3.SDL_Quit();
                this.sdlInitialized = false;
                throw;
            }
        }

        /// <summary>
        /// 取出全部待处理事件并交给窗口处理。非阻塞。
        /// </summary>
        public void PumpEvents()
        {
            this.input.BeginFrame();
            this.textInput.BeginFrame();
            if (this.window == null)
            {
                return;
            }

            SDL_Event windowEvent;
            while (true)
            {
                bool hasEvent = SDL3.SDL_PollEvent(&windowEvent);
                if (hasEvent == false)
                {
                    break;
                }

                this.window.HandleEvent(windowEvent);
                this.HandleInputEvent(windowEvent);
            }
        }

        /// <summary>用户是否已请求关闭窗口。</summary>
        public bool IsExitRequested
        {
            get
            {
                if (this.window == null)
                {
                    return false;
                }

                return this.window.IsCloseRequested;
            }
        }

        /// <summary>
        /// 呈现一帧。步骤 10 尚无渲染器，只按固定间隔把帧率写入标题栏。
        /// </summary>
        /// <param name="time">本帧的时间信息。</param>
        public void Present(FrameTime time)
        {
            if (this.window == null)
            {
                return;
            }

            if (this.renderer != null)
            {
                this.renderer.EndFrame();
            }

            this.titleElapsedSeconds = this.titleElapsedSeconds + time.DeltaSeconds;
            if (this.titleElapsedSeconds < TitleRefreshIntervalSeconds)
            {
                return;
            }

            this.titleElapsedSeconds = 0.0;
            string frameRate = time.FramesPerSecond.ToString("F1", CultureInfo.InvariantCulture);
            this.window.SetTitle(this.baseTitle + "  |  " + frameRate + " FPS");
        }

        /// <summary>
        /// 把输入相关事件写入 <see cref="Input"/>。非输入事件直接忽略。
        /// </summary>
        /// <param name="windowEvent">事件副本。</param>
        private void HandleInputEvent(SDL_Event windowEvent)
        {
            uint eventType = windowEvent.type;

            if (eventType == (uint)SDL_EventType.SDL_EVENT_KEY_DOWN)
            {
                KeyCode pressedKey = MapKey(windowEvent.key.scancode);
                this.input.SetKey(pressedKey, true);

                if (pressedKey != KeyCode.Unknown)
                {
                    bool isRepeat = windowEvent.key.repeat;
                    this.eventBus.Publish(new KeyPressedEvent(pressedKey, isRepeat, this.input.Modifiers));
                }
                return;
            }

            if (eventType == (uint)SDL_EventType.SDL_EVENT_KEY_UP)
            {
                KeyCode releasedKey = MapKey(windowEvent.key.scancode);
                this.input.SetKey(releasedKey, false);

                if (releasedKey != KeyCode.Unknown)
                {
                    this.eventBus.Publish(new KeyReleasedEvent(releasedKey, this.input.Modifiers));
                }
                return;
            }

            if (eventType == (uint)SDL_EventType.SDL_EVENT_MOUSE_MOTION)
            {
                this.input.SetMousePosition(new Vector2(windowEvent.motion.x, windowEvent.motion.y));
                Vector2 motionDelta = new Vector2(windowEvent.motion.xrel, windowEvent.motion.yrel);
                this.input.AddMouseDelta(motionDelta);
                this.eventBus.Publish(new MouseMovedEvent(new Vector2(windowEvent.motion.x, windowEvent.motion.y), motionDelta));
                return;
            }

            if (eventType == (uint)SDL_EventType.SDL_EVENT_MOUSE_BUTTON_DOWN || eventType == (uint)SDL_EventType.SDL_EVENT_MOUSE_BUTTON_UP)
            {
                MouseButton button;
                if (TryMapMouseButton(windowEvent.button.button, out button))
                {
                    bool isDown = eventType == (uint)SDL_EventType.SDL_EVENT_MOUSE_BUTTON_DOWN;
                    this.input.SetMouseButton(button, isDown);
                    Vector2 buttonPosition = new Vector2(windowEvent.button.x, windowEvent.button.y);
                    this.eventBus.Publish(new MouseButtonEvent(button, isDown, buttonPosition));
                }

                return;
            }

            if (eventType == (uint)SDL_EventType.SDL_EVENT_MOUSE_WHEEL)
            {
                this.input.AddWheelDelta(windowEvent.wheel.y);
                this.eventBus.Publish(new MouseWheelEvent(windowEvent.wheel.y, new Vector2(windowEvent.wheel.mouse_x, windowEvent.wheel.mouse_y)));
                return;
            }

            if (eventType == (uint)SDL_EventType.SDL_EVENT_WINDOW_FOCUS_GAINED)
            {
                this.input.SetKeyboardFocus(true);
                this.eventBus.Publish(new WindowFocusChangedEvent(true));

                if (this.window != null)
                {
                    SDL3.SDL_StartTextInput(this.window.Handle);
                }
                return;
            }

            if (eventType == (uint)SDL_EventType.SDL_EVENT_TEXT_INPUT)
            {
                string? committedText = Marshal.PtrToStringUTF8((IntPtr)windowEvent.text.text);
                if (committedText != null && committedText.Length > 0)
                {
                    this.textInput.Clear();
                    this.textInput.AppendCommittedText(committedText);
                    this.eventBus.Publish(new TextInputEvent(committedText));
                }

                return;
            }

            if (eventType == (uint)SDL_EventType.SDL_EVENT_TEXT_EDITING)
            {
                string? editingText = Marshal.PtrToStringUTF8((IntPtr)windowEvent.edit.text);
                string effectiveText = string.Empty;
                if (editingText != null)
                {
                    effectiveText = editingText;
                }

                this.textInput.SetComposition(effectiveText, windowEvent.edit.start, windowEvent.edit.length);
                this.eventBus.Publish(new TextEditingEvent(effectiveText, windowEvent.edit.start, windowEvent.edit.length));
                return;
            }

            if (eventType == (uint)SDL_EventType.SDL_EVENT_TEXT_EDITING_CANDIDATES)
            {
                int candidateCount = windowEvent.edit_candidates.num_candidates;
                string[] candidates = new string[candidateCount];

                for (int index = 0; index < candidateCount; index++)
                {
                    IntPtr pointer = (IntPtr)windowEvent.edit_candidates.candidates[index];
                    string? candidate = Marshal.PtrToStringUTF8(pointer);
                    if (candidate != null)
                    {
                        candidates[index] = candidate;
                    }
                    else
                    {
                        candidates[index] = string.Empty;
                    }
                }

                this.textInput.SetCandidates(candidates, windowEvent.edit_candidates.selected_candidate);
                this.eventBus.Publish(new TextEditingCandidatesEvent(candidates, windowEvent.edit_candidates.selected_candidate));
                return;
            }


            if (eventType == (uint)SDL_EventType.SDL_EVENT_WINDOW_RESIZED)
            {
                if (this.window != null)
                {
                    this.eventBus.Publish(new WindowResizedEvent(this.window.Width, this.window.Height));
                }

                return;
            }

            if (eventType == (uint)SDL_EventType.SDL_EVENT_DROP_FILE)
            {
                string? droppedPath = Marshal.PtrToStringUTF8((IntPtr)windowEvent.drop.data);
                if (droppedPath != null)
                {
                    string[] paths = new string[] { droppedPath };
                    Vector2 dropPosition = new Vector2(windowEvent.drop.x, windowEvent.drop.y);
                    this.eventBus.Publish(new FilesDroppedEvent(paths, dropPosition));
                }

                return;
            }

            if (eventType == (uint)SDL_EventType.SDL_EVENT_WINDOW_FOCUS_LOST)
            {
                this.input.SetKeyboardFocus(false);
                this.eventBus.Publish(new WindowFocusChangedEvent(false));

                if (this.window != null)
                {
                    SDL3.SDL_StopTextInput(this.window.Handle);
                }
                this.input.ReleaseAllKeys();
                return;
            }

            if (eventType == (uint)SDL_EventType.SDL_EVENT_WINDOW_MOUSE_ENTER)
            {
                this.input.SetMouseFocus(true);
                return;
            }

            if (eventType == (uint)SDL_EventType.SDL_EVENT_WINDOW_MOUSE_LEAVE)
            {
                this.input.SetMouseFocus(false);
            }
        }

        /// <summary>
        /// 把 SDL 扫描码映射为框架按键。未知按键返回 <see cref="KeyCode.Unknown"/>。
        /// </summary>
        /// <param name="scancode">SDL 扫描码。</param>
        /// <returns>框架按键。</returns>
        private static KeyCode MapKey(SDL_Scancode scancode)
        {
            switch (scancode)
            {                case SDL_Scancode.SDL_SCANCODE_A: return KeyCode.A;
                case SDL_Scancode.SDL_SCANCODE_B: return KeyCode.B;
                case SDL_Scancode.SDL_SCANCODE_C: return KeyCode.C;
                case SDL_Scancode.SDL_SCANCODE_D: return KeyCode.D;
                case SDL_Scancode.SDL_SCANCODE_E: return KeyCode.E;
                case SDL_Scancode.SDL_SCANCODE_F: return KeyCode.F;
                case SDL_Scancode.SDL_SCANCODE_G: return KeyCode.G;
                case SDL_Scancode.SDL_SCANCODE_H: return KeyCode.H;
                case SDL_Scancode.SDL_SCANCODE_I: return KeyCode.I;
                case SDL_Scancode.SDL_SCANCODE_J: return KeyCode.J;
                case SDL_Scancode.SDL_SCANCODE_K: return KeyCode.K;
                case SDL_Scancode.SDL_SCANCODE_L: return KeyCode.L;
                case SDL_Scancode.SDL_SCANCODE_M: return KeyCode.M;
                case SDL_Scancode.SDL_SCANCODE_N: return KeyCode.N;
                case SDL_Scancode.SDL_SCANCODE_O: return KeyCode.O;
                case SDL_Scancode.SDL_SCANCODE_P: return KeyCode.P;
                case SDL_Scancode.SDL_SCANCODE_Q: return KeyCode.Q;
                case SDL_Scancode.SDL_SCANCODE_R: return KeyCode.R;
                case SDL_Scancode.SDL_SCANCODE_S: return KeyCode.S;
                case SDL_Scancode.SDL_SCANCODE_T: return KeyCode.T;
                case SDL_Scancode.SDL_SCANCODE_U: return KeyCode.U;
                case SDL_Scancode.SDL_SCANCODE_V: return KeyCode.V;
                case SDL_Scancode.SDL_SCANCODE_W: return KeyCode.W;
                case SDL_Scancode.SDL_SCANCODE_X: return KeyCode.X;
                case SDL_Scancode.SDL_SCANCODE_Y: return KeyCode.Y;
                case SDL_Scancode.SDL_SCANCODE_Z: return KeyCode.Z;
                case SDL_Scancode.SDL_SCANCODE_0: return KeyCode.D0;
                case SDL_Scancode.SDL_SCANCODE_1: return KeyCode.D1;
                case SDL_Scancode.SDL_SCANCODE_2: return KeyCode.D2;
                case SDL_Scancode.SDL_SCANCODE_3: return KeyCode.D3;
                case SDL_Scancode.SDL_SCANCODE_4: return KeyCode.D4;
                case SDL_Scancode.SDL_SCANCODE_5: return KeyCode.D5;
                case SDL_Scancode.SDL_SCANCODE_6: return KeyCode.D6;
                case SDL_Scancode.SDL_SCANCODE_7: return KeyCode.D7;
                case SDL_Scancode.SDL_SCANCODE_8: return KeyCode.D8;
                case SDL_Scancode.SDL_SCANCODE_9: return KeyCode.D9;
                case SDL_Scancode.SDL_SCANCODE_ESCAPE: return KeyCode.Escape;
                case SDL_Scancode.SDL_SCANCODE_RETURN: return KeyCode.Enter;
                case SDL_Scancode.SDL_SCANCODE_TAB: return KeyCode.Tab;
                case SDL_Scancode.SDL_SCANCODE_BACKSPACE: return KeyCode.Backspace;
                case SDL_Scancode.SDL_SCANCODE_SPACE: return KeyCode.Space;
                case SDL_Scancode.SDL_SCANCODE_LEFT: return KeyCode.Left;
                case SDL_Scancode.SDL_SCANCODE_RIGHT: return KeyCode.Right;
                case SDL_Scancode.SDL_SCANCODE_UP: return KeyCode.Up;
                case SDL_Scancode.SDL_SCANCODE_DOWN: return KeyCode.Down;
                case SDL_Scancode.SDL_SCANCODE_HOME: return KeyCode.Home;
                case SDL_Scancode.SDL_SCANCODE_END: return KeyCode.End;
                case SDL_Scancode.SDL_SCANCODE_PAGEUP: return KeyCode.PageUp;
                case SDL_Scancode.SDL_SCANCODE_PAGEDOWN: return KeyCode.PageDown;
                case SDL_Scancode.SDL_SCANCODE_INSERT: return KeyCode.Insert;
                case SDL_Scancode.SDL_SCANCODE_DELETE: return KeyCode.Delete;
                case SDL_Scancode.SDL_SCANCODE_LSHIFT: return KeyCode.LeftShift;
                case SDL_Scancode.SDL_SCANCODE_RSHIFT: return KeyCode.RightShift;
                case SDL_Scancode.SDL_SCANCODE_LCTRL: return KeyCode.LeftControl;
                case SDL_Scancode.SDL_SCANCODE_RCTRL: return KeyCode.RightControl;
                case SDL_Scancode.SDL_SCANCODE_LALT: return KeyCode.LeftAlt;
                case SDL_Scancode.SDL_SCANCODE_RALT: return KeyCode.RightAlt;
                case SDL_Scancode.SDL_SCANCODE_F1: return KeyCode.F1;
                case SDL_Scancode.SDL_SCANCODE_F2: return KeyCode.F2;
                case SDL_Scancode.SDL_SCANCODE_F3: return KeyCode.F3;
                case SDL_Scancode.SDL_SCANCODE_F4: return KeyCode.F4;
                case SDL_Scancode.SDL_SCANCODE_F5: return KeyCode.F5;
                case SDL_Scancode.SDL_SCANCODE_F6: return KeyCode.F6;
                case SDL_Scancode.SDL_SCANCODE_F7: return KeyCode.F7;
                case SDL_Scancode.SDL_SCANCODE_F8: return KeyCode.F8;
                case SDL_Scancode.SDL_SCANCODE_F9: return KeyCode.F9;
                case SDL_Scancode.SDL_SCANCODE_F10: return KeyCode.F10;
                case SDL_Scancode.SDL_SCANCODE_F11: return KeyCode.F11;
                case SDL_Scancode.SDL_SCANCODE_F12: return KeyCode.F12;
                default: return KeyCode.Unknown;
            }
        }

        /// <summary>
        /// 把 SDL 按钮编号映射为框架鼠标按键。
        /// </summary>
        /// <param name="button">SDL 按钮编号。</param>
        /// <param name="mapped">映射结果。</param>
        /// <returns>映射成功时为 true。</returns>
        private static bool TryMapMouseButton(byte button, out MouseButton mapped)
        {
            switch (button)
            {
                case 1: mapped = MouseButton.Left; return true;
                case 2: mapped = MouseButton.Middle; return true;
                case 3: mapped = MouseButton.Right; return true;
                case 4: mapped = MouseButton.X1; return true;
                case 5: mapped = MouseButton.X2; return true;
                default: mapped = MouseButton.Left; return false;
            }
        }

        /// <summary>
        /// 销毁窗口并关闭 SDL。重复调用安全。
        /// </summary>
        public void Shutdown()
        {
            if (this.renderer != null)
            {
                this.renderer.Dispose();
                this.renderer = null;
            }

            if (this.window != null)
            {
                this.window.Dispose();
                this.window = null;
            }

            if (this.sdlInitialized)
            {
                SDL3.SDL_Quit();
                this.sdlInitialized = false;
            }
        }
    }
}
