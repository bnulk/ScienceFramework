using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.Json;
using ScienceFramework.Resource;

namespace ScienceFramework.Samples.ScienceAtlas
{
    /// <summary>
    /// 使用 JsonDocument 显式读取 ScienceAtlas v1 数据。
    /// <para>
    /// 这里不使用反射式 JSON 序列化，也不使用 LINQ。字段名和转换规则都在代码中可见，
    /// 因而与 AOT 目标一致，并能在数据损坏时给出明确异常。
    /// </para>
    /// </summary>
    internal static class AtlasCatalogLoader
    {
        private const string ScientistsPath = "assets://scienceatlas/v1/scientists.json";
        private const string EventsPath = "assets://scienceatlas/v1/events.json";
        private const string NarrativesPath = "assets://scienceatlas/v1/narratives.json";
        private const string SourcesPath = "assets://scienceatlas/v1/sources.json";

        /// <summary>
        /// 从内容根装载目录。
        /// </summary>
        /// <param name="contentRoot">内容根。</param>
        /// <returns>只读目录。</returns>
        internal static AtlasCatalog Load(ContentRoot contentRoot)
        {
            if (contentRoot == null)
            {
                throw new ArgumentNullException(nameof(contentRoot));
            }

            List<AtlasPerson> persons;
            List<AtlasEvent> events;
            List<AtlasNarrative> narratives;
            List<AtlasSource> sources;

            using (JsonDocument document = OpenDocument(contentRoot, ScientistsPath))
            {
                persons = ReadPersons(document.RootElement);
            }

            using (JsonDocument document = OpenDocument(contentRoot, EventsPath))
            {
                events = ReadEvents(document.RootElement);
            }

            using (JsonDocument document = OpenDocument(contentRoot, NarrativesPath))
            {
                narratives = ReadNarratives(document.RootElement);
            }

            using (JsonDocument document = OpenDocument(contentRoot, SourcesPath))
            {
                sources = ReadSources(document.RootElement);
            }

            return new AtlasCatalog(persons, events, narratives, sources);
        }

        /// <summary>打开并验证包含 schemaVersion 与 items 的 JSON 文档。</summary>
        private static JsonDocument OpenDocument(ContentRoot contentRoot, string virtualPath)
        {
            string fullPath = contentRoot.Resolve(virtualPath);
            using (FileStream stream = File.OpenRead(fullPath))
            {
                JsonDocument document = JsonDocument.Parse(stream);
                JsonElement root = document.RootElement;
                if (root.ValueKind != JsonValueKind.Object)
                {
                    document.Dispose();
                    throw new InvalidDataException("ScienceAtlas 文件根节点必须是对象：" + fullPath);
                }

                JsonElement schemaVersion;
                if (root.TryGetProperty("schemaVersion", out schemaVersion) == false
                    || schemaVersion.ValueKind != JsonValueKind.Number
                    || schemaVersion.GetInt32() != 1)
                {
                    document.Dispose();
                    throw new InvalidDataException("ScienceAtlas 文件 schemaVersion 必须为 1：" + fullPath);
                }

                JsonElement items;
                if (root.TryGetProperty("items", out items) == false || items.ValueKind != JsonValueKind.Array)
                {
                    document.Dispose();
                    throw new InvalidDataException("ScienceAtlas 文件 items 必须是数组：" + fullPath);
                }

                return document;
            }
        }

        /// <summary>读取科学家数组。</summary>
        private static List<AtlasPerson> ReadPersons(JsonElement root)
        {
            JsonElement items = GetRequiredProperty(root, "items");
            List<AtlasPerson> result = new List<AtlasPerson>(items.GetArrayLength());
            for (int index = 0; index < items.GetArrayLength(); index++)
            {
                JsonElement item = items[index];
                string id = ReadRequiredString(item, "id");
                JsonElement names = GetRequiredProperty(item, "names");
                string name = ReadLocalized(names, "zh");
                string englishName = ReadOptionalLocalized(names, "en");
                string born = ReadOptionalTimeStart(item, "born");
                string died = ReadOptionalTimeStart(item, "died");
                string summary = string.Empty;
                JsonElement summaryElement;
                if (item.TryGetProperty("summary", out summaryElement) && summaryElement.ValueKind != JsonValueKind.Null)
                {
                    if (summaryElement.ValueKind != JsonValueKind.Object)
                    {
                        throw new InvalidDataException("summary 必须是本地化对象或 null。");
                    }

                    summary = ReadOptionalLocalized(summaryElement, "zh");
                }
                JsonElement archive = GetRequiredProperty(item, "archive");
                string archiveNumber = ReadRequiredString(archive, "number");
                string archiveStatus = ReadOptionalString(archive, "status");
                string verificationStatus = ReadOptionalString(item, "verificationStatus");
                IReadOnlyList<string> fields = ReadStringArray(item, "fields");
                IReadOnlyList<string> sources = ReadStringArray(item, "sources");
                AtlasPerson person = new AtlasPerson(
                    id,
                    name,
                    englishName,
                    born,
                    died,
                    summary,
                    archiveNumber,
                    archiveStatus,
                    verificationStatus,
                    fields,
                    sources);
                result.Add(person);
            }

            return result;
        }

