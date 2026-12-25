using System.Text.Json;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Suna.Infrastructure.Persistence;

/// <summary>Stores a fixed value as its public code, such as <c>magic_link</c>.</summary>
internal sealed class SnakeCaseEnumConverter<T>() : ValueConverter<T, string>(value => ToText(value), text => FromText(text))
    where T : struct, Enum
{
    private static string ToText(T value) => JsonNamingPolicy.SnakeCaseLower.ConvertName(value.ToString());

    private static T FromText(string text) => Enum.GetValues<T>().Single(value => ToText(value) == text);
}
