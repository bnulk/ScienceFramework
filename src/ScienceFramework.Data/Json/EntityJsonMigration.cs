using System;
using System.Text.Json.Nodes;

namespace ScienceFramework.Data.Json
{
    /// <summary>一个显式的相邻 schema 版本迁移函数。</summary>
    public sealed class EntityJsonMigration
    {
        private readonly int fromVersion;
        private readonly int toVersion;
        private readonly Action<JsonObject> migrate;

        /// <summary>创建从一个版本迁移到下一个版本的函数。</summary>
        /// <param name="fromVersion">源版本，不能为负数。</param>
        /// <param name="toVersion">目标版本，必须等于源版本加一。</param>
        /// <param name="migrate">原地修改 JSON 对象的显式迁移函数。</param>
        /// <exception cref="ArgumentOutOfRangeException">版本号非法时抛出。</exception>
        /// <exception cref="ArgumentNullException"><paramref name="migrate"/> 为 null 时抛出。</exception>
        public EntityJsonMigration(int fromVersion, int toVersion, Action<JsonObject> migrate)
        {
            if (fromVersion < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(fromVersion), fromVersion, "源 schema 版本不能为负数。");
            }

            if (toVersion != fromVersion + 1)
            {
                throw new ArgumentOutOfRangeException(nameof(toVersion), toVersion, "迁移目标版本必须等于源版本加一。");
            }

            if (migrate == null)
            {
                throw new ArgumentNullException(nameof(migrate));
            }

            this.fromVersion = fromVersion;
            this.toVersion = toVersion;
            this.migrate = migrate;
        }

        /// <summary>源 schema 版本。</summary>
        public int FromVersion
        {
            get
            {
                return this.fromVersion;
            }
        }

        /// <summary>目标 schema 版本。</summary>
        public int ToVersion
        {
            get
            {
                return this.toVersion;
            }
        }

        /// <summary>原地执行迁移。</summary>
        /// <param name="document">待迁移的 JSON 根对象。</param>
        /// <exception cref="ArgumentNullException"><paramref name="document"/> 为 null 时抛出。</exception>
        public void Apply(JsonObject document)
        {
            if (document == null)
            {
                throw new ArgumentNullException(nameof(document));
            }

            this.migrate(document);
        }
    }
}
