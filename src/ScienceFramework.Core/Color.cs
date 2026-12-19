namespace ScienceFramework.Core
{
    /// <summary>
    /// 8 位 RGBA 颜色。
    /// <para>
    /// 使用字节分量而不是浮点分量：显示设备的最终精度就是 8 位，
    /// 在接口层保留浮点只会制造"看起来能表示更多"的错觉。
    /// </para>
    /// </summary>
    public readonly struct Color
    {
        /// <summary>红色分量。</summary>
        public readonly byte R;

        /// <summary>绿色分量。</summary>
        public readonly byte G;

        /// <summary>蓝色分量。</summary>
        public readonly byte B;

        /// <summary>透明度分量，255 表示完全不透明。</summary>
        public readonly byte A;

        /// <summary>
        /// 构造颜色。
        /// </summary>
        /// <param name="r">红色。</param>
        /// <param name="g">绿色。</param>
        /// <param name="b">蓝色。</param>
        /// <param name="a">透明度。</param>
        public Color(byte r, byte g, byte b, byte a)
        {
            this.R = r;
            this.G = g;
            this.B = b;
            this.A = a;
        }

        /// <summary>
        /// 用红绿蓝三分量构造不透明颜色。
        /// </summary>
        /// <param name="r">红色。</param>
        /// <param name="g">绿色。</param>
        /// <param name="b">蓝色。</param>
        /// <returns>不透明颜色。</returns>
        public static Color FromRgb(byte r, byte g, byte b)
        {
            return new Color(r, g, b, 255);
        }

        /// <summary>黑色。</summary>
        public static Color Black
        {
            get
            {
                return new Color(0, 0, 0, 255);
            }
        }

        /// <summary>白色。</summary>
        public static Color White
        {
            get
            {
                return new Color(255, 255, 255, 255);
            }
        }
    }
}