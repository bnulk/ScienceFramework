using System;
using System.Collections.Generic;
using ScienceFramework.Core.Events;

namespace ScienceFramework.Core.Input
{
    /// <summary>
    /// 输入路由：把事件先交给 <see cref="PrimarySink"/>（通常是 UI），
    /// 未被消费时再交给 <see cref="SecondarySink"/>（通常是场景/画布）。
    /// <para>
    /// 优先级由"消费"决定，而不是由订阅顺序决定：即使场景先订阅了事件总线，
    /// 也只能拿到 UI 没有消费的事件。这避免了"UI 和场景同时响应同一个按键"。
    /// </para>
    /// <para>
    /// 路由器在构造时订阅事件总线，释放时全部退订。两个 Sink 都可以为 null，
    /// 表示该级不处理任何事件。
    /// </para>
    /// </summary>
    public sealed class InputRouter : IDisposable
    {
        private readonly List<IDisposable> subscriptions;
        private bool disposed;

        /// <summary>
        /// 创建路由器并订阅事件总线。
        /// </summary>
        /// <param name="bus">事件总线。</param>
        /// <exception cref="ArgumentNullException"><paramref name="bus"/> 为 null 时抛出。</exception>
        public InputRouter(EventBus bus)
        {
            if (bus == null)
            {
                throw new ArgumentNullException(nameof(bus));
            }

            this.subscriptions = new List<IDisposable>();
            this.subscriptions.Add(bus.Subscribe<KeyPressedEvent>(this.RouteKeyPressed));
            this.subscriptions.Add(bus.Subscribe<KeyReleasedEvent>(this.RouteKeyReleased));
            this.subscriptions.Add(bus.Subscribe<TextInputEvent>(this.RouteTextInput));
            this.subscriptions.Add(bus.Subscribe<MouseButtonEvent>(this.RouteMouseButton));
            this.subscriptions.Add(bus.Subscribe<MouseWheelEvent>(this.RouteMouseWheel));
            this.subscriptions.Add(bus.Subscribe<MouseMovedEvent>(this.RouteMouseMoved));
        }

        /// <summary>第一优先级：通常是拥有焦点的 UI。</summary>
        public IInputSink? PrimarySink { get; set; }

        /// <summary>第二优先级：UI 未消费时接收事件，通常是场景或画布。</summary>
        public IInputSink? SecondarySink { get; set; }

        /// <summary>退订全部事件。重复调用安全。</summary>
        public void Dispose()
        {
            if (this.disposed)
            {
                return;
            }

            this.disposed = true;

            for (int index = 0; index < this.subscriptions.Count; index++)
            {
                this.subscriptions[index].Dispose();
            }

            this.subscriptions.Clear();
        }

        /// <summary>按优先级分发按键按下。</summary>
        /// <param name="eventData">事件。</param>
        private void RouteKeyPressed(KeyPressedEvent eventData)
        {
            if (this.TryPrimaryPressed(eventData))
            {
                return;
            }

            IInputSink? secondary = this.SecondarySink;
            if (secondary != null)
            {
                secondary.HandleKeyPressed(eventData);
            }
        }

        /// <summary>按优先级分发按键松开。</summary>
        /// <param name="eventData">事件。</param>
        private void RouteKeyReleased(KeyReleasedEvent eventData)
        {
            if (this.TryPrimaryReleased(eventData))
            {
                return;
            }

            IInputSink? secondary = this.SecondarySink;
            if (secondary != null)
            {
                secondary.HandleKeyReleased(eventData);
            }
        }

        /// <summary>按优先级分发文本上屏。</summary>
        /// <param name="eventData">事件。</param>
        private void RouteTextInput(TextInputEvent eventData)
        {
            if (this.TryPrimaryText(eventData))
            {
                return;
            }

            IInputSink? secondary = this.SecondarySink;
            if (secondary != null)
            {
                secondary.HandleTextInput(eventData);
            }
        }

        /// <summary>按优先级分发鼠标按键。</summary>
        /// <param name="eventData">事件。</param>
        private void RouteMouseButton(MouseButtonEvent eventData)
        {
            if (this.TryPrimaryButton(eventData))
            {
                return;
            }

            IInputSink? secondary = this.SecondarySink;
            if (secondary != null)
            {
                secondary.HandleMouseButton(eventData);
            }
        }

        /// <summary>按优先级分发滚轮。</summary>
        /// <param name="eventData">事件。</param>
        private void RouteMouseWheel(MouseWheelEvent eventData)
        {
            if (this.TryPrimaryWheel(eventData))
            {
                return;
            }

            IInputSink? secondary = this.SecondarySink;
            if (secondary != null)
            {
                secondary.HandleMouseWheel(eventData);
            }
        }

        /// <summary>按优先级分发鼠标移动。</summary>
        /// <param name="eventData">事件。</param>
        private void RouteMouseMoved(MouseMovedEvent eventData)
        {
            if (this.TryPrimaryMoved(eventData))
            {
                return;
            }

            IInputSink? secondary = this.SecondarySink;
            if (secondary != null)
            {
                secondary.HandleMouseMoved(eventData);
            }
        }

        /// <summary>交给第一优先级处理按键按下。</summary>
        /// <param name="eventData">事件。</param>
        /// <returns>已消费时为 true。</returns>
        private bool TryPrimaryPressed(KeyPressedEvent eventData)
        {
            IInputSink? primary = this.PrimarySink;
            if (primary == null)
            {
                return false;
            }

            return primary.HandleKeyPressed(eventData);
        }

        /// <summary>交给第一优先级处理按键松开。</summary>
        /// <param name="eventData">事件。</param>
        /// <returns>已消费时为 true。</returns>
        private bool TryPrimaryReleased(KeyReleasedEvent eventData)
        {
            IInputSink? primary = this.PrimarySink;
            if (primary == null)
            {
                return false;
            }

            return primary.HandleKeyReleased(eventData);
        }

        /// <summary>交给第一优先级处理文本上屏。</summary>
        /// <param name="eventData">事件。</param>
        /// <returns>已消费时为 true。</returns>
        private bool TryPrimaryText(TextInputEvent eventData)
        {
            IInputSink? primary = this.PrimarySink;
            if (primary == null)
            {
                return false;
            }

            return primary.HandleTextInput(eventData);
        }

        /// <summary>交给第一优先级处理鼠标按键。</summary>
        /// <param name="eventData">事件。</param>
        /// <returns>已消费时为 true。</returns>
        private bool TryPrimaryButton(MouseButtonEvent eventData)
        {
            IInputSink? primary = this.PrimarySink;
            if (primary == null)
            {
                return false;
            }

            return primary.HandleMouseButton(eventData);
        }

        /// <summary>交给第一优先级处理滚轮。</summary>
        /// <param name="eventData">事件。</param>
        /// <returns>已消费时为 true。</returns>
        private bool TryPrimaryWheel(MouseWheelEvent eventData)
        {
            IInputSink? primary = this.PrimarySink;
            if (primary == null)
            {
                return false;
            }

            return primary.HandleMouseWheel(eventData);
        }

        /// <summary>交给第一优先级处理鼠标移动。</summary>
        /// <param name="eventData">事件。</param>
        /// <returns>已消费时为 true。</returns>
        private bool TryPrimaryMoved(MouseMovedEvent eventData)
        {
            IInputSink? primary = this.PrimarySink;
            if (primary == null)
            {
                return false;
            }

            return primary.HandleMouseMoved(eventData);
        }
    }
}