using Microsoft.Extensions.Options;
using Microsoft.Net.Http.Headers;
using FrameworkCorsOptions = Microsoft.AspNetCore.Cors.Infrastructure.CorsOptions;

namespace Suna.Api.Cors;

internal static class CorsSetup
{
    public static IServiceCollection AddFrontendCors(this IServiceCollection services)
    {
        services.AddOptions<CorsOptions>().BindConfiguration(CorsOptions.SectionName).ValidateOnStart();
        services.AddSingleton<IValidateOptions<CorsOptions>, CorsOptionsValidator>();
        services.AddSingleton<IValidateOptions<CorsOptions>, WebAppOriginValidator>();
        services.AddCors();

        // Credentials are allowed because the browser sends the refresh cookie.
        services.AddOptions<FrameworkCorsOptions>().Configure<IOptions<CorsOptions>>((framework, options) =>
            framework.AddDefaultPolicy(policy => policy
                .SetIsOriginAllowed(origin => CorsOriginPolicy.IsAllowed(origin, options.Value))
                .WithHeaders(HeaderNames.Accept, HeaderNames.Authorization, HeaderNames.ContentType)
                .WithMethods(HttpMethods.Get, HttpMethods.Post, HttpMethods.Patch)
                .AllowCredentials()));

        return services;
    }
}
