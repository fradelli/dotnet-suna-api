using Microsoft.Extensions.Options;
using Suna.Infrastructure.Auth;

namespace Suna.Api.Auth;

/// <summary>The cookie that keeps the refresh token away from the scripts of the page.</summary>
public sealed class RefreshTokenCookie(IHostEnvironment environment, IOptions<AuthOptions> options)
{
    public const string Name = "suna_refresh_token";

    /// <summary>The browser sends the cookie only to the operation that needs it.</summary>
    public const string Path = "/auth/refresh";

    public static string? Read(HttpRequest request) => request.Cookies[Name];

    public void Write(HttpResponse response, string token, DateTimeOffset expiresAt) =>
        response.Cookies.Append(Name, token, Create(expiresAt));

    public void Clear(HttpResponse response) => response.Cookies.Delete(Name, Create(expiresAt: null));

    private CookieOptions Create(DateTimeOffset? expiresAt) => new()
    {
        Expires = expiresAt,
        HttpOnly = true,
        IsEssential = true,
        Path = Path,
        SameSite = options.Value.CrossSiteCookie ? SameSiteMode.None : SameSiteMode.Lax,
        Secure = !environment.IsDevelopment(),
    };
}
