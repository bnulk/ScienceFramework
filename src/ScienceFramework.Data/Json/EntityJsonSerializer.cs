using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Nodes;
using ScienceFramework.Data.Entities;
using ScienceFramework.Data.Metadata;
using ScienceFramework.Data.Registry;

namespace ScienceFramework.Data.Json
{
    /// <summary>
    /// Entity 的 source-generated JSON 序列化器。
    /// <para>
    /// 只支持 EntityFieldType 明确定义的字段类型。属性值使用带 <c>kind</c> 判别字段的多态
    /// DTO；旧文档先经显式迁移链升级，再按 EntityType 校验类型和范围。全过程不使用反射式
    /// 序列化或运行时元数据解析。
    /// </para>
    /// </summary>
    public static class EntityJsonSerializer
    {
        /// <summary>把实体序列化为当前 schema 版本的 JSON。</summary>
        /// <param name="entity">实体。</param>
        /// <param name="entityType">实体类型描述。</param>
        /// <returns>格式化 JSON 文本。</returns>
        /// <exception cref="ArgumentNullException">任一参数为 null 时抛出。</exception>
        /// <exception cref="EntityJsonValidationException">属性字段未知、类型不匹配或数值非法时抛出。</exception>
        public static string Serialize(Entity entity, EntityType entityType)
        {
            if (entity == null)
            {
                throw new ArgumentNullException(nameof(entity));
            }

            if (entityType == null)
            {
                throw new ArgumentNullException(nameof(entityType));
            }

            ValidateNoUnknownProperties(entity, entityType);
            EntityJsonDocument document = new EntityJsonDocument();
            document.SchemaVersion = EntityJsonSchema.CurrentVersion;
            document.TypeId = entityType.Id;
            document.Entity.Id = entity.Id;
            document.Entity.Name = entity.Name;
            document.Entity.Description = entity.Description;
            for (int index = 0; index < entity.Tags.Count; index++)
            {
                document.Entity.Tags.Add(entity.Tags[index]);
            }

            document.Entity.CreatedAt = entity.CreatedAt;
            document.Entity.UpdatedAt = entity.UpdatedAt;
            for (int index = 0; index < entityType.Fields.Count; index++)
            {
                EntityFieldDescriptor field = entityType.Fields[index];
                if (entity.Properties.Contains(field.Name))
                {
                    document.Entity.Properties.Add(CreatePropertyValue(entity.Properties, field));
                }
            }

            return JsonSerializer.Serialize(document, EntityJsonSerializerContext.Default.EntityJsonDocument);
        }

        /// <summary>使用当前 schema 版本反序列化实体。</summary>
        /// <param name="json">JSON 文本。</param>
        /// <param name="typeRegistry">实体类型注册表。</param>
        /// <returns>实体。</returns>
        /// <exception cref="ArgumentNullException">任一参数为 null 时抛出。</exception>
        /// <exception cref="EntityJsonValidationException">JSON、迁移、类型或字段校验失败时抛出。</exception>
        public static Entity Deserialize(string json, EntityTypeRegistry typeRegistry)
        {
            EntityJsonMigrationRegistry migrations = new EntityJsonMigrationRegistry(EntityJsonSchema.CurrentVersion);
            return Deserialize(json, typeRegistry, migrations);
        }

