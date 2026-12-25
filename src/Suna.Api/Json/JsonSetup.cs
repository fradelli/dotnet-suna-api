using System.Text.Json;
using System.Text.Json.Serialization;
using Suna.Domain.Players;

namespace Suna.Api.Json;

internal static class JsonSetup
{
    /// <summary>The OpenAPI file reads the first options and the controllers read the second.</summary>
    public static IServiceCollection AddJson(this IServiceCollection services)
    {
        services.ConfigureHttpJsonOptions(options =>
        {
            var serializer = options.SerializerOptions;
            serializer.NumberHandling = JsonNumberHandling.Strict;

            // The OpenAPI generator lists the codes of an enum only with this converter. The first one wins.
            serializer.Converters.Add(
                new JsonStringEnumConverter<PlayerProfileField>(GetPolicy(typeof(PlayerProfileField))));
            serializer.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseLower));
        });
        services.AddControllers().AddJsonOptions(options =>
        {
            options.JsonSerializerOptions.NumberHandling = JsonNumberHandling.Strict;
            options.JsonSerializerOptions.Converters.Add(new ExactEnumConverter(GetPolicy));
        });

        return services;
    }

    // The values of PlayerProfileField are names of JSON fields, so they keep the case of the fields.
    private static JsonNamingPolicy GetPolicy(Type type) =>
        type == typeof(PlayerProfileField) ? JsonNamingPolicy.CamelCase : JsonNamingPolicy.SnakeCaseLower;
}
