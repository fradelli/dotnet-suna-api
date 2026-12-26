using Microsoft.Extensions.Options;
using Suna.Infrastructure.Auth;

namespace Suna.Api.Cors;

/// <summary>
/// Outside development, the web app that opens the magic links must also be able to call the API. It reads the
/// address from the configuration, because <see cref="AuthOptions"/> has its own validation.
/// </summary>
internal sealed class WebAppOriginValidator(IHostEnvironment environment, IConfiguration configuration)
    : IValidateOptions<CorsOptions>
{
    public ValidateOptionsResult Validate(string? name, CorsOptions options)
    {
        var webAppUrl = configuration[$"{AuthOptions.SectionName}:{nameof(AuthOptions.WebAppUrl)}"];

        return environment.IsDevelopment()
            || string.IsNullOrEmpty(webAppUrl)
            || options.AllowedOrigins.Count == 0
            || CorsOriginPolicy.IsAllowed(webAppUrl, options)
                ? ValidateOptionsResult.Success
                : ValidateOptionsResult.Fail("Cors__AllowedOrigins must include Auth__WebAppUrl outside development.");
    }
}