        /// <summary>使用显式迁移链反序列化实体。</summary>
        /// <param name="json">JSON 文本。</param>
        /// <param name="typeRegistry">实体类型注册表。</param>
        /// <param name="migrations">schema 迁移链。</param>
        /// <returns>实体。</returns>
        /// <exception cref="ArgumentNullException">任一参数为 null 时抛出。</exception>
        /// <exception cref="EntityJsonValidationException">JSON、迁移、类型或字段校验失败时抛出。</exception>
        public static Entity Deserialize(
            string json,
            EntityTypeRegistry typeRegistry,
            EntityJsonMigrationRegistry migrations)
        {
            if (json == null)
            {
                throw new ArgumentNullException(nameof(json));
            }

            if (typeRegistry == null)
            {
                throw new ArgumentNullException(nameof(typeRegistry));
            }

            if (migrations == null)
            {
                throw new ArgumentNullException(nameof(migrations));
            }

            JsonNode? parsedNode;
            try
            {
                parsedNode = JsonNode.Parse(json);
            }
            catch (JsonException exception)
            {
                throw new EntityJsonValidationException(
                    EntityJsonErrorCode.InvalidJson,
                    "实体 JSON 无法解析。",
                    null,
                    exception);
            }

            JsonObject? root = parsedNode as JsonObject;
            if (root == null)
            {
                throw new EntityJsonValidationException(
                    EntityJsonErrorCode.InvalidDocument,
                    "实体 JSON 根节点必须是对象。");
            }

            int sourceVersion = ReadRequiredInt(root, "schemaVersion");
            JsonObject migrated = migrations.Migrate(root, sourceVersion);
            string migratedJson = migrated.ToJsonString();
            EntityJsonDocument? document;
            try
            {
                document = JsonSerializer.Deserialize(
                    migratedJson,
                    EntityJsonSerializerContext.Default.EntityJsonDocument);
            }
            catch (JsonException exception)
            {
                throw new EntityJsonValidationException(
                    EntityJsonErrorCode.InvalidDocument,
                    "实体 JSON 结构与当前 schema 不匹配。",
                    null,
                    exception);
            }
            catch (NotSupportedException exception)
            {
                throw new EntityJsonValidationException(
                    EntityJsonErrorCode.InvalidDocument,
                    "实体 JSON 使用了不受支持的多态类型。",
                    null,
                    exception);
            }

            if (document == null)
            {
                throw new EntityJsonValidationException(
                    EntityJsonErrorCode.InvalidDocument,
                    "实体 JSON 反序列化结果为空。");
            }

            if (document.SchemaVersion != migrations.CurrentVersion)
            {
                throw new EntityJsonValidationException(
                    EntityJsonErrorCode.UnsupportedSchemaVersion,
                    "迁移后的 schemaVersion 与当前版本不一致。");
            }

            EntityType entityType;
            try
            {
                entityType = typeRegistry.Get(document.TypeId);
            }
            catch (KeyNotFoundException exception)
            {
                throw new EntityJsonValidationException(
                    EntityJsonErrorCode.UnknownEntityType,
                    "实体类型未注册：" + document.TypeId,
                    null,
                    exception);
            }

            catch (ArgumentException exception)
            {
                throw new EntityJsonValidationException(
                    EntityJsonErrorCode.UnknownEntityType,
                    "实体类型 id 无效：" + document.TypeId,
                    null,
                    exception);
            }

            return CreateEntity(document, entityType);
        }
        /// <summary>检查属性袋没有 EntityType 未声明的字段。</summary>
        private static void ValidateNoUnknownProperties(Entity entity, EntityType entityType)
        {
            foreach (string key in entity.Properties.Keys)
            {
                if (entityType.ContainsField(key) == false)
                {
                    throw new EntityJsonValidationException(
                        EntityJsonErrorCode.UnknownField,
                        "属性袋包含 EntityType 未声明的字段：" + key);
                }
            }
        }

