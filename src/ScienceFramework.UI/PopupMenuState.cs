using System;
using System.Collections.Generic;
using System.Numerics;
using ScienceFramework.Core;

namespace ScienceFramework.UI
{
    /// <summary>
    /// 弹出菜单的显式跨帧状态：打开位置、宽度、z 层和高亮项。
    /// 应用持有一个状态对象，并在每帧调用 <see cref="UiPopupMenu.Draw"/>。
    /// </summary>
    public sealed class PopupMenuState
    {
        private readonly string id;
        private bool open;
        private Vector2 position;
        private float width;
        private float z;
        private int highlightedIndex;

        /// <summary>创建关闭状态的弹出菜单。</summary>
        /// <param name="id">稳定的菜单实例 id，不能为空。</param>
        /// <exception cref="ArgumentException"><paramref name="id"/> 为空时抛出。</exception>
        public PopupMenuState(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("弹出菜单 id 不能为空。", nameof(id));
            }

            this.id = id;
            this.open = false;
            this.position = Vector2.Zero;
            this.width = 160.0f;
            this.z = 1000.0f;
            this.highlightedIndex = -1;
        }

        /// <summary>稳定菜单实例 id。</summary>
        public string Id
        {
            get
            {
                return this.id;
            }
        }

        /// <summary>菜单当前是否打开。</summary>
        public bool IsOpen
        {
            get
            {
                return this.open;
            }
        }

        /// <summary>请求的左上角屏幕逻辑坐标。</summary>
        public Vector2 Position
        {
            get
            {
                return this.position;
            }
        }

        /// <summary>请求的菜单宽度。</summary>
        public float Width
        {
            get
            {
                return this.width;
            }
        }

        /// <summary>菜单使用的 z 层。</summary>
        public float Z
        {
            get
            {
                return this.z;
            }
        }

        /// <summary>当前键盘高亮项下标；没有高亮时为 -1。</summary>
        public int HighlightedIndex
        {
            get
            {
                return this.highlightedIndex;
            }
        }

        /// <summary>在指定位置打开菜单。</summary>
        /// <param name="position">左上角屏幕逻辑坐标。</param>
        /// <param name="width">菜单宽度，必须大于 0。</param>
        /// <param name="z">高于普通控件的有限 z 层。</param>
        /// <exception cref="ArgumentOutOfRangeException">位置、宽度或 z 非法时抛出。</exception>
        public void Open(Vector2 position, float width, float z)
        {
            if (float.IsFinite(position.X) == false || float.IsFinite(position.Y) == false)
            {
                throw new ArgumentOutOfRangeException(nameof(position), position, "菜单位置必须是有限值。");
            }

            if (float.IsFinite(width) == false || width <= 0.0f)
            {
                throw new ArgumentOutOfRangeException(nameof(width), width, "菜单宽度必须是正有限值。");
            }

            if (float.IsFinite(z) == false)
            {
                throw new ArgumentOutOfRangeException(nameof(z), z, "菜单 z 必须是有限值。");
            }

            this.position = position;
            this.width = width;
            this.z = z;
            this.open = true;
            this.highlightedIndex = -1;
        }

        /// <summary>在锚点下方打开菜单。</summary>
        /// <param name="anchor">锚点矩形。</param>
        /// <param name="width">菜单宽度；小于等于 0 时使用锚点宽度。</param>
        /// <param name="z">菜单 z 层。</param>
        public void OpenBelow(RectF anchor, float width, float z)
        {
            float effectiveWidth = width;
            if (effectiveWidth <= 0.0f)
            {
                effectiveWidth = anchor.Width;
            }

            Vector2 position = new Vector2(anchor.X, anchor.Bottom);
            this.Open(position, effectiveWidth, z);
        }

        /// <summary>关闭菜单并清除高亮。</summary>
        public void Close()
        {
            this.open = false;
            this.highlightedIndex = -1;
        }

        /// <summary>设置键盘高亮项，并按菜单项数量钳制。</summary>
        /// <param name="index">目标下标；-1 表示无高亮。</param>
        /// <param name="itemCount">菜单项数量。</param>
        public void SetHighlightedIndex(int index, int itemCount)
        {
            if (itemCount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(itemCount), itemCount, "菜单项数量不能为负数。");
            }

            if (itemCount == 0)
            {
                this.highlightedIndex = -1;
                return;
            }

            if (index < 0)
            {
                this.highlightedIndex = -1;
                return;
            }

            if (index >= itemCount)
            {
                index = itemCount - 1;
            }

            this.highlightedIndex = index;
        }

        /// <summary>沿指定方向移动到下一个可用项，并跳过禁用项。</summary>
        /// <param name="direction">1 向后，-1 向前。</param>
        /// <param name="items">菜单项。</param>
        public void MoveHighlight(int direction, IReadOnlyList<PopupMenuItem> items)
        {
            if (direction != 1 && direction != -1)
            {
                throw new ArgumentOutOfRangeException(nameof(direction), direction, "方向只能是 1 或 -1。");
            }

            if (items == null)
            {
                throw new ArgumentNullException(nameof(items));
            }

            int count = items.Count;
            if (count == 0)
            {
                this.highlightedIndex = -1;
                return;
            }

            int index = this.highlightedIndex;
            if (index < 0)
            {
                index = direction > 0 ? -1 : count;
            }

            for (int step = 0; step < count; step++)
            {
                index += direction;
                if (index < 0)
                {
                    index = count - 1;
                }
                else if (index >= count)
                {
                    index = 0;
                }

                if (items[index].Enabled)
                {
                    this.highlightedIndex = index;
                    return;
                }
            }

            this.highlightedIndex = -1;
        }
    }
}
