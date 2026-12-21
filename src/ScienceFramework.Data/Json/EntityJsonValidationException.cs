using System;

namespace ScienceFramework.Data.Json
{
    /// <summary>实体 JSON 解析或校验失败。</summary>
    public sealed class EntityJsonValidationException : Exception
    {
        private readonly EntityJsonErrorCode code;
        private readonly string? fieldName;

        /// <summary>创建无内部异常的校验异常。</summary>
        /// <param name="code">错误类别。</param>
        /// <param name="message">错误说明。</param>
        public EntityJsonValidationException(EntityJsonErrorCode code, string message)
            : base(message)
        {
            this.code = code;
            this.fieldName = null;
        }

        /// <summary>创建带字段名和内部异常的校验异常。</summary>
        /// <param name="code">错误类别。</param>
        /// <param name="message">错误说明。</param>
        /// <param name="fieldName">相关字段名；与字段无关时为 null。</param>
        /// <param name="innerException">内部异常。</param>
        public EntityJsonValidationException(
            EntityJsonErrorCode code,
            string message,
            string? fieldName,
            Exception? innerException)
            : base(message, innerException)
        {
            this.code = code;
            this.fieldName = fieldName;
        }

        /// <summary>错误类别。</summary>
        public EntityJsonErrorCode Code
        {
            get
            {
                return this.code;
            }
        }

        /// <summary>相关字段名；与字段无关时为 null。</summary>
        public string? FieldName
        {
            get
            {
                return this.fieldName;
            }
        }
    }
}
