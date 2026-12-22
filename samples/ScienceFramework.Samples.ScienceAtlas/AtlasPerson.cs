using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Text;

namespace ScienceFramework.Samples.ScienceAtlas
{
    /// <summary>
    /// 科学家静态记录。字段与 content/scienceatlas/v1/scientists.json 一一对应，
    /// 但只保留步骤 48 展示需要的字段。
    /// </summary>
    internal sealed class AtlasPerson
    {
        private readonly string id;
        private readonly string name;
        private readonly string englishName;
        private readonly string born;
        private readonly string died;
        private readonly string summary;
        private readonly string archiveNumber;
        private readonly string archiveStatus;
        private readonly string verificationStatus;
        private readonly ReadOnlyCollection<string> fields;
        private readonly ReadOnlyCollection<string> sources;

        /// <summary>
        /// 创建科学家记录。
        /// </summary>
        internal AtlasPerson(
            string id,
            string name,
            string englishName,
            string born,
            string died,
            string summary,
            string archiveNumber,
            string archiveStatus,
            string verificationStatus,
            IReadOnlyList<string> fields,
            IReadOnlyList<string> sources)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("科学家 id 不能为空。", nameof(id));
            }

            if (name == null)
            {
                throw new ArgumentNullException(nameof(name));
            }

            if (englishName == null)
            {
                throw new ArgumentNullException(nameof(englishName));
            }

            if (born == null)
            {
                throw new ArgumentNullException(nameof(born));
            }

            if (died == null)
            {
                throw new ArgumentNullException(nameof(died));
            }

            if (summary == null)
            {
                throw new ArgumentNullException(nameof(summary));
            }

            if (archiveNumber == null)
            {
                throw new ArgumentNullException(nameof(archiveNumber));
            }

            if (archiveStatus == null)
            {
                throw new ArgumentNullException(nameof(archiveStatus));
            }

            if (verificationStatus == null)
            {
                throw new ArgumentNullException(nameof(verificationStatus));
            }

            if (fields == null)
            {
                throw new ArgumentNullException(nameof(fields));
            }

            if (sources == null)
            {
                throw new ArgumentNullException(nameof(sources));
            }

            List<string> fieldCopy = new List<string>(fields.Count);
            for (int index = 0; index < fields.Count; index++)
            {
                fieldCopy.Add(fields[index]);
            }

            List<string> sourceCopy = new List<string>(sources.Count);
            for (int index = 0; index < sources.Count; index++)
            {
                sourceCopy.Add(sources[index]);
            }

            this.id = id;
            this.name = name;
            this.englishName = englishName;
            this.born = born;
            this.died = died;
            this.summary = summary;
            this.archiveNumber = archiveNumber;
            this.archiveStatus = archiveStatus;
            this.verificationStatus = verificationStatus;
            this.fields = new ReadOnlyCollection<string>(fieldCopy);
            this.sources = new ReadOnlyCollection<string>(sourceCopy);
        }

        /// <summary>稳定人物 id。</summary>
        internal string Id
        {
            get
            {
                return this.id;
            }
        }

        /// <summary>中文名称。</summary>
        internal string Name
        {
            get
            {
                return this.name;
            }
        }

        /// <summary>英文名称；未录入时为空串。</summary>
        internal string EnglishName
        {
            get
            {
                return this.englishName;
            }
        }

        /// <summary>出生信息原文。</summary>
        internal string Born
        {
            get
            {
                return this.born;
            }
        }

        /// <summary>去世信息原文。</summary>
        internal string Died
        {
            get
            {
                return this.died;
            }
        }

        /// <summary>中文简介。</summary>
        internal string Summary
        {
            get
            {
                return this.summary;
            }
        }

        /// <summary>档案编号。</summary>
        internal string ArchiveNumber
        {
            get
            {
                return this.archiveNumber;
            }
        }

        /// <summary>档案状态。</summary>
        internal string ArchiveStatus
        {
            get
            {
                return this.archiveStatus;
            }
        }

        /// <summary>核验状态。</summary>
        internal string VerificationStatus
        {
            get
            {
                return this.verificationStatus;
            }
        }

        /// <summary>研究领域代码。</summary>
        internal IReadOnlyList<string> Fields
        {
            get
            {
                return this.fields;
            }
        }

        /// <summary>来源 id 列表。</summary>
        internal IReadOnlyList<string> Sources
        {
            get
            {
                return this.sources;
            }
        }

        /// <summary>生成生卒显示文本。</summary>
        internal string FormatLifeSpan()
        {
            if (this.born.Length == 0 && this.died.Length == 0)
            {
                return "未录入";
            }

            StringBuilder builder = new StringBuilder();
            if (this.born.Length > 0)
            {
                builder.Append(this.born);
            }
            else
            {
                builder.Append("?");
            }

            builder.Append(" - ");
            if (this.died.Length > 0)
            {
                builder.Append(this.died);
            }
            else
            {
                builder.Append("?");
            }

            return builder.ToString();
        }
    }
}
