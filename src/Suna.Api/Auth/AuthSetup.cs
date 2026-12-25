using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http.Features;
using Suna.Application.Auth;

namespace Suna.Api.Auth;

internal static class AuthSetup
{
    /// <summary>An action that needs a session has <c>[Authorize]</c>.</summary>
    public static IServiceCollection AddSessionAuthentication(this IServiceCollection services)
    {
        services
            .AddAuthentication(SessionAuthenticationHandler.SchemeName)
            .AddScheme<AuthenticationSchemeOptions, SessionAuthenticationHandler>(
                SessionAuthenticationHandler.SchemeName,
                configureOptions: null);
        services.AddAuthorization();
        services.AddSingleton<RefreshTokenCookie>();

        return services;
    }

    /// <summary>Returns the session of an action that has <c>[Authorize]</c>.</summary>
    public static CurrentSession GetCurrentSession(this HttpContext context) =>
        context.Features.GetRequiredFeature<CurrentSession>();
}
