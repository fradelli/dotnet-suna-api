using System.Text.Json;
using System.Text.Json.Serialization;

namespace Suna.Api.Json;

/// <summary>
/// Accepts only the exact public code of a value. <see cref="JsonStringEnumConverter"/> also accepts another case
/// and a list such as <c>"beginner, advanced"</c>, which it joins into a value that does not exist.
/// </summary>
internal sealed class ExactEnumConverter(Func<Type, JsonNamingPolicy> getPolicy) : JsonConverterFactory
{
    public override bool CanConvert(Type typeToConvert) => typeToConvert.IsEnum;

    public override JsonConverter CreateConverter(Type typeToConvert, JsonSerializerOptions options) =>
        (JsonConverter)Activator.CreateInstance(
            typeof(Converter<>).MakeGenericType(typeToConvert),
            getPolicy(typeToConvert))!;

    private sealed class Converter<T>(JsonNamingPolicy policy) : JsonConverter<T>
        where T : struct, Enum
    {
        private readonly Dictionary<string, T> _values =
            Enum.GetValues<T>().ToDictionary(value => policy.ConvertName(value.ToString()), StringComparer.Ordinal);

        public override T Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
            reader.TokenType == JsonTokenType.String && _values.TryGetValue(reader.GetString()!, out var value)
                ? value
                : throw new JsonException();

        public override void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options) =>
            writer.WriteStringValue(policy.ConvertName(value.ToString()));
    }
}
