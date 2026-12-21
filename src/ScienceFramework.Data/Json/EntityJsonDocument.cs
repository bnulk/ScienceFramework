using System;

namespace ScienceFramework.Data.Json
{
    /// <summary>实体 JSON 的根文档，包含 schema 版本、类型 id 和实体正文。</summary>
    internal sealed class EntityJsonDocument
    {
        private int schemaVersion;
        private string typeId;
        private EntityJsonRecord entity;

        /// <summary>创建空实体 JSON 文档。</summary>
        public EntityJsonDocument()
        {
            this.schemaVersion = EntityJsonSchema.CurrentVersion;
            this.typeId = string.Empty;
            this.entity = new EntityJsonRecord();
        }

        /// <summary>JSON schema 版本。</summary>
        public int SchemaVersion
        {
            get
            {
                return this.schemaVersion;
            }

            set
            {
                this.schemaVersion = value;
            }
        }

        /// <summary>实体类型 id。</summary>
        public string TypeId
        {
            get
            {
                return this.typeId;
            }

            set
            {
                if (value == null)
                {
                    throw new ArgumentNullException(nameof(this.TypeId));
                }

                this.typeId = value;
            }
        }

        /// <summary>实体正文。</summary>
        public EntityJsonRecord Entity
        {
            get
            {
                return this.entity;
            }

            set
            {
                if (value == null)
                {
                    throw new ArgumentNullException(nameof(this.Entity));
                }

                this.entity = value;
            }
        }
    }
}
