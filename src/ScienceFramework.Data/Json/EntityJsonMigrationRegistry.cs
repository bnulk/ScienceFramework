using System;
using System.Collections.Generic;
using System.Text.Json.Nodes;

namespace ScienceFramework.Data.Json
{
    /// <summary>
    /// 显式 schema 迁移链。每个版本只能注册一个相邻迁移，旧文档按版本逐级升级，
    /// 不依靠反射、程序集扫描或隐式转换。
    /// </summary>
    public sealed class EntityJsonMigrationRegistry
    {
        private readonly int currentVersion;
        private readonly Dictionary<int, EntityJsonMigration> migrations;

        /// <summary>创建迁移注册表。</summary>
        /// <param name="currentVersion">当前应用支持的 schema 版本，不能为负数。</param>
        /// <exception cref="ArgumentOutOfRangeException">版本号为负数时抛出。</exception>
        public EntityJsonMigrationRegistry(int currentVersion)
        {
            if (currentVersion < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(currentVersion), currentVersion, "schema 版本不能为负数。");
            }

            this.currentVersion = currentVersion;
            this.migrations = new Dictionary<int, EntityJsonMigration>();
        }

        /// <summary>当前支持的 schema 版本。</summary>
        public int CurrentVersion
        {
            get
            {
                return this.currentVersion;
            }
        }

        /// <summary>已注册的迁移数量。</summary>
        public int Count
        {
            get
            {
                return this.migrations.Count;
            }
        }

        /// <summary>注册一个相邻版本迁移。</summary>
        /// <param name="migration">迁移函数。</param>
        /// <exception cref="ArgumentNullException"><paramref name="migration"/> 为 null 时抛出。</exception>
        /// <exception cref="InvalidOperationException">源版本已有迁移，或目标版本超过当前版本时抛出。</exception>
        public void Register(EntityJsonMigration migration)
        {
            if (migration == null)
            {
                throw new ArgumentNullException(nameof(migration));
            }

            if (migration.ToVersion > this.currentVersion)
            {
                throw new InvalidOperationException("迁移目标版本超过当前 schema 版本。");
            }

            if (this.migrations.ContainsKey(migration.FromVersion))
            {
                throw new InvalidOperationException("同一源版本的迁移已注册：" + migration.FromVersion);
            }

            this.migrations.Add(migration.FromVersion, migration);
        }

        /// <summary>把文档从指定版本逐级迁移到当前版本。</summary>
        /// <param name="document">JSON 根对象。</param>
        /// <param name="fromVersion">文档声明的源版本。</param>
        /// <returns>同一个已迁移的 JSON 根对象。</returns>
        /// <exception cref="ArgumentNullException"><paramref name="document"/> 为 null 时抛出。</exception>
        /// <exception cref="EntityJsonValidationException">版本过高或迁移链缺失时抛出。</exception>
        public JsonObject Migrate(JsonObject document, int fromVersion)
        {
            if (document == null)
            {
                throw new ArgumentNullException(nameof(document));
            }

            if (fromVersion < 0)
            {
                throw new EntityJsonValidationException(
                    EntityJsonErrorCode.UnsupportedSchemaVersion,
                    "schemaVersion 不能为负数。");
            }

            if (fromVersion > this.currentVersion)
            {
                throw new EntityJsonValidationException(
                    EntityJsonErrorCode.UnsupportedSchemaVersion,
                    "文档 schemaVersion " + fromVersion + " 高于当前支持版本 " + this.currentVersion + "。");
            }

            int version = fromVersion;
            while (version < this.currentVersion)
            {
                EntityJsonMigration? migration;
                if (this.migrations.TryGetValue(version, out migration) == false)
                {
                    throw new EntityJsonValidationException(
                        EntityJsonErrorCode.MissingMigration,
                        "缺少从 schemaVersion " + version + " 到 " + (version + 1) + " 的迁移函数。");
                }

                migration.Apply(document);
                version = migration.ToVersion;
                document["schemaVersion"] = version;
            }

            return document;
        }
    }
}
