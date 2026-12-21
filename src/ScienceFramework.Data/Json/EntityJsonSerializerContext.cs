using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace ScienceFramework.Data.Json
{
    /// <summary>
    /// 实体 JSON 的 source-generated 序列化元数据。
    /// <para>
    /// 项目只通过本上下文序列化和反序列化实体 DTO，不调用基于运行时反射的默认元数据解析。
    /// 属性命名统一为 camelCase，输出带缩进以便人工检查。
    /// </para>
    /// </summary>
    [JsonSourceGenerationOptions(
        GenerationMode = JsonSourceGenerationMode.Metadata,
        PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
        WriteIndented = true)]
    [JsonSerializable(typeof(EntityJsonDocument))]
    [JsonSerializable(typeof(EntityPropertyJsonValue))]
    [JsonSerializable(typeof(List<EntityPropertyJsonValue>))]
    internal partial class EntityJsonSerializerContext : JsonSerializerContext
    {
    }
}
