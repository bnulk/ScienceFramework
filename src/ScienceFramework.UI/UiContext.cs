using System;
using System.Collections.Generic;
using System.Numerics;
using ScienceFramework.Core;
using ScienceFramework.Graphics;

namespace ScienceFramework.UI
{
    /// <summary>
    /// 立即模式 UI 上下文：负责帧边界、稳定 id、热/活动状态、z 序、裁剪、
    /// DPI 缩放以及焦点和 Tab 导航。
    /// <para>
    /// 控件本身不保存交互状态。每帧通过 <see cref="Interact"/> 声明边界并取得
    /// <see cref="UiInteraction"/>；帧末保存当前拓扑，供下一帧鼠标命中和 Tab 导航使用。
    /// 这是立即模式中处理重叠与顺序的稳定做法。
    /// </para>
    /// <para>所有布局、边界和鼠标坐标使用屏幕逻辑像素；DPI 只用于尺寸换算。</para>
    /// <para>本类不是线程安全的，只允许在 UI 主线程使用。</para>
    /// </summary>
    public sealed class UiContext
    {
        /// <summary>id 哈希根。</summary>
        private const ulong RootId = 14695981039346656037UL;

        /// <summary>FNV-1a 64 位质数。</summary>
        private const ulong FnvPrime = 1099511628211UL;

        private readonly InputState input;
        private readonly Canvas canvas;
        private readonly RectF viewport;
        private readonly float dpiScale;
        private UiTheme theme;
        private readonly TextInputState textInput;
        private IClipboard clipboard;
        private readonly Stack<ulong> idStack;
        private readonly Stack<float> zStack;
        private readonly Stack<RectF> clipStack;
        private List<ItemRecord> previousItems;
        private List<ItemRecord> currentItems;
        private readonly HashSet<ulong> currentItemIds;
        private List<ulong> previousTabOrder;
        private List<ulong> currentTabOrder;
        private bool inFrame;
        private ulong hotId;
        private ulong activeId;
        private ulong focusedId;
        private ulong pressedId;
        private ulong releasedId;
        private ulong clickedId;
        private ulong activatedId;

        /// <summary>
        /// 创建 UI 上下文。
        /// </summary>
        /// <param name="canvas">绘制画布。</param>
        /// <param name="input">当前输入快照。</param>
        /// <param name="viewportSize">UI 视口逻辑尺寸。</param>
        /// <param name="dpiScale">DPI 缩放比例，必须大于 0。</param>
        /// <exception cref="ArgumentNullException">任一依赖为 null 时抛出。</exception>
        /// <exception cref="ArgumentOutOfRangeException">视口或 DPI 非法时抛出。</exception>
        public UiContext(Canvas canvas, InputState input, Vector2 viewportSize, float dpiScale)
            : this(canvas, input, viewportSize, dpiScale, UiTheme.Light, new TextInputState())
        {
        }

        /// <summary>
        /// 创建 UI 上下文并指定初始主题。
        /// </summary>
        /// <param name="canvas">绘制画布。</param>
        /// <param name="input">当前输入快照。</param>
        /// <param name="viewportSize">UI 视口逻辑尺寸。</param>
        /// <param name="dpiScale">DPI 缩放比例，必须大于 0。</param>
        /// <param name="theme">初始主题。</param>
        /// <exception cref="ArgumentNullException">任一依赖或主题为 null 时抛出。</exception>
        /// <exception cref="ArgumentOutOfRangeException">视口或 DPI 非法时抛出。</exception>
        public UiContext(Canvas canvas, InputState input, Vector2 viewportSize, float dpiScale, UiTheme theme)
            : this(canvas, input, viewportSize, dpiScale, theme, new TextInputState())
        {
        }

