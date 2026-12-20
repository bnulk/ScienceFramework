using System;
using System.Collections.Generic;

namespace ScienceFramework.Core.Events
{
    /// <summary>
    /// 类型化事件总线：按事件类型订阅，同步派发。
    /// <para>
    /// 派发在 <see cref="Publish{TEvent}"/> 调用线程上**立即**执行，顺序为订阅顺序，
    /// 不排队、不延迟——"刚刚发生了什么"必须在这一帧内被处理。
    /// </para>
    /// <para>
    /// 派发使用快照：订阅者在处理事件期间退订不会影响本次派发，也不会抛集合修改异常；
    /// 实际移除在下一次 Publish 开始时生效。订阅者抛出的异常会向上传播（快速失败）。
    /// </para>
    /// </summary>
    public sealed class EventBus
    {
        private readonly Dictionary<Type, List<Delegate>> handlers;
        private readonly List<KeyValuePair<Type, Delegate>> pendingRemovals;

        /// <summary>
        /// 创建空的事件总线。
        /// </summary>
        public EventBus()
        {
            this.handlers = new Dictionary<Type, List<Delegate>>();
            this.pendingRemovals = new List<KeyValuePair<Type, Delegate>>();
        }

        /// <summary>
        /// 订阅某类事件。
        /// </summary>
        /// <typeparam name="TEvent">事件类型。</typeparam>
        /// <param name="handler">处理函数，按订阅顺序调用。</param>
        /// <returns>用于退订的句柄；释放即退订。</returns>
        /// <exception cref="ArgumentNullException"><paramref name="handler"/> 为 null 时抛出。</exception>
        public IDisposable Subscribe<TEvent>(Action<TEvent> handler)
        {
            if (handler == null)
            {
                throw new ArgumentNullException(nameof(handler));
            }

            Type eventType = typeof(TEvent);
            List<Delegate>? list;
            if (this.handlers.TryGetValue(eventType, out list) == false || list == null)
            {
                list = new List<Delegate>();
                this.handlers.Add(eventType, list);
            }

            list.Add(handler);
            return new Subscription(this, eventType, handler);
        }

        /// <summary>
        /// 同步派发一个事件给所有订阅者。
        /// </summary>
        /// <typeparam name="TEvent">事件类型。</typeparam>
        /// <param name="eventData">事件数据。</param>
        public void Publish<TEvent>(TEvent eventData)
        {
            this.ApplyPendingRemovals();

            Type eventType = typeof(TEvent);
            List<Delegate>? list;
            if (this.handlers.TryGetValue(eventType, out list) == false || list == null)
            {
                return;
            }

            // 快照：允许订阅者在处理过程中退订而不破坏本次遍历。
            Delegate[] snapshot = list.ToArray();

            for (int index = 0; index < snapshot.Length; index++)
            {
                Action<TEvent>? typed = snapshot[index] as Action<TEvent>;
                if (typed != null)
                {
                    typed(eventData);
                }
            }
        }

        /// <summary>
        /// 记录一个待移除的订阅；在下次派发前统一移除。
        /// </summary>
        /// <param name="eventType">事件类型。</param>
        /// <param name="handler">处理函数。</param>
        private void RemoveDeferred(Type eventType, Delegate handler)
        {
            this.pendingRemovals.Add(new KeyValuePair<Type, Delegate>(eventType, handler));
        }

        /// <summary>
        /// 应用所有待移除的订阅，并清理空列表。
        /// </summary>
        private void ApplyPendingRemovals()
        {
            for (int index = 0; index < this.pendingRemovals.Count; index++)
            {
                KeyValuePair<Type, Delegate> pair = this.pendingRemovals[index];

            List<Delegate>? list;
                if (this.handlers.TryGetValue(pair.Key, out list) && list != null)
                {
                    list.Remove(pair.Value);
                    if (list.Count == 0)
                    {
                        this.handlers.Remove(pair.Key);
                    }
                }
            }

            this.pendingRemovals.Clear();
        }

        /// <summary>
        /// 退订句柄：Dispose 后不再接收事件。
        /// </summary>
        private sealed class Subscription : IDisposable
        {
            private readonly EventBus bus;
            private readonly Type eventType;
            private readonly Delegate handler;
            private bool disposed;

            /// <summary>
            /// 创建句柄。
            /// </summary>
            /// <param name="bus">所属总线。</param>
            /// <param name="eventType">事件类型。</param>
            /// <param name="handler">处理函数。</param>
            public Subscription(EventBus bus, Type eventType, Delegate handler)
            {
                this.bus = bus;
                this.eventType = eventType;
                this.handler = handler;
            }

            /// <summary>退订。重复调用安全。</summary>
            public void Dispose()
            {
                if (this.disposed)
                {
                    return;
                }

                this.disposed = true;
                this.bus.RemoveDeferred(this.eventType, this.handler);
            }
        }
    }
}
