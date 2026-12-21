using System;
using System.Collections.Generic;

namespace ScienceFramework.Data.Json
{
    /// <summary>实体 JSON 文档中的实体正文。</summary>
    internal sealed class EntityJsonRecord
    {
        private string id;
        private string name;
        private string description;
        private List<string> tags;
        private DateTimeOffset createdAt;
        private DateTimeOffset updatedAt;
        private List<EntityPropertyJsonValue> properties;

        /// <summary>创建空实体 JSON 记录。</summary>
        public EntityJsonRecord()
        {
            this.id = string.Empty;
            this.name = string.Empty;
            this.description = string.Empty;
            this.tags = new List<string>();
            this.createdAt = DateTimeOffset.UnixEpoch;
            this.updatedAt = DateTimeOffset.UnixEpoch;
            this.properties = new List<EntityPropertyJsonValue>();
        }

        /// <summary>实体 id。</summary>
        public string Id
        {
            get
            {
                return this.id;
            }

            set
            {
                if (value == null)
                {
                    throw new ArgumentNullException(nameof(this.Id));
                }

                this.id = value;
            }
        }

        /// <summary>实体名称。</summary>
        public string Name
        {
            get
            {
                return this.name;
            }

            set
            {
                if (value == null)
                {
                    throw new ArgumentNullException(nameof(this.Name));
                }

                this.name = value;
            }
        }

        /// <summary>实体说明。</summary>
        public string Description
        {
            get
            {
                return this.description;
            }

            set
            {
                if (value == null)
                {
                    throw new ArgumentNullException(nameof(this.Description));
                }

                this.description = value;
            }
        }

        /// <summary>标签列表。</summary>
        public List<string> Tags
        {
            get
            {
                return this.tags;
            }

            set
            {
                if (value == null)
                {
                    throw new ArgumentNullException(nameof(this.Tags));
                }

                this.tags = value;
            }
        }

        /// <summary>创建时间。</summary>
        public DateTimeOffset CreatedAt
        {
            get
            {
                return this.createdAt;
            }

            set
            {
                this.createdAt = value;
            }
        }

        /// <summary>最后更新时间。</summary>
        public DateTimeOffset UpdatedAt
        {
            get
            {
                return this.updatedAt;
            }

            set
            {
                this.updatedAt = value;
            }
        }

        /// <summary>多态类型化属性列表。</summary>
        public List<EntityPropertyJsonValue> Properties
        {
            get
            {
                return this.properties;
            }

            set
            {
                if (value == null)
                {
                    throw new ArgumentNullException(nameof(this.Properties));
                }

                this.properties = value;
            }
        }
    }
}
