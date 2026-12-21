using System;
using System.Collections.Generic;
using System.Globalization;

namespace ScienceFramework.UI
{
    /// <summary>
    /// 属性面板的一项描述：稳定 id、显示标签、编辑器种类和显式值访问器。
    /// <para>
    /// 描述符不检查对象成员，不读取特性，也不调用反射。应用必须为每个属性显式提供一个
    /// <see cref="PropertyAccessor"/>，因此属性集合在裁剪和 NativeAOT 下都可静态分析。
    /// </para>
    /// </summary>
    public sealed class PropertyDescriptor
    {
        private readonly string id;
        private readonly string label;
        private readonly PropertyEditorKind kind;
        private readonly PropertyAccessor accessor;
        private readonly TextBoxState textEditorState;
        private readonly float minimum;
        private readonly float maximum;
        private readonly string[] choices;
        private readonly PopupMenuState choiceMenuState;
        private readonly PopupMenuItem[] choiceMenuItems;

        private PropertyDescriptor(
            string id,
            string label,
            PropertyEditorKind kind,
            PropertyAccessor accessor,
            float minimum,
            float maximum,
            string[] choices)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("属性 id 不能为空。", nameof(id));
            }

            if (string.IsNullOrWhiteSpace(label))
            {
                throw new ArgumentException("属性标签不能为空。", nameof(label));
            }

            if (accessor == null)
            {
                throw new ArgumentNullException(nameof(accessor));
            }

            if (maximum <= minimum)
            {
                throw new ArgumentOutOfRangeException(nameof(maximum), maximum, "数字属性最大值必须大于最小值。");
            }

