using System.Numerics;

namespace ScienceFramework.Core.Events
{
    /// <summary>
    /// 文件拖放：一次事件可能包含多个路径。
    /// </summary>
    public readonly struct FilesDroppedEvent
    {
        /// <summary>拖入的文件路径。</summary>
        public readonly string[] Paths;

        /// <summary>释放位置（逻辑像素）。</summary>
        public readonly Vector2 Position;

        /// <summary>
        /// 创建事件。
        /// </summary>
        /// <param name="paths">文件路径数组（由宿主创建，订阅者不应修改）。</param>
        /// <param name="position">释放位置。</param>
        public FilesDroppedEvent(string[] paths, Vector2 position)
        {
            this.Paths = paths;
            this.Position = position;
        }
    }
}