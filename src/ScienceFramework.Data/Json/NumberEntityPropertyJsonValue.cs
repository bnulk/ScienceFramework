namespace ScienceFramework.Data.Json
{
    /// <summary>双精度浮点属性值的 JSON 表示。</summary>
    internal sealed class NumberEntityPropertyJsonValue : EntityPropertyJsonValue
    {
        private double value;

        /// <summary>创建零值浮点属性。</summary>
        public NumberEntityPropertyJsonValue()
        {
            this.value = 0.0;
        }

        /// <summary>浮点值。</summary>
        public double Value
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
