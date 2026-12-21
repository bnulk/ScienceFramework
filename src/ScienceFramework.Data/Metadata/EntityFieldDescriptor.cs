using System;

namespace ScienceFramework.Data.Metadata
{
    /// <summary>
    /// EntityType 中一个字段的不可变元数据：稳定名称、规范类型、单位、范围和显示名。
    /// <para>
    /// 本类型不引用 UI 控件或 JSON API。PropertyPanel 适配器可以把字段类型映射为编辑器，
    /// JSON 校验器可以按同一字段类型和范围验证输入，两者共享定义但互不依赖。
    /// </para>
    /// </summary>
    public sealed class EntityFieldDescriptor
    {
        private readonly string name;
        private readonly string displayName;
        private readonly EntityFieldType fieldType;
        private readonly string unit;
        private readonly EntityFieldRange range;

        /// <summary>创建字段描述。</summary>
        /// <param name="name">稳定字段名，不能为空。</param>
        /// <param name="displayName">显示名，不能为空。</param>
        /// <param name="fieldType">规范字段类型。</param>
        /// <param name="unit">单位文本；没有单位时传空串。</param>
        /// <param name="range">数值范围；非数值字段必须使用无界范围。</param>
        /// <exception cref="ArgumentException">名称或显示名为空时抛出。</exception>
        /// <exception cref="ArgumentNullException"><paramref name="unit"/> 为 null 时抛出。</exception>
        /// <exception cref="ArgumentOutOfRangeException">字段类型未知或非数值字段带范围时抛出。</exception>
        public EntityFieldDescriptor(
            string name,
            string displayName,
            EntityFieldType fieldType,
            string? unit,
            EntityFieldRange range)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("字段名称不能为空。", nameof(name));
            }

            if (string.IsNullOrWhiteSpace(displayName))
            {
                throw new ArgumentException("字段显示名不能为空。", nameof(displayName));
            }

            if (unit == null)
            {
                throw new ArgumentNullException(nameof(unit));
            }

            ValidateFieldType(fieldType);
            if (IsNumericType(fieldType) == false && range.HasBounds)
            {
                throw new ArgumentOutOfRangeException(nameof(range), "只有 Integer 或 Number 字段可以设置数值范围。");
            }

            this.name = name;
            this.displayName = displayName;
            this.fieldType = fieldType;
            this.unit = unit;
            this.range = range;
        }

        /// <summary>稳定字段名。</summary>
        public string Name
        {
            get
            {
                return this.name;
            }
        }

        /// <summary>供界面显示的字段名。</summary>
        public string DisplayName
        {
            get
            {
                return this.displayName;
            }
        }

        /// <summary>规范字段类型。</summary>
        public EntityFieldType FieldType
        {
            get
            {
                return this.fieldType;
            }
        }

        /// <summary>单位文本；没有单位时为空串。</summary>
        public string Unit
        {
            get
            {
                return this.unit;
            }
        }

        /// <summary>数值范围；非数值字段为无界范围。</summary>
        public EntityFieldRange Range
        {
            get
            {
                return this.range;
            }
        }

        /// <summary>字段类型是否为 Integer 或 Number。</summary>
        public bool IsNumeric
        {
            get
            {
                return IsNumericType(this.fieldType);
            }
        }

        /// <summary>验证有限数值是否位于字段范围内。</summary>
        /// <param name="value">待验证数值。</param>
        /// <returns>位于范围内时为 true。</returns>
        /// <exception cref="InvalidOperationException">字段不是数值类型时抛出。</exception>
        public bool ContainsNumber(double value)
        {
            if (this.IsNumeric == false)
            {
                throw new InvalidOperationException("字段 '" + this.name + "' 不是数值类型。");
            }

            return this.range.Contains(value);
        }

        /// <summary>判断枚举是否为已知字段类型。</summary>
        private static void ValidateFieldType(EntityFieldType fieldType)
        {
            if (fieldType != EntityFieldType.String
                && fieldType != EntityFieldType.Integer
                && fieldType != EntityFieldType.Number
                && fieldType != EntityFieldType.Boolean
                && fieldType != EntityFieldType.DateTime
                && fieldType != EntityFieldType.StringList)
            {
                throw new ArgumentOutOfRangeException(nameof(fieldType), fieldType, "未知字段类型。");
            }
        }

        /// <summary>判断字段类型是否为数值。</summary>
        private static bool IsNumericType(EntityFieldType fieldType)
        {
            return fieldType == EntityFieldType.Integer || fieldType == EntityFieldType.Number;
        }
    }
}
