using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

namespace HoH.Architecture.CQRS.Logging
{
    /// <summary>
    /// Serialises commands and queries for logging, replacing any member marked with
    /// <see cref="SensitiveDataAttribute"/> with <see cref="RedactedValue"/>.
    /// Deserialising with <see cref="Options"/> ignores redacted members, leaving them at their initial value
    /// (constructor parameters receive their default value).
    /// </summary>
    public static class SensitiveDataJsonSerializer
    {
        public const string RedactedValue = "***REDACTED***";

        public static JsonSerializerOptions Options { get; } = CreateOptions();

        public static string Serialize(object? item, Type itemType)
        {
            return JsonSerializer.Serialize(item, itemType, Options);
        }

        public static object? Deserialize(string json, Type itemType)
        {
            return JsonSerializer.Deserialize(json, itemType, Options);
        }

        public static bool IsSensitive(JsonPropertyInfo propertyInfo)
        {
            if (propertyInfo.AttributeProvider is not MemberInfo member)
            {
                return false;
            }

            return Attribute.IsDefined(member, typeof(SensitiveDataAttribute), inherit: true);
        }

        private static JsonSerializerOptions CreateOptions()
        {
            var resolver = new DefaultJsonTypeInfoResolver();
            resolver.Modifiers.Add(RedactSensitiveProperties);

            var options = new JsonSerializerOptions
            {
                TypeInfoResolver = resolver,
            };
            options.MakeReadOnly();

            return options;
        }

        private static void RedactSensitiveProperties(JsonTypeInfo typeInfo)
        {
            if (typeInfo.Kind != JsonTypeInfoKind.Object)
            {
                return;
            }

            foreach (var propertyInfo in typeInfo.Properties)
            {
                if (!IsSensitive(propertyInfo))
                {
                    continue;
                }

                var converterType = typeof(RedactingJsonConverter<>).MakeGenericType(propertyInfo.PropertyType);
                propertyInfo.CustomConverter = (JsonConverter)Activator.CreateInstance(converterType)!;
                propertyInfo.Set = null;
            }
        }

        private sealed class RedactingJsonConverter<T> : JsonConverter<T>
        {
            public override bool HandleNull => true;

            public override T? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
            {
                reader.Skip();
                return default;
            }

            public override void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options)
            {
                writer.WriteStringValue(RedactedValue);
            }
        }
    }
}
