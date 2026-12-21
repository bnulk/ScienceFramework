namespace ScienceFramework.Data.Json
{
    /// <summary>布尔属性值的 JSON 表示。</summary>
    internal sealed class BooleanEntityPropertyJsonValue : EntityPropertyJsonValue
    {
        private bool value;

        /// <summary>创建 false 属性。</summary>
        public BooleanEntityPropertyJsonValue()
        {
            this.value = false;
        }

        /// <summary>布尔值。</summary>
        public bool Value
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
