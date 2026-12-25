using System.Text.Json;
using System.Text.Json.Serialization;
using Suna.Domain.Players;

namespace Suna.Api.Json;

internal static class JsonSetup
{
    /// <summary>The OpenAPI file reads the first options and the controllers read the second.</summary>
    public static IServiceCollection AddJson(this IServiceCollection services)
    {
        services.ConfigureHttpJsonOptions(options => Apply(options.SerializerOptions));
        services.AddControllers().AddJsonOptions(options => Apply(options.JsonSerializerOptions));

        return services;
    }

    private static void Apply(JsonSerializerOptions options)
    {
        options.NumberHandling = JsonNumberHandling.Strict;
        // The values are names of JSON fields, so they keep the case of the fields. The first converter wins.
        options.Converters.Add(
            new JsonStringEnumConverter<PlayerProfileField>(JsonNamingPolicy.CamelCase, allowIntegerValues: false));
        options.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseLower, allowIntegerValues: false));
    }
}
