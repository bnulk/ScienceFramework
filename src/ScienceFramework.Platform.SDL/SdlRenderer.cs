using System;
using System.Collections.Generic;
using SDL;
using ScienceFramework.Core;

namespace ScienceFramework.Platform.SDL
{
    /// <summary>
    /// <see cref="IRenderer"/> 的 SDL 实现：把三角形攒批后统一提交。
    /// <para>
    /// 批处理的目的不是"少写代码"，而是减少 draw call：一条曲线、一个多边形、
    /// 一万个点，最终都变成若干次 <c>SDL_RenderGeometry</c> 调用。
    /// </para>
    /// <para>
    /// 提交时机有两个：顶点数达到 <see cref="MaxVerticesPerBatch"/>，或本帧结束。
    /// 纹理切换时的批次分隔在 M2 的纹理里程碑中加入。
    /// </para>
    /// </summary>
    internal sealed unsafe class SdlRenderer : IRenderer, IDisposable
    {
        /// <summary>单批最多容纳的顶点数。超过后先提交当前批。</summary>
        private const int MaxVerticesPerBatch = 8192;

        private readonly SdlWindow window;
        private readonly List<Vertex> vertexBuffer;
        private readonly List<int> indexBuffer;

        private SDL_Renderer* handle;
        private SDL_Vertex[] vertexScratch;
        private int[] indexScratch;
        private bool vsyncEnabled;
        private bool disposed;
        private int flushCount;

        /// <summary>
        /// 在已创建的窗口上建立渲染器。
        /// </summary>
        /// <param name="window">目标窗口。</param>
        /// <param name="requestVSync">是否请求开启垂直同步。</param>
        /// <exception cref="ArgumentNullException"><paramref name="window"/> 为 null 时抛出。</exception>
        /// <exception cref="InvalidOperationException">SDL 创建渲染器失败时抛出。</exception>
        public SdlRenderer(SdlWindow window, bool requestVSync)
        {
            if (window == null)
            {
                throw new ArgumentNullException(nameof(window));
            }

            this.window = window;
            this.vertexBuffer = new List<Vertex>();
            this.indexBuffer = new List<int>();
            this.vertexScratch = new SDL_Vertex[256];
            this.indexScratch = new int[256];

            // 传 null 表示让 SDL 自行选择当前平台最合适的渲染驱动。
            Utf8String noName = default(Utf8String);
            this.handle = SDL3.SDL_CreateRenderer(window.Handle, noName);
            if (this.handle == null)
            {
                throw new InvalidOperationException("创建渲染器失败：" + SDL3.SDL_GetError());
            }

            int requested = 0;
            if (requestVSync)
            {
                requested = 1;
            }

            SDL3.SDL_SetRenderVSync(this.handle, requested);

            // 回读实际值：驱动可能拒绝请求，配置意图与实际结果必须区分。
            int actual = 0;
            bool readOk = SDL3.SDL_GetRenderVSync(this.handle, &actual);
            this.vsyncEnabled = readOk && actual != 0;

            // 顶点颜色带 alpha，必须开启混合才能看到半透明效果。
            bool blendOk = SDL3.SDL_SetRenderDrawBlendMode(this.handle, SDL_BlendMode.SDL_BLENDMODE_BLEND);
            if (blendOk == false)
            {
                throw new InvalidOperationException("设置混合模式失败：" + SDL3.SDL_GetError());
            }
        }

        /// <summary>帧缓冲宽度（物理像素）。</summary>
        public int PixelWidth
        {
            get
            {
                return this.window.PixelWidth;
            }
        }

        /// <summary>帧缓冲高度（物理像素）。</summary>
        public int PixelHeight
        {
            get
            {
                return this.window.PixelHeight;
            }
        }

        /// <summary>垂直同步是否真正生效。</summary>
        public bool IsVSyncEnabled
        {
            get
            {
                return this.vsyncEnabled;
            }
        }

        /// <summary>已提交的绘制批次数，用于诊断与测试。</summary>
        internal int FlushCount
        {
            get
            {
                return this.flushCount;
            }
        }

        /// <summary>开始一帧。上一帧的批次已在 <see cref="EndFrame"/> 中清空。</summary>
        public void BeginFrame()
        {
        }

        /// <summary>
        /// 设置清屏颜色并清空当前帧。若有未提交的图元，先提交以保证绘制顺序。
        /// </summary>
        /// <param name="color">背景颜色。</param>
        public void Clear(Color color)
        {
            if (this.disposed)
            {
                return;
            }

            this.Flush();

            bool colorOk = SDL3.SDL_SetRenderDrawColor(this.handle, color.R, color.G, color.B, color.A);
            if (colorOk == false)
            {
                throw new InvalidOperationException("设置清屏颜色失败：" + SDL3.SDL_GetError());
            }

            bool clearOk = SDL3.SDL_RenderClear(this.handle);
            if (clearOk == false)
            {
                throw new InvalidOperationException("清屏失败：" + SDL3.SDL_GetError());
            }
        }