        /// <summary>读取事件数组。</summary>
        private static List<AtlasEvent> ReadEvents(JsonElement root)
        {
            JsonElement items = GetRequiredProperty(root, "items");
            List<AtlasEvent> result = new List<AtlasEvent>(items.GetArrayLength());
            for (int index = 0; index < items.GetArrayLength(); index++)
            {
                JsonElement item = items[index];
                string id = ReadRequiredString(item, "id");
                string title = ReadLocalized(GetRequiredProperty(item, "title"), "zh");
                string kind = ReadOptionalString(item, "kind");
                JsonElement time = GetRequiredProperty(item, "time");
                string startText = ReadRequiredString(time, "start");
                double startYear = ParseYear(startText);
                string endText = ReadOptionalString(time, "end");
                bool hasEnd = endText.Length > 0;
                double endYear = hasEnd ? ParseYear(endText) : startYear;
                string certainty = ReadOptionalString(time, "certainty");
                string summary = string.Empty;
                JsonElement summaryElement;
                if (item.TryGetProperty("summary", out summaryElement) && summaryElement.ValueKind != JsonValueKind.Null)
                {
                    if (summaryElement.ValueKind != JsonValueKind.Object)
                    {
                        throw new InvalidDataException("summary 必须是本地化对象或 null。");
                    }

                    summary = ReadOptionalLocalized(summaryElement, "zh");
                }
                string verificationStatus = ReadOptionalString(item, "verificationStatus");
                IReadOnlyList<AtlasParticipant> participants = ReadParticipants(item);
                IReadOnlyList<string> tags = ReadStringArray(item, "tags");
                IReadOnlyList<string> sources = ReadStringArray(item, "sources");
                AtlasEvent atlasEvent = new AtlasEvent(
                    id,
                    title,
                    kind,
                    startYear,
                    endYear,
                    hasEnd,
                    certainty,
                    summary,
                    verificationStatus,
                    participants,
                    tags,
                    sources);
                result.Add(atlasEvent);
            }

            return result;
        }

        /// <summary>读取事件参与者数组。</summary>
        private static IReadOnlyList<AtlasParticipant> ReadParticipants(JsonElement item)
        {
            JsonElement participants = GetRequiredProperty(item, "participants");
            if (participants.ValueKind != JsonValueKind.Array)
            {
                throw new InvalidDataException("事件 participants 必须是数组。");
            }

            List<AtlasParticipant> result = new List<AtlasParticipant>(participants.GetArrayLength());
            for (int index = 0; index < participants.GetArrayLength(); index++)
            {
                JsonElement participant = participants[index];
                string role = ReadOptionalString(participant, "role");
                string entityId = ReadOptionalString(participant, "entityId");
                string label = ReadOptionalString(participant, "label");
                result.Add(new AtlasParticipant(role, entityId, label));
            }

            return result;
        }

        /// <summary>读取叙事数组。</summary>
        private static List<AtlasNarrative> ReadNarratives(JsonElement root)
        {
            JsonElement items = GetRequiredProperty(root, "items");
            List<AtlasNarrative> result = new List<AtlasNarrative>(items.GetArrayLength());
            for (int index = 0; index < items.GetArrayLength(); index++)
            {
                JsonElement item = items[index];
                string id = ReadRequiredString(item, "id");
                string title = ReadLocalized(GetRequiredProperty(item, "title"), "zh");
                string question = ReadLocalized(GetRequiredProperty(item, "coreQuestion"), "zh");
                JsonElement threadsElement = GetRequiredProperty(item, "threads");
                if (threadsElement.ValueKind != JsonValueKind.Array)
                {
                    throw new InvalidDataException("叙事 threads 必须是数组。");
                }

                List<AtlasThread> threads = new List<AtlasThread>(threadsElement.GetArrayLength());
                for (int threadIndex = 0; threadIndex < threadsElement.GetArrayLength(); threadIndex++)
                {
                    JsonElement threadElement = threadsElement[threadIndex];
                    string threadId = ReadRequiredString(threadElement, "id");
                    string threadTitle = ReadLocalized(GetRequiredProperty(threadElement, "title"), "zh");
                    IReadOnlyList<string> eventIds = ReadStringArray(threadElement, "eventIds");
                    threads.Add(new AtlasThread(threadId, threadTitle, eventIds));
                }

                result.Add(new AtlasNarrative(id, title, question, threads));
            }

            return result;
        }

