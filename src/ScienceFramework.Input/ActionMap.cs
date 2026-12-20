using System;
using System.Collections.Generic;
using ScienceFramework.Core;
using ScienceFramework.Core.Events;
using ScienceFramework.Input.Events;

namespace ScienceFramework.Input
{
    /// <summary>
    /// 动作映射层：把输入绑定翻译成逻辑动作，并通过 <see cref="EventBus"/> 发布
    /// <see cref="ActionTriggeredEvent"/>。
    /// <para>
    /// 应用代码只判断动作名，不判断物理键；键位可以在一个地方集中配置与修改。
    /// 当前绑定在代码中注册，配置文件加载将在资源系统（M4）完成后接入。
    /// </para>
    /// <para>
    /// 同一个绑定不允许指向两个不同动作——注册时立即抛异常，避免"按一个键触发两件事"。
    /// 键盘自动重复不会重复触发动作；鼠标滚轮按方向触发。
    /// </para>
    /// </summary>
    public sealed class ActionMap : IDisposable
    {
        private readonly EventBus bus;
        private readonly Dictionary<InputBinding, string> bindings;
        private readonly List<IDisposable> subscriptions;
        private bool disposed;

        /// <summary>
        /// 创建动作映射并订阅输入事件。
        /// </summary>
        /// <param name="bus">事件总线。</param>
        /// <exception cref="ArgumentNullException"><paramref name="bus"/> 为 null 时抛出。</exception>
        public ActionMap(EventBus bus)
        {
            if (bus == null)
            {
                throw new ArgumentNullException(nameof(bus));
            }

            this.bus = bus;
            this.bindings = new Dictionary<InputBinding, string>();
            this.subscriptions = new List<IDisposable>();
            this.subscriptions.Add(bus.Subscribe<KeyPressedEvent>(this.OnKeyPressed));
            this.subscriptions.Add(bus.Subscribe<MouseButtonEvent>(this.OnMouseButton));
            this.subscriptions.Add(bus.Subscribe<MouseWheelEvent>(this.OnMouseWheel));
        }

        /// <summary>当前全部绑定（只读视图）。</summary>
        public IReadOnlyDictionary<InputBinding, string> Bindings
        {
            get
            {
                return this.bindings;
            }
        }

        /// <summary>
        /// 注册一个绑定。
        /// </summary>
        /// <param name="action">动作名，不能为空。</param>
        /// <param name="binding">输入绑定。</param>
        /// <exception cref="ArgumentException"><paramref name="action"/> 为空时抛出。</exception>
        /// <exception cref="InvalidOperationException">该绑定已指向另一个动作时抛出。</exception>
        public void Bind(string action, InputBinding binding)
        {
            if (string.IsNullOrWhiteSpace(action))
            {
                throw new ArgumentException("动作名不能为空。", nameof(action));
            }

            string? existingAction;
            if (this.bindings.TryGetValue(binding, out existingAction) && existingAction != null)
            {
                if (string.Equals(existingAction, action, StringComparison.Ordinal) == false)
                {
                    throw new InvalidOperationException(
                        "输入绑定冲突：" + binding.ToString() + " 已绑定到 " + existingAction + "，不能再绑定到 " + action + "。");
                }

                return;
            }

            this.bindings.Add(binding, action);
        }

        /// <summary>清空全部绑定。</summary>
        public void Clear()
        {
            this.bindings.Clear();
        }

        /// <summary>退订输入事件。重复调用安全。</summary>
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
            this.bindings.Clear();
        }

        /// <summary>处理按键按下：重复按键不触发动作。</summary>
        /// <param name="eventData">事件。</param>
        private void OnKeyPressed(KeyPressedEvent eventData)
        {
            if (eventData.IsRepeat)
            {
                return;
            }

            this.Trigger(InputBinding.FromKey(eventData.Key, eventData.Modifiers));
        }

        /// <summary>处理鼠标按下：只在按下时触发。</summary>
        /// <param name="eventData">事件。</param>
        private void OnMouseButton(MouseButtonEvent eventData)
        {
            if (eventData.IsDown == false)
            {
                return;
            }

            this.Trigger(InputBinding.FromMouseButton(eventData.Button, KeyModifiers.None));
        }

        /// <summary>处理滚轮：按方向触发。</summary>
        /// <param name="eventData">事件。</param>
        private void OnMouseWheel(MouseWheelEvent eventData)
        {
            if (eventData.Wheel == 0.0f)
            {
                return;
            }

            this.Trigger(InputBinding.CreateWheel(eventData.Wheel > 0.0f));
        }

        /// <summary>查找绑定并发布动作事件。</summary>
        /// <param name="binding">输入绑定。</param>
        private void Trigger(InputBinding binding)
        {
            string? action;
            if (this.bindings.TryGetValue(binding, out action) && action != null)
            {
                this.bus.Publish(new ActionTriggeredEvent(action));
            }
        }
    }
}
