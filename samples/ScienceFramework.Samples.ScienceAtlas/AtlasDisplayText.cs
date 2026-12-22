using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace ScienceFramework.Samples.ScienceAtlas
{
    /// <summary>
    /// 数据代码到中文显示文本的映射。这里是纯展示转换，不修改静态数据。
    /// </summary>
    internal static class AtlasDisplayText
    {
        private static readonly Dictionary<string, string> FieldNames = CreateFieldNames();
        private static readonly Dictionary<string, string> RoleNames = CreateRoleNames();
        private static readonly Dictionary<string, string> KindNames = CreateKindNames();
        private static readonly Dictionary<string, string> VerificationNames = CreateVerificationNames();

        /// <summary>研究领域代码转中文。</summary>
        internal static string FormatField(string field)
        {
            string? name;
            if (FieldNames.TryGetValue(field, out name))
            {
                return name;
            }

            return field;
        }

        /// <summary>参与者角色代码转中文。</summary>
        internal static string FormatRole(string role)
        {
            string? name;
            if (RoleNames.TryGetValue(role, out name))
            {
                return name;
            }

            if (string.IsNullOrWhiteSpace(role))
            {
                return "参与者";
            }

            return role;
        }

        /// <summary>事件类型代码转中文。</summary>
        internal static string FormatKind(string kind)
        {
            string? name;
            if (KindNames.TryGetValue(kind, out name))
            {
                return name;
            }

            return kind;
        }

        /// <summary>核验状态代码转中文。</summary>
        internal static string FormatVerification(string status)
        {
            string? name;
            if (VerificationNames.TryGetValue(status, out name))
            {
                return name;
            }

            if (string.IsNullOrWhiteSpace(status))
            {
                return "未标注";
            }

            return status;
        }

        /// <summary>把字段代码数组拼接为中文。</summary>
        internal static string FormatFields(IReadOnlyList<string> fields)
        {
            if (fields.Count == 0)
            {
                return "未录入";
            }

            StringBuilder builder = new StringBuilder();
            for (int index = 0; index < fields.Count; index++)
            {
                if (index > 0)
                {
                    builder.Append(" / ");
                }

                builder.Append(FormatField(fields[index]));
            }

            return builder.ToString();
        }

        /// <summary>把演示坐标格式化为屏幕可读文本。</summary>
        internal static string FormatCoordinate(double longitude, double latitude)
        {
            string northSouth = latitude >= 0.0 ? "N" : "S";
            string eastWest = longitude >= 0.0 ? "E" : "W";
            return string.Format(
                CultureInfo.InvariantCulture,
                "{0:F1}°{1} · {2:F1}°{3}（演示锚点）",
                Math.Abs(latitude),
                northSouth,
                Math.Abs(longitude),
                eastWest);
        }

        /// <summary>创建字段名表。</summary>
        private static Dictionary<string, string> CreateFieldNames()
        {
            Dictionary<string, string> result = new Dictionary<string, string>(StringComparer.Ordinal);
            result.Add("physics", "物理学");
            result.Add("chemistry", "化学");
            result.Add("quantum-chemistry", "量子化学");
            result.Add("computational-chemistry", "计算化学");
            result.Add("density-functional-theory", "密度泛函理论");
            result.Add("mathematics", "数学");
            result.Add("spectroscopy", "光谱学");
            result.Add("crystallography", "晶体学");
            return result;
        }

        /// <summary>创建角色名表。</summary>
        private static Dictionary<string, string> CreateRoleNames()
        {
            Dictionary<string, string> result = new Dictionary<string, string>(StringComparer.Ordinal);
            result.Add("originator", "提出者");
            result.Add("co-originator", "共同提出者");
            result.Add("participant", "参与者");
            result.Add("observer", "观察者");
            result.Add("theorist", "理论提出者");
            return result;
        }

        /// <summary>创建事件类型名表。</summary>
        private static Dictionary<string, string> CreateKindNames()
        {
            Dictionary<string, string> result = new Dictionary<string, string>(StringComparer.Ordinal);
            result.Add("experiment", "实验");
            result.Add("observation", "观测");
            result.Add("theory", "理论");
            result.Add("discovery", "发现");
            return result;
        }

        /// <summary>创建核验状态名表。</summary>
        private static Dictionary<string, string> CreateVerificationNames()
        {
            Dictionary<string, string> result = new Dictionary<string, string>(StringComparer.Ordinal);
            result.Add("archive-only", "仅档案整理，尚未外部核验");
            result.Add("partial", "部分外部核验");
            result.Add("verified", "已核验");
            return result;
        }
    }
}