        /// <summary>
        /// 创建 UI 上下文，并注入平台宿主维护的文本输入状态。
        /// <para>
        /// 传入宿主实例后，输入法的预编辑与上屏文本才能直接进入文本框。
        /// 无窗口或测试环境可传入独立的 <see cref="TextInputState"/>。
        /// </para>
        /// </summary>
        /// <param name="canvas">绘制画布。</param>
        /// <param name="input">当前输入快照。</param>
        /// <param name="viewportSize">UI 视口逻辑尺寸。</param>
        /// <param name="dpiScale">DPI 缩放比例，必须大于 0。</param>
        /// <param name="theme">初始主题。</param>
        /// <param name="textInput">文本输入状态。</param>
        /// <exception cref="ArgumentNullException">任一依赖、主题或文本输入状态为 null 时抛出。</exception>
        /// <exception cref="ArgumentOutOfRangeException">视口或 DPI 非法时抛出。</exception>
        public UiContext(
            Canvas canvas,
            InputState input,
            Vector2 viewportSize,
            float dpiScale,
            UiTheme theme,
            TextInputState textInput)
        {
            if (canvas == null)
            {
                throw new ArgumentNullException(nameof(canvas));
            }

            if (input == null)
            {
                throw new ArgumentNullException(nameof(input));
            }

            if (viewportSize.X <= 0.0f || viewportSize.Y <= 0.0f)
            {
                throw new ArgumentOutOfRangeException(nameof(viewportSize), viewportSize, "UI 视口尺寸必须大于 0。");
            }

            if (dpiScale <= 0.0f)
            {
                throw new ArgumentOutOfRangeException(nameof(dpiScale), dpiScale, "DPI 缩放必须大于 0。");
            }

            if (theme == null)
            {
                throw new ArgumentNullException(nameof(theme));
            }

            if (textInput == null)
            {
                throw new ArgumentNullException(nameof(textInput));
            }

            this.canvas = canvas;
            this.input = input;
            this.viewport = new RectF(0.0f, 0.0f, viewportSize.X, viewportSize.Y);
            this.dpiScale = dpiScale;
            this.theme = theme;
            this.textInput = textInput;
            this.clipboard = NullClipboard.Instance;
            this.idStack = new Stack<ulong>();
            this.zStack = new Stack<float>();
            this.clipStack = new Stack<RectF>();
            this.previousItems = new List<ItemRecord>();
            this.currentItems = new List<ItemRecord>();
            this.currentItemIds = new HashSet<ulong>();
            this.previousTabOrder = new List<ulong>();
            this.currentTabOrder = new List<ulong>();
        }
        /// <summary>UI 视口逻辑尺寸。</summary>
        public Vector2 ViewportSize
        {
            get
            {
                return new Vector2(this.viewport.Width, this.viewport.Height);
            }
        }

        /// <summary>DPI 缩放比例。</summary>
        public float DpiScale
        {
            get
            {
                return this.dpiScale;
            }
        }

        /// <summary>当前 UI 主题。可在帧间切换以支持深色/浅色。</summary>
        /// <exception cref="ArgumentNullException">赋值为 null 时抛出。</exception>
        public UiTheme Theme
        {
            get
            {
                return this.theme;
            }

            set
            {
                if (value == null)
                {
                    throw new ArgumentNullException(nameof(this.Theme));
                }

                this.theme = value;
            }
        }

        /// <summary>当前输入快照，供控件读取键盘、鼠标和滚轮。</summary>
        public InputState Input
        {
            get
            {
                return this.input;
            }
        }

        /// <summary>文本输入状态，供 TextBox 读取 IME 预编辑与上屏文本。</summary>
        public TextInputState TextInput
        {
            get
            {
                return this.textInput;
            }
        }

        /// <summary>文本剪贴板；默认使用 NullClipboard，可在应用启动时替换。</summary>
        /// <exception cref="ArgumentNullException">赋值为 null 时抛出。</exception>
        public IClipboard Clipboard
        {
            get
            {
                return this.clipboard;
            }

            set
            {
                if (value == null)
                {
                    throw new ArgumentNullException(nameof(this.Clipboard));
                }

                this.clipboard = value;
            }
        }

        /// <summary>是否处于 BeginFrame/EndFrame 之间。</summary>
        public bool IsInFrame
        {
            get
            {
                return this.inFrame;
            }
        }

        /// <summary>当前 id 栈顶值。</summary>
        /// <exception cref="InvalidOperationException">不在帧内时抛出。</exception>
        public ulong CurrentId
        {
            get
            {
                this.EnsureInFrame();
                return this.idStack.Peek();
            }
        }

        /// <summary>当前生效的裁剪矩形。</summary>
        /// <exception cref="InvalidOperationException">不在帧内时抛出。</exception>
        public RectF CurrentClip
        {
            get
            {
                this.EnsureInFrame();
                return this.clipStack.Peek();
            }
        }

        /// <summary>当前 z 值。</summary>
        /// <exception cref="InvalidOperationException">不在帧内时抛出。</exception>
        public float CurrentZ
        {
            get
            {
                this.EnsureInFrame();
                return this.zStack.Peek();
            }
        }

        /// <summary>本帧 hot id，没有悬停项时为 0。</summary>
        public ulong HotId
        {
            get
            {
                return this.hotId;
            }
        }

        /// <summary>当前 active id，没有按下保持项时为 0。</summary>
        public ulong ActiveId
        {
            get
            {
                return this.activeId;
            }
        }

