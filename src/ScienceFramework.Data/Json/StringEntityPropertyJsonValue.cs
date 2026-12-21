using System;

namespace ScienceFramework.Data.Json
{
    /// <summary>字符串属性值的 JSON 表示。</summary>
    internal sealed class StringEntityPropertyJsonValue : EntityPropertyJsonValue
    {
        private string value;

        /// <summary>创建空字符串属性值。</summary>
        public StringEntityPropertyJsonValue()
        {
            this.value = string.Empty;
        }

        /// <summary>字符串值。</summary>
        public string Value
        {
            get
            {
                return this.value;
            }

            set
            {
                if (value == null)
                {
                    throw new ArgumentNullException(nameof(this.Value));
                }

                this.value = value;
            }
        }
    }
}