            this.id = id;
            this.label = label;
            this.kind = kind;
            this.accessor = accessor;
            this.textEditorState = new TextBoxState(accessor.GetText());
            this.minimum = minimum;
            this.maximum = maximum;
            this.choices = choices;
            this.choiceMenuState = new PopupMenuState("choice-menu");
            this.choiceMenuItems = new PopupMenuItem[choices.Length];
            for (int index = 0; index < choices.Length; index++)
            {
                string itemId = "option-" + index.ToString(CultureInfo.InvariantCulture);
                this.choiceMenuItems[index] = new PopupMenuItem(itemId, choices[index], true);
            }
        }

        /// <summary>稳定属性 id。</summary>
        public string Id
        {
            get
            {
                return this.id;
            }
        }

        /// <summary>属性显示标签。</summary>
        public string Label
        {
            get
            {
                return this.label;
            }
        }

        /// <summary>编辑器种类。</summary>
        public PropertyEditorKind Kind
        {
            get
            {
                return this.kind;
            }
        }

        /// <summary>显式值访问器。</summary>
        public PropertyAccessor Accessor
        {
            get
            {
                return this.accessor;
            }
        }

        /// <summary>数字属性的最小值。</summary>
        public float Minimum
        {
            get
            {
                return this.minimum;
            }
        }

        /// <summary>数字属性的最大值。</summary>
        public float Maximum
        {
            get
            {
                return this.maximum;
            }
        }

        /// <summary>选项属性的标签列表。</summary>
        public IReadOnlyList<string> Choices
        {
            get
            {
                return this.choices;
            }
        }
        /// <summary>选项属性的弹出菜单当前是否打开。</summary>
        public bool IsChoiceMenuOpen
        {
            get
            {
                return this.choiceMenuState.IsOpen;
            }
        }

        /// <summary>文本属性复用的跨帧编辑状态。</summary>
        internal TextBoxState TextEditorState
        {
            get
            {
                return this.textEditorState;
            }
        }

        /// <summary>选项属性复用的弹出菜单状态。</summary>
        internal PopupMenuState ChoiceMenuState
        {
            get
            {
                return this.choiceMenuState;
            }
        }

        /// <summary>选项属性对应的菜单项。</summary>
        internal PopupMenuItem[] ChoiceMenuItems
        {
            get
            {
                return this.choiceMenuItems;
            }
        }

        /// <summary>创建单行文本属性描述符。</summary>
        /// <param name="id">稳定属性 id。</param>
        /// <param name="label">显示标签。</param>
        /// <param name="accessor">显式值访问器。</param>
        /// <returns>文本属性描述符。</returns>
        public static PropertyDescriptor CreateText(string id, string label, PropertyAccessor accessor)
        {
            string[] emptyChoices = new string[0];
            return new PropertyDescriptor(id, label, PropertyEditorKind.Text, accessor, 0.0f, 1.0f, emptyChoices);
        }

        /// <summary>创建布尔属性描述符。</summary>
        /// <param name="id">稳定属性 id。</param>
        /// <param name="label">显示标签。</param>
        /// <param name="accessor">显式值访问器；文本应为可解析的布尔值。</param>
        /// <returns>布尔属性描述符。</returns>
        public static PropertyDescriptor CreateBoolean(string id, string label, PropertyAccessor accessor)
        {
            string[] emptyChoices = new string[0];
            return new PropertyDescriptor(id, label, PropertyEditorKind.Boolean, accessor, 0.0f, 1.0f, emptyChoices);
        }

        /// <summary>创建有界数字属性描述符。</summary>
        /// <param name="id">稳定属性 id。</param>
        /// <param name="label">显示标签。</param>
        /// <param name="accessor">显式值访问器；文本使用不变文化解析。</param>
        /// <param name="minimum">允许的最小值。</param>
        /// <param name="maximum">允许的最大值，必须大于最小值。</param>
        /// <returns>数字属性描述符。</returns>
        public static PropertyDescriptor CreateNumber(
            string id,
            string label,
            PropertyAccessor accessor,
            float minimum,
            float maximum)
        {
            if (float.IsFinite(minimum) == false)
            {
                throw new ArgumentOutOfRangeException(nameof(minimum), minimum, "最小值必须是有限值。");
            }

            if (float.IsFinite(maximum) == false)
            {
                throw new ArgumentOutOfRangeException(nameof(maximum), maximum, "最大值必须是有限值。");
            }

            string[] emptyChoices = new string[0];
            return new PropertyDescriptor(id, label, PropertyEditorKind.Number, accessor, minimum, maximum, emptyChoices);
        }

        /// <summary>创建固定选项属性描述符。</summary>
        /// <param name="id">稳定属性 id。</param>
        /// <param name="label">显示标签。</param>
        /// <param name="accessor">显式值访问器。</param>
        /// <param name="options">至少包含一个非空选项。</param>
        /// <returns>选项属性描述符。</returns>
        /// <exception cref="ArgumentException">选项为空或包含空项时抛出。</exception>
        public static PropertyDescriptor CreateChoice(
            string id,
            string label,
            PropertyAccessor accessor,
            IReadOnlyList<string> options)
        {
            if (options == null)
            {
                throw new ArgumentNullException(nameof(options));
            }

            if (options.Count == 0)
            {
                throw new ArgumentException("选项属性至少需要一个选项。", nameof(options));
            }

            string[] copiedOptions = new string[options.Count];
            for (int index = 0; index < options.Count; index++)
            {
                string option = options[index];
                if (string.IsNullOrWhiteSpace(option))
                {
                    throw new ArgumentException("选项文字不能为空。", nameof(options));
                }

                copiedOptions[index] = option;
            }

            return new PropertyDescriptor(id, label, PropertyEditorKind.Choice, accessor, 0.0f, 1.0f, copiedOptions);
        }
        /// <summary>读取布尔值；无法解析时使用 false。</summary>
        /// <returns>当前布尔值。</returns>
        internal bool GetBooleanValue()
        {
            bool value;
            if (bool.TryParse(this.accessor.GetText(), out value))
            {
                return value;
            }

            return false;
        }

        /// <summary>读取数字值；无法解析时使用最小值。</summary>
        /// <returns>当前数字值。</returns>
        internal float GetNumberValue()
        {
            float value;
            if (float.TryParse(this.accessor.GetText(), NumberStyles.Float, CultureInfo.InvariantCulture, out value))
            {
                return value;
            }

            return this.minimum;
        }

        /// <summary>取得当前选项下标；没有匹配项时返回 0。</summary>
        /// <returns>当前选项下标。</returns>
        internal int GetChoiceIndex()
        {
            string current = this.accessor.GetText();
            for (int index = 0; index < this.choices.Length; index++)
            {
                if (string.Equals(current, this.choices[index], StringComparison.Ordinal))
                {
                    return index;
                }
            }

            return 0;
        }

        /// <summary>把外部值同步到文本框状态；文本未变化时不重置光标。</summary>
        internal void SyncTextFromAccessor()
        {
            string current = this.accessor.GetText();
            if (string.Equals(this.textEditorState.Text, current, StringComparison.Ordinal) == false)
            {
                this.textEditorState.SetText(current);
            }
        }

        /// <summary>把数字值写回访问器。</summary>
        /// <param name="value">新值。</param>
        internal void SetNumberValue(float value)
        {
            this.accessor.SetText(value.ToString("R", CultureInfo.InvariantCulture));
        }

        /// <summary>把选项下标写回访问器。</summary>
        /// <param name="index">选项下标。</param>
        internal void SetChoiceIndex(int index)
        {
            if (index < 0 || index >= this.choices.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(index), index, "选项下标越界。");
            }

            this.accessor.SetText(this.choices[index]);
        }
    }
}