        /// <summary>当前键盘焦点 id，没有焦点时为 0。</summary>
        public ulong FocusedId
        {
            get
            {
                return this.focusedId;
            }
        }

        /// <summary>
        /// 开始新的 UI 帧。会重置画布变换和裁剪、id/z/裁剪栈以及本帧交互快照。
        /// </summary>
        /// <exception cref="InvalidOperationException">上一帧尚未结束时抛出。</exception>
        public void BeginFrame()
        {
            if (this.inFrame)
            {
                throw new InvalidOperationException("UI 帧已经开始。");
            }

            this.inFrame = true;
            this.idStack.Clear();
            this.idStack.Push(RootId);
            this.zStack.Clear();
            this.zStack.Push(0.0f);
            this.clipStack.Clear();
            this.clipStack.Push(this.viewport);
            this.currentItems.Clear();
            this.currentItemIds.Clear();
            this.currentTabOrder.Clear();
            this.hotId = 0;
            this.pressedId = 0;
            this.releasedId = 0;
            this.clickedId = 0;
            this.activatedId = 0;

            this.canvas.Reset();
            this.canvas.PushClip(this.viewport);
            this.UpdateInteractionState();
        }

        /// <summary>
        /// 结束 UI 帧。要求 id、z、裁剪栈都已恢复到根状态。
        /// </summary>
        /// <exception cref="InvalidOperationException">不在帧内或栈未平衡时抛出。</exception>
        public void EndFrame()
        {
            this.EnsureInFrame();
            if (this.idStack.Count != 1)
            {
                throw new InvalidOperationException("UI id 栈未平衡，缺少 PopId。");
            }

            if (this.zStack.Count != 1)
            {
                throw new InvalidOperationException("UI z 栈未平衡，缺少 PopZ。");
            }

            if (this.clipStack.Count != 1)
            {
                throw new InvalidOperationException("UI 裁剪栈未平衡，缺少 PopClip。");
            }

            this.canvas.PopClip();
            this.canvas.Reset();

            List<ItemRecord> itemSwap = this.previousItems;
            this.previousItems = this.currentItems;
            this.currentItems = itemSwap;
            this.currentItems.Clear();
            this.currentItemIds.Clear();

            List<ulong> tabSwap = this.previousTabOrder;
            this.previousTabOrder = this.currentTabOrder;
            this.currentTabOrder = tabSwap;
            this.currentTabOrder.Clear();

            if (this.focusedId != 0 && this.previousTabOrder.Contains(this.focusedId) == false)
            {
                this.focusedId = 0;
            }

            this.inFrame = false;
        }
        /// <summary>
        /// 把逻辑尺寸乘 DPI 缩放转换为物理像素尺寸。
        /// </summary>
        /// <param name="logicalValue">逻辑值。</param>
        /// <returns>物理值。</returns>
        public float Scale(float logicalValue)
        {
            return logicalValue * this.dpiScale;
        }

        /// <summary>把逻辑坐标转换为物理像素坐标。</summary>
        /// <param name="logicalPosition">逻辑坐标。</param>
        /// <returns>物理坐标。</returns>
        public Vector2 LogicalToPixel(Vector2 logicalPosition)
        {
            return logicalPosition * this.dpiScale;
        }

        /// <summary>把物理像素坐标转换为逻辑坐标。</summary>
        /// <param name="pixelPosition">物理坐标。</param>
        /// <returns>逻辑坐标。</returns>
        public Vector2 PixelToLogical(Vector2 pixelPosition)
        {
            return pixelPosition / this.dpiScale;
        }

        /// <summary>压入字符串 id 段。</summary>
        /// <param name="value">稳定业务 id，不能为空。</param>
        /// <exception cref="ArgumentException"><paramref name="value"/> 为空时抛出。</exception>
        public void PushId(string value)
        {
            this.EnsureInFrame();
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException("UI id 不能为空。", nameof(value));
            }

            ulong hash = this.idStack.Peek();
            for (int index = 0; index < value.Length; index++)
            {
                hash = hash ^ value[index];
                hash = hash * FnvPrime;
            }

            this.idStack.Push(hash);
        }

        /// <summary>压入整数 id 段，适用于稳定的业务键。</summary>
        /// <param name="value">稳定整数 id。</param>
        public void PushId(int value)
        {
            this.EnsureInFrame();
            ulong hash = this.idStack.Peek() ^ (uint)value;
            hash = hash * FnvPrime;
            this.idStack.Push(hash);
        }

        /// <summary>弹出最近压入的 id 段。</summary>
        /// <exception cref="InvalidOperationException">id 栈只剩根时抛出。</exception>
        public void PopId()
        {
            this.EnsureInFrame();
            if (this.idStack.Count <= 1)
            {
                throw new InvalidOperationException("UI id 栈已经到达根，不能继续弹出。");
            }

            this.idStack.Pop();
        }

