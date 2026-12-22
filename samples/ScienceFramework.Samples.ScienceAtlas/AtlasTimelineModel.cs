using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using ScienceFramework.Core;
using ScienceFramework.Plotting;

namespace ScienceFramework.Samples.ScienceAtlas
{
    /// <summary>
    /// 叙事到时间轴泳道的只读映射。
    /// <para>
    /// 当前数据只有单点年份。为让区间在屏幕上可点击，显示时给每个事件增加约 1.5 年
    /// 的视觉宽度；这个宽度不写回事件时间，也不改变历史含义。
    /// </para>
    /// </summary>
    internal sealed class AtlasTimelineModel
    {
        /// <summary>视觉区间宽度（年）。</summary>
        private const double VisualIntervalYears = 1.5;

        private readonly ReadOnlyCollection<AtlasTimelineEntry> entries;
        private readonly ReadOnlyCollection<TimelineInterval> intervals;
        private readonly ReadOnlyCollection<AtlasTimelineLane> lanes;
        private readonly Dictionary<string, AtlasTimelineEntry> entryByEventId;
        private readonly double minimum;
        private readonly double maximum;

        /// <summary>
        /// 从叙事构建全部泳道。
        /// </summary>
        internal AtlasTimelineModel(AtlasCatalog catalog)
        {
            if (catalog == null)
            {
                throw new ArgumentNullException(nameof(catalog));
            }

            List<AtlasTimelineEntry> entryList = new List<AtlasTimelineEntry>(16);
            List<TimelineInterval> intervalList = new List<TimelineInterval>(16);
            List<AtlasTimelineLane> laneList = new List<AtlasTimelineLane>(4);
            this.entryByEventId = new Dictionary<string, AtlasTimelineEntry>(StringComparer.Ordinal);
            int laneIndex = 0;
            for (int narrativeIndex = 0; narrativeIndex < catalog.Narratives.Count; narrativeIndex++)
            {
                AtlasNarrative narrative = catalog.Narratives[narrativeIndex];
                for (int threadIndex = 0; threadIndex < narrative.Threads.Count; threadIndex++)
                {
                    AtlasThread thread = narrative.Threads[threadIndex];
                    Color laneColor = GetLaneColor(laneIndex);
                    laneList.Add(new AtlasTimelineLane(laneIndex, narrative.Title, thread.Title, laneColor));
                    for (int eventIndex = 0; eventIndex < thread.EventIds.Count; eventIndex++)
                    {
                        string eventId = thread.EventIds[eventIndex];
                        AtlasEvent? atlasEvent = catalog.FindEvent(eventId);
                        if (atlasEvent == null)
                        {
                            throw new InvalidOperationException("叙事引用了不存在的事件：" + eventId);
                        }

                        double visualEnd = atlasEvent.HasEndYear ? atlasEvent.EndYear : atlasEvent.StartYear + VisualIntervalYears;
                        if (visualEnd <= atlasEvent.StartYear)
                        {
                            visualEnd = atlasEvent.StartYear + VisualIntervalYears;
                        }

                        TimelineInterval interval = new TimelineInterval(
                            atlasEvent.Id,
                            atlasEvent.StartYear,
                            visualEnd,
                            laneIndex,
                            atlasEvent.Title,
                            laneColor);
                        AtlasTimelineEntry entry = new AtlasTimelineEntry(
                            atlasEvent.Id,
                            narrative.Title,
                            thread.Title,
                            laneIndex,
                            interval,
                            laneColor);
                        entryList.Add(entry);
                        intervalList.Add(interval);
                        this.entryByEventId.Add(atlasEvent.Id, entry);
                    }

                    laneIndex = laneIndex + 1;
                }
            }

            if (intervalList.Count == 0)
            {
                throw new InvalidOperationException("叙事数据没有产生任何时间轴区间。");
            }

            double minValue = intervalList[0].Start;
            double maxValue = intervalList[0].End;
            for (int index = 1; index < intervalList.Count; index++)
            {
                if (intervalList[index].Start < minValue)
                {
                    minValue = intervalList[index].Start;
                }

                if (intervalList[index].End > maxValue)
                {
                    maxValue = intervalList[index].End;
                }
            }

            if (maxValue <= minValue)
            {
                maxValue = minValue + 1.0;
            }

            this.entries = new ReadOnlyCollection<AtlasTimelineEntry>(entryList);
            this.intervals = new ReadOnlyCollection<TimelineInterval>(intervalList);
            this.lanes = new ReadOnlyCollection<AtlasTimelineLane>(laneList);
            this.minimum = minValue - 20.0;
            this.maximum = maxValue + 20.0;
        }

        /// <summary>时间轴条目。</summary>
        internal IReadOnlyList<AtlasTimelineEntry> Entries
        {
            get
            {
                return this.entries;
            }
        }

        /// <summary>直接交给 Timeline2D 的区间列表。</summary>
        internal IReadOnlyList<TimelineInterval> Intervals
        {
            get
            {
                return this.intervals;
            }
        }

        /// <summary>泳道标签。</summary>
        internal IReadOnlyList<AtlasTimelineLane> Lanes
        {
            get
            {
                return this.lanes;
            }
        }

        /// <summary>最小时间坐标。</summary>
        internal double Minimum
        {
            get
            {
                return this.minimum;
            }
        }

        /// <summary>最大时间坐标。</summary>
        internal double Maximum
        {
            get
            {
                return this.maximum;
            }
        }

        /// <summary>
        /// 按事件 id 查找时间轴条目。
        /// </summary>
        internal AtlasTimelineEntry? FindEntry(string eventId)
        {
            AtlasTimelineEntry? entry;
            if (this.entryByEventId.TryGetValue(eventId, out entry))
            {
                return entry;
            }

            return null;
        }

        /// <summary>为四条演示泳道分配稳定颜色。</summary>
        private static Color GetLaneColor(int lane)
        {
            if (lane == 0)
            {
                return Color.FromRgb(226, 164, 73);
            }

            if (lane == 1)
            {
                return Color.FromRgb(86, 156, 230);
            }

            if (lane == 2)
            {
                return Color.FromRgb(92, 190, 148);
            }

            return Color.FromRgb(184, 127, 224);
        }
    }
}
