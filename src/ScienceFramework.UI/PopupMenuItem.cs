using System;

namespace ScienceFramework.UI
{
    /// <summary>弹出菜单中的一项。</summary>
    public sealed class PopupMenuItem
    {
        private readonly string id;
        private readonly string label;
        private readonly bool enabled;

        /// <summary>创建菜单项。</summary>
        /// <param name="id">在当前菜单内稳定且唯一的 id。</param>
        /// <param name="label">显示文字。</param>
        /// <param name="enabled">是否允许选择。</param>
        /// <exception cref="ArgumentException"><paramref name="id"/> 或 <paramref name="label"/> 为空时抛出。</exception>
        public PopupMenuItem(string id, string label, bool enabled)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("菜单项 id 不能为空。", nameof(id));
            }

            if (string.IsNullOrWhiteSpace(label))
            {
                throw new ArgumentException("菜单项文字不能为空。", nameof(label));
            }

            this.id = id;
            this.label = label;
            this.enabled = enabled;
        }

        /// <summary>稳定菜单项 id。</summary>
        public string Id
        {
            get
            {
                return this.id;
            }
        }

        /// <summary>菜单项显示文字。</summary>
        public string Label
        {
            get
            {
                return this.label;
            }
        }

        /// <summary>是否允许选择。</summary>
        public bool Enabled
        {
            get
            {
                return this.enabled;
            }
        }
    }
}