        /// <summary>压入 z 层。值越大，鼠标命中的优先级越高。</summary>
        /// <param name="z">有限 z 值。</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="z"/> 非有限值时抛出。</exception>
        public void PushZ(float z)
        {
            this.EnsureInFrame();
            if (float.IsFinite(z) == false)
            {
                throw new ArgumentOutOfRangeException(nameof(z), z, "z 必须是有限值。");
            }

            this.zStack.Push(z);
        }

        /// <summary>弹出 z 层。</summary>
        /// <exception cref="InvalidOperationException">z 栈只剩根时抛出。</exception>
        public void PopZ()
        {
            this.EnsureInFrame();
            if (this.zStack.Count <= 1)
            {
                throw new InvalidOperationException("UI z 栈已经到达根，不能继续弹出。");
            }

            this.zStack.Pop();
        }

        /// <summary>压入并与父级求交的裁剪矩形，同时同步 Canvas 裁剪。</summary>
        /// <param name="rectangle">屏幕逻辑像素裁剪矩形。</param>
        public void PushClip(RectF rectangle)
        {
            this.EnsureInFrame();
            RectF effective = Intersect(this.clipStack.Peek(), rectangle);
            this.clipStack.Push(effective);
            this.canvas.PushClip(rectangle);
        }

        /// <summary>弹出最近压入的裁剪矩形。</summary>
        /// <exception cref="InvalidOperationException">裁剪栈只剩根时抛出。</exception>
        public void PopClip()
        {
            this.EnsureInFrame();
            if (this.clipStack.Count <= 1)
            {
                throw new InvalidOperationException("UI 裁剪栈已经到达根，不能继续弹出。");
            }

            this.clipStack.Pop();
            this.canvas.PopClip();
        }

        /// <summary>
        /// 注册当前 id 的 UI 项并返回本帧交互快照。同一帧内 id 重复会立即失败。
        /// </summary>
        /// <param name="bounds">屏幕逻辑像素边界。</param>
        /// <param name="focusable">是否参与 Tab 顺序。</param>
        /// <returns>交互快照。</returns>
        /// <exception cref="InvalidOperationException">id 在当前帧重复时抛出。</exception>
        public UiInteraction Interact(RectF bounds, bool focusable)
        {
            this.EnsureInFrame();
            ulong id = this.idStack.Peek();
            if (this.currentItemIds.Add(id) == false)
            {
                throw new InvalidOperationException("UI id 在当前帧重复。请检查 id 栈或为列表项提供稳定业务 id。");
            }

            float z = this.zStack.Peek();
            RectF clip = this.clipStack.Peek();
            this.currentItems.Add(new ItemRecord(id, bounds, z, clip, focusable));
            if (focusable)
            {
                this.currentTabOrder.Add(id);
            }

            return new UiInteraction(
                id,
                bounds,
                z,
                this.hotId == id,
                this.activeId == id,
                this.focusedId == id,
                this.pressedId == id,
                this.releasedId == id,
                this.clickedId == id,
                this.activatedId == id);
        }

        /// <summary>让当前 id 立即获得键盘焦点。</summary>
        public void FocusCurrent()
        {
            this.EnsureInFrame();
            this.focusedId = this.idStack.Peek();
        }

        /// <summary>清除键盘焦点。</summary>
        public void ClearFocus()
        {
            this.focusedId = 0;
        }
        /// <summary>开始一帧后根据上一帧拓扑和当前输入更新交互状态。</summary>
        private void UpdateInteractionState()
        {
            ItemRecord hovered;
            bool hasHovered = this.TryFindHovered(out hovered);
            this.hotId = hasHovered ? hovered.Id : 0;

            bool mouseDown = this.input.IsMouseButtonDown(MouseButton.Left);
            if (this.input.WasMouseButtonPressed(MouseButton.Left))
            {
                this.focusedId = 0;
                if (hasHovered)
                {
                    this.activeId = hovered.Id;
                    this.pressedId = hovered.Id;
                    if (hovered.Focusable)
                    {
                        this.focusedId = hovered.Id;
                    }
                }
            }

            if (this.input.WasMouseButtonReleased(MouseButton.Left))
            {
                this.releasedId = this.activeId;
                if (this.activeId != 0 && hasHovered && this.activeId == hovered.Id)
                {
                    this.clickedId = this.activeId;
                }

                this.activeId = 0;
            }
            else if (mouseDown == false)
            {
                this.activeId = 0;
            }

            if (this.input.HasMouseFocus == false)
            {
                this.hotId = 0;
                if (mouseDown == false)
                {
                    this.activeId = 0;
                }
            }

            if (this.input.HasKeyboardFocus && this.input.WasKeyPressed(KeyCode.Tab))
            {
                bool backwards = (this.input.Modifiers & KeyModifiers.Shift) == KeyModifiers.Shift;
                this.MoveFocus(backwards ? -1 : 1);
            }

            if (this.focusedId != 0)
            {
                if (this.input.WasKeyPressed(KeyCode.Enter) || this.input.WasKeyPressed(KeyCode.Space))
                {
                    this.activatedId = this.focusedId;
                }
            }
        }

