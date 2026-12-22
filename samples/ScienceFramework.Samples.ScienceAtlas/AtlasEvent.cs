using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;

namespace ScienceFramework.Samples.ScienceAtlas
{
    /// <summary>
    /// 事件静态记录。事件是第一实体，科学家通过 participants 反向关联。
    /// </summary>
    internal sealed class AtlasEvent
    {
        private readonly string id;
        private readonly string title;
        private readonly string kind;
        private readonly double startYear;
        private readonly double endYear;
        private readonly bool hasEndYear;
        private readonly string timeCertainty;
        private readonly string summary;
        private readonly string verificationStatus;
        private readonly ReadOnlyCollection<AtlasParticipant> participants;
        private readonly ReadOnlyCollection<string> tags;
        private readonly ReadOnlyCollection<string> sources;

        /// <summary>
        /// 创建事件记录。
        /// </summary>
        internal AtlasEvent(
            string id,
            string title,
            string kind,
            double startYear,
            double endYear,
            bool hasEndYear,
            string timeCertainty,
            string summary,
            string verificationStatus,
            IReadOnlyList<AtlasParticipant> participants,
            IReadOnlyList<string> tags,
            IReadOnlyList<string> sources)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("事件 id 不能为空。", nameof(id));
            }

            if (title == null)
            {
                throw new ArgumentNullException(nameof(title));
            }

            if (kind == null)
            {
                throw new ArgumentNullException(nameof(kind));
            }

            if (timeCertainty == null)
            {
                throw new ArgumentNullException(nameof(timeCertainty));
            }

            if (summary == null)
            {
                throw new ArgumentNullException(nameof(summary));
            }

            if (verificationStatus == null)
            {
                throw new ArgumentNullException(nameof(verificationStatus));
            }

            if (participants == null)
            {
                throw new ArgumentNullException(nameof(participants));
            }

            if (tags == null)
            {
                throw new ArgumentNullException(nameof(tags));
            }

            if (sources == null)
            {
                throw new ArgumentNullException(nameof(sources));
            }

            if (double.IsFinite(startYear) == false)
            {
                throw new ArgumentOutOfRangeException(nameof(startYear), startYear, "事件起始年份必须是有限值。");
            }

            if (double.IsFinite(endYear) == false || endYear < startYear)
            {
                throw new ArgumentOutOfRangeException(nameof(endYear), endYear, "事件结束年份必须是有限值且不早于起始年份。");
            }

            List<AtlasParticipant> participantCopy = new List<AtlasParticipant>(participants.Count);
            for (int index = 0; index < participants.Count; index++)
            {
                participantCopy.Add(participants[index]);
            }

            List<string> tagCopy = new List<string>(tags.Count);
            for (int index = 0; index < tags.Count; index++)
            {
                tagCopy.Add(tags[index]);
            }

            List<string> sourceCopy = new List<string>(sources.Count);
            for (int index = 0; index < sources.Count; index++)
            {
                sourceCopy.Add(sources[index]);
            }

            this.id = id;
            this.title = title;
            this.kind = kind;
            this.startYear = startYear;
            this.endYear = endYear;
            this.hasEndYear = hasEndYear;
            this.timeCertainty = timeCertainty;
            this.summary = summary;
            this.verificationStatus = verificationStatus;
            this.participants = new ReadOnlyCollection<AtlasParticipant>(participantCopy);
            this.tags = new ReadOnlyCollection<string>(tagCopy);
            this.sources = new ReadOnlyCollection<string>(sourceCopy);
        }

        /// <summary>稳定事件 id。</summary>
        internal string Id
        {
            get
            {
                return this.id;
            }
        }

        /// <summary>中文标题。</summary>
        internal string Title
        {
            get
            {
                return this.title;
            }
        }

        /// <summary>事件类型代码。</summary>
        internal string Kind
        {
            get
            {
                return this.kind;
            }
        }

        /// <summary>起始年份。公元前使用负数。</summary>
        internal double StartYear
        {
            get
            {
                return this.startYear;
            }
        }

        /// <summary>结束年份。</summary>
        internal double EndYear
        {
            get
            {
                return this.endYear;
            }
        }

        /// <summary>数据是否明确给出结束年份。</summary>
        internal bool HasEndYear
        {
            get
            {
                return this.hasEndYear;
            }
        }

        /// <summary>时间精度代码。</summary>
        internal string TimeCertainty
        {
            get
            {
                return this.timeCertainty;
            }
        }

        /// <summary>中文摘要。</summary>
        internal string Summary
        {
            get
            {
                return this.summary;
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

        /// <summary>参与者列表。</summary>
        internal IReadOnlyList<AtlasParticipant> Participants
        {
            get
            {
                return this.participants;
            }
        }

        /// <summary>标签列表。</summary>
        internal IReadOnlyList<string> Tags
        {
            get
            {
                return this.tags;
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

        /// <summary>生成事件时间显示文本。</summary>
        internal string FormatTime()
        {
            if (this.hasEndYear && this.endYear != this.startYear)
            {
                return FormatYear(this.startYear) + " - " + FormatYear(this.endYear);
            }

            return FormatYear(this.startYear);
        }

        /// <summary>把年份格式化为中文短文本。</summary>
        private static string FormatYear(double year)
        {
            double rounded = Math.Round(year);
            if (rounded < 0.0)
            {
                return "前" + Math.Abs(rounded).ToString("F0", CultureInfo.InvariantCulture) + "年";
            }

            return rounded.ToString("F0", CultureInfo.InvariantCulture) + "年";
        }
    }
}