        /// <summary>
        /// 把三角形追加到当前批次；超过上限时先提交。
        /// </summary>
        /// <param name="vertices">顶点数据。</param>
        /// <param name="indices">索引数据。</param>
        /// <exception cref="ArgumentOutOfRangeException">索引超出顶点范围时抛出。</exception>
        public void DrawTriangles(ReadOnlySpan<Vertex> vertices, ReadOnlySpan<int> indices)
        {
            if (this.disposed)
            {
                return;
            }

            if (vertices.Length < 3 || indices.Length < 3)
            {
                return;
            }

            if (this.vertexBuffer.Count + vertices.Length > MaxVerticesPerBatch)
            {
                this.Flush();
            }

            int offset = this.vertexBuffer.Count;

            for (int index = 0; index < vertices.Length; index++)
            {
                this.vertexBuffer.Add(vertices[index]);
            }

            for (int index = 0; index < indices.Length; index++)
            {
                int vertexIndex = indices[index];
                if (vertexIndex < 0 || vertexIndex >= vertices.Length)
                {
                    throw new ArgumentOutOfRangeException(nameof(indices), vertexIndex, "索引超出顶点范围。");
                }

                this.indexBuffer.Add(offset + vertexIndex);
            }
        }

        /// <summary>
        /// 切换裁剪矩形。切换前先提交当前批次，避免已攒的图元被新裁剪影响。
        /// </summary>
        /// <param name="rectangle">裁剪矩形（屏幕像素），null 表示取消裁剪。</param>
        public void SetClipRectangle(RectF? rectangle)
        {
            if (this.disposed)
            {
                return;
            }

            this.Flush();

            if (rectangle == null)
            {
                bool cleared = SDL3.SDL_SetRenderClipRect(this.handle, null);
                if (cleared == false)
                {
                    throw new InvalidOperationException("清除裁剪失败：" + SDL3.SDL_GetError());
                }

                return;
            }

            RectF rect = rectangle.Value;
            SDL_Rect clip = default(SDL_Rect);
            clip.x = (int)MathF.Floor(rect.X);
            clip.y = (int)MathF.Floor(rect.Y);
            clip.w = (int)MathF.Ceiling(rect.Right) - clip.x;
            clip.h = (int)MathF.Ceiling(rect.Bottom) - clip.y;

            if (clip.w < 0)
            {
                clip.w = 0;
            }

            if (clip.h < 0)
            {
                clip.h = 0;
            }

            bool applied = SDL3.SDL_SetRenderClipRect(this.handle, &clip);
            if (applied == false)
            {
                throw new InvalidOperationException("设置裁剪失败：" + SDL3.SDL_GetError());
            }
        }

        /// <summary>
        /// 把纹理绘制到目标矩形。绘制前先提交已攒的图元，避免批次跨越纹理状态。
        /// </summary>
        /// <param name="texture">纹理。</param>
        /// <param name="destination">目标矩形（屏幕逻辑像素）。</param>
        /// <param name="tint">染色；白色表示原样。</param>
        /// <param name="source">源矩形（纹理像素）；null 表示整张。</param>
        /// <exception cref="ArgumentException">纹理不是 SDL 纹理时抛出。</exception>
        public void DrawTexture(ITexture texture, RectF? source, RectF destination, Color tint)
        {
            if (this.disposed)
            {
                return;
            }

            SdlTexture? sdlTexture = texture as SdlTexture;
            if (sdlTexture == null)
            {
                throw new ArgumentException("纹理不是 SDL 实现。", nameof(texture));
            }

            this.Flush();

            SDL3.SDL_SetTextureColorMod(sdlTexture.Handle, tint.R, tint.G, tint.B);
            SDL3.SDL_SetTextureAlphaMod(sdlTexture.Handle, tint.A);

            SDL_FRect sourceRect = default(SDL_FRect);
            if (source != null)
            {
                RectF region = source.Value;
                sourceRect.x = region.X;
                sourceRect.y = region.Y;
                sourceRect.w = region.Width;
                sourceRect.h = region.Height;
            }

            SDL_FRect* sourcePointer = null;
            if (source != null)
            {
                sourcePointer = &sourceRect;
            }

            SDL_FRect destinationRect = default(SDL_FRect);
            destinationRect.x = destination.X;
            destinationRect.y = destination.Y;
            destinationRect.w = destination.Width;
            destinationRect.h = destination.Height;

            bool ok = SDL3.SDL_RenderTexture(this.handle, sdlTexture.Handle, sourcePointer, &destinationRect);
            if (ok == false)
            {
                throw new InvalidOperationException("绘制纹理失败：" + SDL3.SDL_GetError());
            }
        }