        /// <summary>把一个类型化属性转换为多态 JSON 值。</summary>
        private static EntityPropertyJsonValue CreatePropertyValue(EntityPropertyBag bag, EntityFieldDescriptor field)
        {
            try
            {
                if (field.FieldType == EntityFieldType.String)
                {
                    StringEntityPropertyJsonValue value = new StringEntityPropertyJsonValue();
                    value.Name = field.Name;
                    value.Value = bag.Get(new EntityPropertyKey<string>(field.Name));
                    return value;
                }

                if (field.FieldType == EntityFieldType.Integer)
                {
                    long integerValue = bag.Get(new EntityPropertyKey<long>(field.Name));
                    ValidateNumericRange(field, (double)integerValue);
                    IntegerEntityPropertyJsonValue value = new IntegerEntityPropertyJsonValue();
                    value.Name = field.Name;
                    value.Value = integerValue;
                    return value;
                }

                if (field.FieldType == EntityFieldType.Number)
                {
                    double numberValue = bag.Get(new EntityPropertyKey<double>(field.Name));
                    ValidateNumericRange(field, numberValue);
                    NumberEntityPropertyJsonValue value = new NumberEntityPropertyJsonValue();
                    value.Name = field.Name;
                    value.Value = numberValue;
                    return value;
                }

                if (field.FieldType == EntityFieldType.Boolean)
                {
                    BooleanEntityPropertyJsonValue value = new BooleanEntityPropertyJsonValue();
                    value.Name = field.Name;
                    value.Value = bag.Get(new EntityPropertyKey<bool>(field.Name));
                    return value;
                }

                if (field.FieldType == EntityFieldType.DateTime)
                {
                    DateTimeEntityPropertyJsonValue value = new DateTimeEntityPropertyJsonValue();
                    value.Name = field.Name;
                    value.Value = bag.Get(new EntityPropertyKey<DateTimeOffset>(field.Name));
                    return value;
                }

                if (field.FieldType == EntityFieldType.StringList)
                {
                    string[] strings = bag.Get(new EntityPropertyKey<string[]>(field.Name));
                    StringListEntityPropertyJsonValue value = new StringListEntityPropertyJsonValue();
                    value.Name = field.Name;
                    for (int index = 0; index < strings.Length; index++)
                    {
                        value.Value.Add(strings[index]);
                    }

                    return value;
                }
            }
            catch (InvalidOperationException exception)
            {
                throw new EntityJsonValidationException(
                    EntityJsonErrorCode.TypeMismatch,
                    "字段 '" + field.Name + "' 的属性袋类型与 EntityType 不一致。",
                    field.Name,
                    exception);
            }

            throw new EntityJsonValidationException(
                EntityJsonErrorCode.InvalidDocument,
                "字段 '" + field.Name + "' 的类型无法序列化。",
                field.Name,
                null);
        }
        /// <summary>根据已反序列化 DTO 和 EntityType 创建实体并校验字段。</summary>
        private static Entity CreateEntity(EntityJsonDocument document, EntityType entityType)
        {
            EntityJsonRecord entityData = document.Entity;
            Entity entity;
            try
            {
                entity = new Entity(
                    entityData.Id,
                    entityData.Name,
                    entityData.Description,
                    entityData.CreatedAt,
                    entityData.UpdatedAt);
            }
            catch (ArgumentOutOfRangeException exception)
            {
                throw new EntityJsonValidationException(
                    EntityJsonErrorCode.InvalidEntity,
                    "实体时间戳无效。",
                    null,
                    exception);
            }
            catch (ArgumentException exception)
            {
                throw new EntityJsonValidationException(
                    EntityJsonErrorCode.InvalidEntity,
                    "实体基础字段无效。",
                    null,
                    exception);
            }

            HashSet<string> seenTags = new HashSet<string>(StringComparer.Ordinal);
            for (int index = 0; index < entityData.Tags.Count; index++)
            {
                string tag = entityData.Tags[index];
                if (tag == null)
                {
                    throw new EntityJsonValidationException(
                        EntityJsonErrorCode.InvalidDocument,
                        "标签列表不能包含 null。");
                }

                if (seenTags.Add(tag) == false)
                {
                    throw new EntityJsonValidationException(
                        EntityJsonErrorCode.DuplicateTag,
                        "标签重复：" + tag);
                }

                try
                {
                    entity.AddTag(tag);
                }
                catch (ArgumentException exception)
                {
                    throw new EntityJsonValidationException(
                        EntityJsonErrorCode.InvalidEntity,
                        "标签无效：" + tag,
                        null,
                        exception);
                }
            }

            HashSet<string> seenFields = new HashSet<string>(StringComparer.Ordinal);
            for (int index = 0; index < entityData.Properties.Count; index++)
            {
                EntityPropertyJsonValue property = entityData.Properties[index];
                if (property == null)
                {
                    throw new EntityJsonValidationException(
                        EntityJsonErrorCode.InvalidDocument,
                        "属性列表不能包含 null。");
                }

                EntityFieldDescriptor? field;
                if (entityType.TryGetField(property.Name, out field) == false)
                {
                    throw new EntityJsonValidationException(
                        EntityJsonErrorCode.UnknownField,
                        "JSON 属性字段未在 EntityType 中定义：" + property.Name,
                        property.Name,
                        null);
                }

                if (seenFields.Add(property.Name) == false)
                {
                    throw new EntityJsonValidationException(
                        EntityJsonErrorCode.DuplicateField,
                        "JSON 属性字段重复：" + property.Name,
                        property.Name,
                        null);
                }

                ApplyPropertyValue(entity.Properties, field, property);
            }

            return entity;
        }

