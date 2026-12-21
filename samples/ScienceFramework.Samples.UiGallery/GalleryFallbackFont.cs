using System;
using System.Collections.Generic;
using System.Numerics;
using ScienceFramework.Core;

namespace ScienceFramework.Samples.UiGallery
{
    /// <summary>
    /// 无窗口模式的固定字宽占位字体。它不渲染真实字形，只保证布局与交互可自动执行。
    /// </summary>
    internal sealed class GalleryFallbackFont : IFont
    {
        private readonly Dictionary<string, ITexture> textures;

        /// <summary>创建占位字体。</summary>
        public GalleryFallbackFont()
        {
            this.textures = new Dictionary<string, ITexture>(StringComparer.Ordinal);
        }

        /// <summary>逻辑字号。</summary>
        public float LogicalSize
        {
            get
            {
                return 18.0f;
            }
        }

        /// <summary>纹理缩放。</summary>
        public float PixelScale
        {
            get
            {
                return 1.0f;
            }
        }

        /// <summary>按每个 UTF-16 字符 9 逻辑像素估算宽度。</summary>
        /// <param name="text">待测量文本。</param>
        /// <returns>估算尺寸。</returns>
        public Vector2 MeasureText(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return Vector2.Zero;
            }

            return new Vector2(text.Length * 9.0f, 18.0f);
        }

        /// <summary>取得固定尺寸占位纹理。</summary>
        /// <param name="text">非空文本。</param>
        /// <returns>占位纹理。</returns>
        public ITexture GetTexture(string text)
        {
            ITexture? existing;
            if (this.textures.TryGetValue(text, out existing) && existing != null)
            {
                return existing;
            }

            GalleryFallbackTexture created = new GalleryFallbackTexture(Math.Max(1, text.Length * 9), 18);
            this.textures.Add(text, created);
            return created;
        }
    }
}
