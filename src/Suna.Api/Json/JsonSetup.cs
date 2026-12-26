using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;
using Suna.Api.Errors;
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
        services.AddControllers(options =>
        {
            // Validation messages and paths use the JSON name of a field.
            options.ModelMetadataDetailsProviders.Add(new SystemTextJsonValidationMetadataProvider());
        })
        .ConfigureApiBehaviorOptions(options => options.InvalidModelStateResponseFactory = ValidationProblem.Create)
        .AddJsonOptions(options =>
        {
            // The message of the JSON reader has the names of .NET types.
            options.AllowInputFormatterExceptionMessages = false;
            options.JsonSerializerOptions.TypeInfoResolver =
                new DefaultJsonTypeInfoResolver { Modifiers = { LeaveRequiredToValidation } };
            options.JsonSerializerOptions.NumberHandling = JsonNumberHandling.Strict;
            options.JsonSerializerOptions.Converters.Add(new ExactEnumConverter(GetPolicy));
        });

        return services;
    }

    /// <summary>
    /// The JSON reader stops at the first failure and does not name a missing field. <c>[Required]</c> names each one,
    /// but only sees a field that can be null.
    /// </summary>
    private static void LeaveRequiredToValidation(JsonTypeInfo type)
    {
        foreach (var property in type.Properties)
        {
            property.IsRequired &= property.PropertyType.IsValueType
                && Nullable.GetUnderlyingType(property.PropertyType) is null;
        }
    }

    // The values of PlayerProfileField are names of JSON fields, so they keep the case of the fields.
    private static JsonNamingPolicy GetPolicy(Type type) =>
        type == typeof(PlayerProfileField) ? JsonNamingPolicy.CamelCase : JsonNamingPolicy.SnakeCaseLower;
}
