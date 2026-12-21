namespace ScienceFramework.Core
{
    /// <summary>文本剪贴板抽象。</summary>
    public interface IClipboard
    {
        /// <summary>剪贴板是否包含非空文本。</summary>
        bool HasText { get; }

        /// <summary>读取文本；没有文本时返回空字符串。</summary>
        /// <returns>剪贴板文本。</returns>
        string GetText();

        /// <summary>写入文本。</summary>
        /// <param name="text">待写入文本。</param>
        void SetText(string text);
    }
}
