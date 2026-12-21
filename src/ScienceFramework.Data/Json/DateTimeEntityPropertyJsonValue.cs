using System;

namespace ScienceFramework.Data.Json
{
    /// <summary>时间属性值的 JSON 表示。</summary>
    internal sealed class DateTimeEntityPropertyJsonValue : EntityPropertyJsonValue
    {
        private DateTimeOffset value;

        /// <summary>创建 Unix 纪元时间属性。</summary>
        public DateTimeEntityPropertyJsonValue()
        {
            this.value = DateTimeOffset.UnixEpoch;
        }

        /// <summary>带时区偏移的时间值。</summary>
        public DateTimeOffset Value
        {
            get
            {
                return this.value;
            }

            set
            {
                this.value = value;
            }
        }
    }
}
