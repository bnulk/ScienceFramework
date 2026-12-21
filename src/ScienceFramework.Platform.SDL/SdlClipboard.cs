using System;
using SDL;
using ScienceFramework.Core;

namespace ScienceFramework.Platform.SDL
{
    /// <summary>SDL3 文本剪贴板实现。</summary>
    public sealed class SdlClipboard : IClipboard
    {
        /// <summary>剪贴板是否包含非空文本。</summary>
        public bool HasText
        {
            get
            {
                bool hasText = SDL3.SDL_HasClipboardText();
                if (hasText == false)
                {
                    return false;
                }

                return string.IsNullOrEmpty(SDL3.SDL_GetClipboardText()) == false;
            }
        }

        /// <summary>读取剪贴板文本。</summary>
        /// <returns>文本；读取失败时为空字符串。</returns>
        public string GetText()
        {
            string? text = SDL3.SDL_GetClipboardText();
            if (text == null)
            {
                return string.Empty;
            }

            return text;
        }

        /// <summary>写入剪贴板文本。</summary>
        /// <param name="text">文本。</param>
        /// <exception cref="ArgumentNullException"><paramref name="text"/> 为 null 时抛出。</exception>
        /// <exception cref="InvalidOperationException">SDL 拒绝写入时抛出。</exception>
        public void SetText(string text)
        {
            if (text == null)
            {
                throw new ArgumentNullException(nameof(text));
            }

            bool ok = SDL3.SDL_SetClipboardText(text);
            if (ok == false)
            {
                throw new InvalidOperationException("写入剪贴板失败：" + SDL3.SDL_GetError());
            }
        }
    }
}
