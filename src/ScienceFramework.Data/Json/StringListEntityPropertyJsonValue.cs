using System;
using System.Collections.Generic;

namespace ScienceFramework.Data.Json
{
    /// <summary>字符串列表属性值的 JSON 表示。</summary>
    internal sealed class StringListEntityPropertyJsonValue : EntityPropertyJsonValue
    {
        private List<string> value;

        /// <summary>创建空列表属性。</summary>
        public StringListEntityPropertyJsonValue()
        {
            this.value = new List<string>();
        }

        /// <summary>字符串列表。</summary>
        public List<string> Value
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