        /// <summary>
        /// 从像素表面创建纹理，供字体等模块使用。
        /// </summary>
        /// <param name="surface">SDL 表面。</param>
        /// <returns>包装后的纹理。</returns>
        /// <exception cref="InvalidOperationException">创建失败时抛出。</exception>
        internal SdlTexture CreateTextureFromSurface(SDL_Surface* surface)
        {
            SDL_Texture* texture = SDL3.SDL_CreateTextureFromSurface(this.handle, surface);
            if (texture == null)
            {
                throw new InvalidOperationException("创建纹理失败：" + SDL3.SDL_GetError());
            }

            bool blendOk = SDL3.SDL_SetTextureBlendMode(texture, SDL_BlendMode.SDL_BLENDMODE_BLEND);
            if (blendOk == false)
            {
                SDL3.SDL_DestroyTexture(texture);
                throw new InvalidOperationException("设置纹理混合模式失败：" + SDL3.SDL_GetError());
            }

            return new SdlTexture(texture);
        }

        /// <summary>
        /// 提交剩余图元并呈现到窗口。
        /// </summary>
        public void EndFrame()
        {
            if (this.disposed)
            {
                return;
            }

            this.Flush();

            bool presentOk = SDL3.SDL_RenderPresent(this.handle);
            if (presentOk == false)
            {
                throw new InvalidOperationException("提交帧失败：" + SDL3.SDL_GetError());
            }
        }

        /// <summary>
        /// 提交当前批次。没有待提交数据时什么也不做。
        /// </summary>
        private void Flush()
        {
            int vertexCount = this.vertexBuffer.Count;
            if (vertexCount == 0)
            {
                return;
            }

            int indexCount = this.indexBuffer.Count;
            this.EnsureScratchCapacity(vertexCount, indexCount);

            for (int index = 0; index < vertexCount; index++)
            {
                this.vertexScratch[index] = ToSdlVertex(this.vertexBuffer[index]);
            }

            for (int index = 0; index < indexCount; index++)
            {
                this.indexScratch[index] = this.indexBuffer[index];
            }

            fixed (SDL_Vertex* vertices = this.vertexScratch)
            {
                fixed (int* indices = this.indexScratch)
                {
                    // 本里程碑还没有纹理，纹理参数传 null。
                    SDL_Texture* noTexture = null;
                    bool ok = SDL3.SDL_RenderGeometry(this.handle, noTexture, vertices, vertexCount, indices, indexCount);
                    if (ok == false)
                    {
                        throw new InvalidOperationException("提交几何图元失败：" + SDL3.SDL_GetError());
                    }
                }
            }

            this.vertexBuffer.Clear();
            this.indexBuffer.Clear();
            this.flushCount = this.flushCount + 1;
        }

        /// <summary>
        /// 确保转换缓冲区足够大。
        /// </summary>
        /// <param name="vertexCount">所需顶点数。</param>
        /// <param name="indexCount">所需索引数。</param>
        private void EnsureScratchCapacity(int vertexCount, int indexCount)
        {
            if (this.vertexScratch.Length < vertexCount)
            {
                this.vertexScratch = new SDL_Vertex[vertexCount];
            }

            if (this.indexScratch.Length < indexCount)
            {
                this.indexScratch = new int[indexCount];
            }
        }

        /// <summary>
        /// 把框架顶点转换为 SDL 顶点（颜色从 0..255 转为 0..1）。
        /// </summary>
        /// <param name="vertex">框架顶点。</param>
        /// <returns>SDL 顶点。</returns>
        private static SDL_Vertex ToSdlVertex(Vertex vertex)
        {
            SDL_Vertex result = default(SDL_Vertex);
            result.position.x = vertex.Position.X;
            result.position.y = vertex.Position.Y;
            result.color.r = vertex.Color.R / 255.0f;
            result.color.g = vertex.Color.G / 255.0f;
            result.color.b = vertex.Color.B / 255.0f;
            result.color.a = vertex.Color.A / 255.0f;
            result.tex_coord.x = vertex.TextureCoordinate.X;
            result.tex_coord.y = vertex.TextureCoordinate.Y;
            return result;
        }

        /// <summary>
        /// 丢弃未提交的图元并销毁渲染器。重复调用安全。
        /// </summary>
        public void Dispose()
        {
            if (this.disposed)
            {
                return;
            }

            this.disposed = true;
            this.vertexBuffer.Clear();
            this.indexBuffer.Clear();

            if (this.handle != null)
            {
                SDL3.SDL_DestroyRenderer(this.handle);
                this.handle = null;
            }
        }
    }
}