        /// <summary>把多态 JSON 值写入属性袋并检查字段类型与范围。</summary>
        private static void ApplyPropertyValue(
            EntityPropertyBag bag,
            EntityFieldDescriptor field,
            EntityPropertyJsonValue property)
        {
            if (field.FieldType == EntityFieldType.String)
            {
                StringEntityPropertyJsonValue? value = property as StringEntityPropertyJsonValue;
                if (value == null)
                {
                    ThrowTypeMismatch(field, "string");
                }

                bag.Set(new EntityPropertyKey<string>(field.Name), value.Value);
                return;
            }

            if (field.FieldType == EntityFieldType.Integer)
            {
                IntegerEntityPropertyJsonValue? value = property as IntegerEntityPropertyJsonValue;
                if (value == null)
                {
                    ThrowTypeMismatch(field, "integer");
                }

                ValidateNumericRange(field, (double)value.Value);
                bag.Set(new EntityPropertyKey<long>(field.Name), value.Value);
                return;
            }

            if (field.FieldType == EntityFieldType.Number)
            {
                NumberEntityPropertyJsonValue? value = property as NumberEntityPropertyJsonValue;
                if (value == null)
                {
                    ThrowTypeMismatch(field, "number");
                }

                ValidateNumericRange(field, value.Value);
                bag.Set(new EntityPropertyKey<double>(field.Name), value.Value);
                return;
            }

            if (field.FieldType == EntityFieldType.Boolean)
            {
                BooleanEntityPropertyJsonValue? value = property as BooleanEntityPropertyJsonValue;
                if (value == null)
                {
                    ThrowTypeMismatch(field, "boolean");
                }

                bag.Set(new EntityPropertyKey<bool>(field.Name), value.Value);
                return;
            }

            if (field.FieldType == EntityFieldType.DateTime)
            {
                DateTimeEntityPropertyJsonValue? value = property as DateTimeEntityPropertyJsonValue;
                if (value == null)
                {
                    ThrowTypeMismatch(field, "dateTime");
                }

                bag.Set(new EntityPropertyKey<DateTimeOffset>(field.Name), value.Value);
                return;
            }

            if (field.FieldType == EntityFieldType.StringList)
            {
                StringListEntityPropertyJsonValue? value = property as StringListEntityPropertyJsonValue;
                if (value == null)
                {
                    ThrowTypeMismatch(field, "stringList");
                }

                string[] items = new string[value.Value.Count];
                for (int index = 0; index < value.Value.Count; index++)
                {
                    string item = value.Value[index];
                    if (item == null)
                    {
                        throw new EntityJsonValidationException(
                            EntityJsonErrorCode.InvalidStringList,
                            "字段 '" + field.Name + "' 的字符串列表包含 null。",
                            field.Name,
                            null);
                    }

                    items[index] = item;
                }

                bag.Set(new EntityPropertyKey<string[]>(field.Name), items);
                return;
            }

            ThrowTypeMismatch(field, "known entity field type");
        }
        /// <summary>验证数值为有限值并位于字段范围内。</summary>
        private static void ValidateNumericRange(EntityFieldDescriptor field, double value)
        {
            if (double.IsFinite(value) == false || field.ContainsNumber(value) == false)
            {
                throw new EntityJsonValidationException(
                    EntityJsonErrorCode.RangeViolation,
                    "字段 '" + field.Name + "' 的数值超出允许范围。",
                    field.Name,
                    null);
            }
        }

        /// <summary>抛出字段类型不匹配异常；该方法不会返回。</summary>
        [DoesNotReturn]
        private static void ThrowTypeMismatch(EntityFieldDescriptor field, string expectedKind)
        {
            throw new EntityJsonValidationException(
                EntityJsonErrorCode.TypeMismatch,
                "字段 '" + field.Name + "' 期望 " + expectedKind + "，实际 JSON 判别类型不一致。",
                field.Name,
                null);
        }

        /// <summary>读取根对象中的必需整数成员。</summary>
        private static int ReadRequiredInt(JsonObject root, string name)
        {
            JsonNode? node = root[name];
            JsonValue? value = node as JsonValue;
            int result;
            if (value == null || value.TryGetValue<int>(out result) == false)
            {
                throw new EntityJsonValidationException(
                    EntityJsonErrorCode.InvalidDocument,
                    "JSON 缺少整数成员 '" + name + "'。");
            }

            return result;
        }
    }
}
