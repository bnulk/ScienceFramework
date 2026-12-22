using System;
using System.Collections.Generic;
using System.Numerics;
using ScienceFramework.Core;

namespace ScienceFramework.Samples.ScienceAtlas
{
    /// <summary>
    /// 无窗口烟雾测试使用的固定字宽占位字体。它不生成真实字形，只让布局逻辑可执行。
    /// </summary>
    internal sealed class ScienceAtlasFallbackFont : IFont
    {
        private readonly Dictionary<string, ITexture> textures;

        /// <summary>创建占位字体。</summary>
        internal ScienceAtlasFallbackFont()
        {
            this.textures = new Dictionary<string, ITexture>(StringComparer.Ordinal);
        }

        /// <summary>逻辑字号。</summary>
        public float LogicalSize
        {
            get
            {
                return 16.0f;
            }
        }

        /// <summary>纹理像素缩放。</summary>
        public float PixelScale
        {
            get
            {
                return 1.0f;
            }
        }

        /// <summary>按每个 UTF-16 字符 9 逻辑像素估算文本宽度。</summary>
        public Vector2 MeasureText(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return Vector2.Zero;
            }

            return new Vector2(text.Length * 9.0f, 17.0f);
        }

        /// <summary>取得固定尺寸占位纹理。</summary>
        public ITexture GetTexture(string text)
        {
            ITexture? existing;
            if (this.textures.TryGetValue(text, out existing) && existing != null)
            {
                return existing;
            }

            ScienceAtlasFallbackTexture created = new ScienceAtlasFallbackTexture(Math.Max(1, text.Length * 9), 17);
            this.textures.Add(text, created);
            return created;
        }
    }
}