        /// <summary>读取来源数组。</summary>
        private static List<AtlasSource> ReadSources(JsonElement root)
        {
            JsonElement items = GetRequiredProperty(root, "items");
            List<AtlasSource> result = new List<AtlasSource>(items.GetArrayLength());
            for (int index = 0; index < items.GetArrayLength(); index++)
            {
                JsonElement item = items[index];
                string id = ReadRequiredString(item, "id");
                string title = ReadRequiredString(item, "title");
                string url = ReadOptionalString(item, "url");
                result.Add(new AtlasSource(id, title, url));
            }

            return result;
        }

        /// <summary>读取对象中的必填属性。</summary>
        private static JsonElement GetRequiredProperty(JsonElement parent, string propertyName)
        {
            JsonElement value;
            if (parent.TryGetProperty(propertyName, out value) == false)
            {
                throw new InvalidDataException("缺少必填 JSON 字段：" + propertyName);
            }

            return value;
        }

        /// <summary>读取必填字符串。</summary>
        private static string ReadRequiredString(JsonElement parent, string propertyName)
        {
            JsonElement value;
            if (parent.TryGetProperty(propertyName, out value) == false || value.ValueKind != JsonValueKind.String)
            {
                throw new InvalidDataException("缺少必填字符串字段：" + propertyName);
            }

            string? text = value.GetString();
            if (text == null)
            {
                throw new InvalidDataException("字符串字段不能为 null：" + propertyName);
            }

            return text;
        }

        /// <summary>读取可选字符串；缺失或 null 时返回空串。</summary>
        private static string ReadOptionalString(JsonElement parent, string propertyName)
        {
            JsonElement value;
            if (parent.TryGetProperty(propertyName, out value) == false || value.ValueKind == JsonValueKind.Null)
            {
                return string.Empty;
            }

            if (value.ValueKind != JsonValueKind.String)
            {
                throw new InvalidDataException("可选字段必须是字符串：" + propertyName);
            }

            string? text = value.GetString();
            if (text == null)
            {
                return string.Empty;
            }

            return text;
        }

        /// <summary>读取本地化对象中的必填语言文本。</summary>
        private static string ReadLocalized(JsonElement parent, string language)
        {
            string value = ReadOptionalLocalized(parent, language);
            if (value.Length == 0)
            {
                throw new InvalidDataException("缺少本地化文本：" + language);
            }

            return value;
        }

        /// <summary>读取本地化对象中的可选语言文本。</summary>
        private static string ReadOptionalLocalized(JsonElement parent, string language)
        {
            if (parent.ValueKind != JsonValueKind.Object)
            {
                return string.Empty;
            }

            return ReadOptionalString(parent, language);
        }

        /// <summary>读取字符串数组；缺失或 null 时返回空数组。</summary>
        private static IReadOnlyList<string> ReadStringArray(JsonElement parent, string propertyName)
        {
            JsonElement value;
            if (parent.TryGetProperty(propertyName, out value) == false || value.ValueKind == JsonValueKind.Null)
            {
                return new string[0];
            }

            if (value.ValueKind != JsonValueKind.Array)
            {
                throw new InvalidDataException("字段必须是字符串数组：" + propertyName);
            }

            List<string> result = new List<string>(value.GetArrayLength());
            for (int index = 0; index < value.GetArrayLength(); index++)
            {
                JsonElement element = value[index];
                if (element.ValueKind != JsonValueKind.String)
                {
                    throw new InvalidDataException("字符串数组包含非字符串元素：" + propertyName);
                }

                string? text = element.GetString();
                if (text != null)
                {
                    result.Add(text);
                }
            }

            return result;
        }

        /// <summary>读取生卒时间对象中的 start 字段。</summary>
        private static string ReadOptionalTimeStart(JsonElement item, string propertyName)
        {
            JsonElement value;
            if (item.TryGetProperty(propertyName, out value) == false || value.ValueKind == JsonValueKind.Null)
            {
                return string.Empty;
            }

            if (value.ValueKind != JsonValueKind.Object)
            {
                throw new InvalidDataException("时间字段必须是对象或 null：" + propertyName);
            }

            return ReadOptionalString(value, "start");
        }

        /// <summary>
        /// 把事件年份字符串转换为 double。公元前年份使用前导负号。
        /// </summary>
        private static double ParseYear(string text)
        {
            double value;
            if (double.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out value) == false)
            {
                throw new InvalidDataException("无法解析事件年份：" + text);
            }

            return value;
        }
    }
}
