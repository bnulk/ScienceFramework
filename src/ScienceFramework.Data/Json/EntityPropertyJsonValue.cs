using System.Text.Json.Serialization;

namespace ScienceFramework.Data.Json
{
    /// <summary>
    /// 实体属性值的多态 JSON 基类。判别字段名固定为 <c>kind</c>。
    /// 只有显式列出的派生类型允许序列化，避免任意 CLR 对象进入 JSON。
    /// </summary>
    [JsonPolymorphic(TypeDiscriminatorPropertyName = "kind")]
    [JsonDerivedType(typeof(StringEntityPropertyJsonValue), "string")]
    [JsonDerivedType(typeof(IntegerEntityPropertyJsonValue), "integer")]
    [JsonDerivedType(typeof(NumberEntityPropertyJsonValue), "number")]
    [JsonDerivedType(typeof(BooleanEntityPropertyJsonValue), "boolean")]
    [JsonDerivedType(typeof(DateTimeEntityPropertyJsonValue), "dateTime")]
    [JsonDerivedType(typeof(StringListEntityPropertyJsonValue), "stringList")]
    internal abstract class EntityPropertyJsonValue
    {
        private string name;

        /// <summary>创建名称初始化为空串的多态属性值。</summary>
        protected EntityPropertyJsonValue()
        {
            this.name = string.Empty;
        }

        /// <summary>稳定属性字段名。</summary>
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
                    throw new System.ArgumentNullException(nameof(this.Name));
                }

                this.name = value;
            }
        }
    }
}
