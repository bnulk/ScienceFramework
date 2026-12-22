using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Text;

namespace ScienceFramework.Samples.ScienceAtlas
{
    /// <summary>
    /// ScienceAtlas v1 静态数据的只读内存索引。
    /// <para>
    /// 数据在装载阶段一次构建，运行期不修改。科学家与事件之间只保留一种事实来源：
    /// 事件 participants。索引只是查找加速，不改变数据关系。
    /// </para>
    /// </summary>
    internal sealed class AtlasCatalog
    {
        private readonly ReadOnlyCollection<AtlasPerson> persons;
        private readonly ReadOnlyCollection<AtlasEvent> events;
        private readonly ReadOnlyCollection<AtlasNarrative> narratives;
        private readonly ReadOnlyCollection<AtlasSource> sources;
        private readonly Dictionary<string, AtlasPerson> personById;
        private readonly Dictionary<string, AtlasEvent> eventById;
        private readonly Dictionary<string, AtlasSource> sourceById;
        private readonly Dictionary<string, ReadOnlyCollection<AtlasEvent>> eventsByPersonId;

        /// <summary>
        /// 创建只读目录，并建立 id 索引与人物到事件的索引。
        /// </summary>
        internal AtlasCatalog(
            IReadOnlyList<AtlasPerson> persons,
            IReadOnlyList<AtlasEvent> events,
            IReadOnlyList<AtlasNarrative> narratives,
            IReadOnlyList<AtlasSource> sources)
        {
            if (persons == null)
            {
                throw new ArgumentNullException(nameof(persons));
            }

            if (events == null)
            {
                throw new ArgumentNullException(nameof(events));
            }

            if (narratives == null)
            {
                throw new ArgumentNullException(nameof(narratives));
            }

            if (sources == null)
            {
                throw new ArgumentNullException(nameof(sources));
            }

            List<AtlasPerson> personCopy = new List<AtlasPerson>(persons.Count);
            this.personById = new Dictionary<string, AtlasPerson>(StringComparer.Ordinal);
            for (int index = 0; index < persons.Count; index++)
            {
                AtlasPerson person = persons[index];
                personCopy.Add(person);
                this.personById.Add(person.Id, person);
            }

            List<AtlasEvent> eventCopy = new List<AtlasEvent>(events.Count);
            this.eventById = new Dictionary<string, AtlasEvent>(StringComparer.Ordinal);
            Dictionary<string, List<AtlasEvent>> mutableEventsByPerson = new Dictionary<string, List<AtlasEvent>>(StringComparer.Ordinal);
            for (int index = 0; index < events.Count; index++)
            {
                AtlasEvent atlasEvent = events[index];
                eventCopy.Add(atlasEvent);
                this.eventById.Add(atlasEvent.Id, atlasEvent);
                for (int participantIndex = 0; participantIndex < atlasEvent.Participants.Count; participantIndex++)
                {
                    AtlasParticipant participant = atlasEvent.Participants[participantIndex];
                    if (string.IsNullOrWhiteSpace(participant.EntityId))
                    {
                        continue;
                    }

                    List<AtlasEvent>? personEvents;
                    if (mutableEventsByPerson.TryGetValue(participant.EntityId, out personEvents) == false)
                    {
                        personEvents = new List<AtlasEvent>();
                        mutableEventsByPerson.Add(participant.EntityId, personEvents);
                    }

                    if (personEvents.Contains(atlasEvent) == false)
                    {
                        personEvents.Add(atlasEvent);
                    }
                }
            }

            List<AtlasNarrative> narrativeCopy = new List<AtlasNarrative>(narratives.Count);
            for (int index = 0; index < narratives.Count; index++)
            {
                narrativeCopy.Add(narratives[index]);
            }

            List<AtlasSource> sourceCopy = new List<AtlasSource>(sources.Count);
            this.sourceById = new Dictionary<string, AtlasSource>(StringComparer.Ordinal);
            for (int index = 0; index < sources.Count; index++)
            {
                AtlasSource source = sources[index];
                sourceCopy.Add(source);
                this.sourceById.Add(source.Id, source);
            }

            this.eventsByPersonId = new Dictionary<string, ReadOnlyCollection<AtlasEvent>>(StringComparer.Ordinal);
            foreach (KeyValuePair<string, List<AtlasEvent>> pair in mutableEventsByPerson)
            {
                this.eventsByPersonId.Add(pair.Key, new ReadOnlyCollection<AtlasEvent>(pair.Value));
            }

            this.persons = new ReadOnlyCollection<AtlasPerson>(personCopy);
            this.events = new ReadOnlyCollection<AtlasEvent>(eventCopy);
            this.narratives = new ReadOnlyCollection<AtlasNarrative>(narrativeCopy);
            this.sources = new ReadOnlyCollection<AtlasSource>(sourceCopy);
        }

        /// <summary>全部科学家。</summary>
        internal IReadOnlyList<AtlasPerson> Persons
        {
            get
            {
                return this.persons;
            }
        }

        /// <summary>全部事件。</summary>
        internal IReadOnlyList<AtlasEvent> Events
        {
            get
            {
                return this.events;
            }
        }

        /// <summary>全部叙事。</summary>
        internal IReadOnlyList<AtlasNarrative> Narratives
        {
            get
            {
                return this.narratives;
            }
        }

        /// <summary>全部来源。</summary>
        internal IReadOnlyList<AtlasSource> Sources
        {
            get
            {
                return this.sources;
            }
        }

        /// <summary>
        /// 按 id 查找科学家。
        /// </summary>
        internal AtlasPerson? FindPerson(string id)
        {
            AtlasPerson? person;
            if (this.personById.TryGetValue(id, out person))
            {
                return person;
            }

            return null;
        }

        /// <summary>
        /// 按 id 查找事件。
        /// </summary>
        internal AtlasEvent? FindEvent(string id)
        {
            AtlasEvent? atlasEvent;
            if (this.eventById.TryGetValue(id, out atlasEvent))
            {
                return atlasEvent;
            }

            return null;
        }

        /// <summary>
        /// 按 id 查找来源。
        /// </summary>
        internal AtlasSource? FindSource(string id)
        {
            AtlasSource? source;
            if (this.sourceById.TryGetValue(id, out source))
            {
                return source;
            }

            return null;
        }

        /// <summary>
        /// 取得某科学家参与的事件。
        /// </summary>
        internal IReadOnlyList<AtlasEvent> GetEventsForPerson(string personId)
        {
            ReadOnlyCollection<AtlasEvent>? result;
            if (this.eventsByPersonId.TryGetValue(personId, out result))
            {
                return result;
            }

            return new ReadOnlyCollection<AtlasEvent>(new List<AtlasEvent>(0));
        }

        /// <summary>
        /// 把来源 id 列表转换为可读标题列表。找不到 id 时保留原 id，便于发现数据问题。
        /// </summary>
        internal string FormatSources(IReadOnlyList<string> sourceIds)
        {
            if (sourceIds == null)
            {
                throw new ArgumentNullException(nameof(sourceIds));
            }

            if (sourceIds.Count == 0)
            {
                return "未录入";
            }

            StringBuilder builder = new StringBuilder();
            for (int index = 0; index < sourceIds.Count; index++)
            {
                if (index > 0)
                {
                    builder.Append("；");
                }

                string id = sourceIds[index];
                AtlasSource? source = this.FindSource(id);
                if (source == null)
                {
                    builder.Append(id);
                }
                else
                {
                    builder.Append(source.Title);
                }
            }

            return builder.ToString();
        }
    }
}