        /// <summary>在上一帧 Tab 顺序中移动焦点。</summary>
        /// <param name="direction">1 向前，-1 向后。</param>
        private void MoveFocus(int direction)
        {
            int count = this.previousTabOrder.Count;
            if (count == 0)
            {
                this.focusedId = 0;
                return;
            }

            int currentIndex = this.previousTabOrder.IndexOf(this.focusedId);
            int nextIndex;
            if (currentIndex < 0)
            {
                nextIndex = direction > 0 ? 0 : count - 1;
            }
            else
            {
                nextIndex = currentIndex + direction;
                if (nextIndex < 0)
                {
                    nextIndex = count - 1;
                }
                else if (nextIndex >= count)
                {
                    nextIndex = 0;
                }
            }

            this.focusedId = this.previousTabOrder[nextIndex];
        }

        /// <summary>在当前帧顶层层级中寻找鼠标命中的 UI 项。</summary>
        /// <param name="hovered">命中项。</param>
        /// <returns>存在命中项时为 true。</returns>
        private bool TryFindHovered(out ItemRecord hovered)
        {
            hovered = default(ItemRecord);
            if (this.input.HasMouseFocus == false)
            {
                return false;
            }

            Vector2 mouse = this.input.MousePosition;
            bool found = false;
            float bestZ = 0.0f;
            for (int index = 0; index < this.previousItems.Count; index++)
            {
                ItemRecord candidate = this.previousItems[index];
                if (candidate.Bounds.Contains(mouse) == false || candidate.Clip.Contains(mouse) == false)
                {
                    continue;
                }

                if (found == false || candidate.Z >= bestZ)
                {
                    hovered = candidate;
                    bestZ = candidate.Z;
                    found = true;
                }
            }

            return found;
        }

        /// <summary>求两个矩形的交集；无交集时返回零尺寸矩形。</summary>
        /// <param name="first">第一个矩形。</param>
        /// <param name="second">第二个矩形。</param>
        /// <returns>交集。</returns>
        private static RectF Intersect(RectF first, RectF second)
        {
            float left = MathF.Max(first.X, second.X);
            float top = MathF.Max(first.Y, second.Y);
            float right = MathF.Min(first.Right, second.Right);
            float bottom = MathF.Min(first.Bottom, second.Bottom);
            float width = right - left;
            float height = bottom - top;
            if (width < 0.0f)
            {
                width = 0.0f;
            }

            if (height < 0.0f)
            {
                height = 0.0f;
            }

            return new RectF(left, top, width, height);
        }

        /// <summary>确认当前处于帧内。</summary>
        /// <exception cref="InvalidOperationException">不在帧内时抛出。</exception>
        private void EnsureInFrame()
        {
            if (this.inFrame == false)
            {
                throw new InvalidOperationException("该操作必须在 UiContext.BeginFrame 与 EndFrame 之间执行。");
            }
        }

        /// <summary>上一帧 UI 项拓扑。</summary>
        private readonly struct ItemRecord
        {
            /// <summary>稳定 id。</summary>
            public readonly ulong Id;

            /// <summary>逻辑边界。</summary>
            public readonly RectF Bounds;

            /// <summary>z 值。</summary>
            public readonly float Z;

            /// <summary>声明时生效的裁剪矩形。</summary>
            public readonly RectF Clip;

            /// <summary>是否可获得键盘焦点。</summary>
            public readonly bool Focusable;

            /// <summary>创建 UI 项记录。</summary>
            /// <param name="id">稳定 id。</param>
            /// <param name="bounds">逻辑边界。</param>
            /// <param name="z">z 值。</param>
            /// <param name="clip">裁剪矩形。</param>
            /// <param name="focusable">是否可聚焦。</param>
            public ItemRecord(ulong id, RectF bounds, float z, RectF clip, bool focusable)
            {
                this.Id = id;
                this.Bounds = bounds;
                this.Z = z;
                this.Clip = clip;
                this.Focusable = focusable;
            }
        }
    }
}
