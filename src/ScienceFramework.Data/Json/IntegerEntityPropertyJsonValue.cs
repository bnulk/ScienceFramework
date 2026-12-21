namespace ScienceFramework.Data.Json
{
    /// <summary>64 位整数属性值的 JSON 表示。</summary>
    internal sealed class IntegerEntityPropertyJsonValue : EntityPropertyJsonValue
    {
        private long value;

        /// <summary>创建零值整数属性。</summary>
        public IntegerEntityPropertyJsonValue()
        {
            this.value = 0L;
        }

        /// <summary>整数值。</summary>
        public long Value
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
