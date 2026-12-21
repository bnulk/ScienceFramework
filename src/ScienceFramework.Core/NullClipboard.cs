using System;

namespace ScienceFramework.Core
{
    /// <summary>无剪贴板实现：始终为空，写入被忽略。供无窗口和测试环境使用。</summary>
    public sealed class NullClipboard : IClipboard
    {
        /// <summary>共享实例。</summary>
        public static readonly NullClipboard Instance = new NullClipboard();

        /// <summary>私有构造，使用共享实例。</summary>
        private NullClipboard()
        {
        }

        /// <summary>始终没有文本。</summary>
        public bool HasText
        {
            get
            {
                return false;
            }
        }

        /// <summary>返回空字符串。</summary>
        /// <returns>空字符串。</returns>
        public string GetText()
        {
            return string.Empty;
        }

        /// <summary>忽略写入。</summary>
        /// <param name="text">文本。</param>
        public void SetText(string text)
        {
            if (text == null)
            {
                throw new ArgumentNullException(nameof(text));
            }
        }
    }
}
