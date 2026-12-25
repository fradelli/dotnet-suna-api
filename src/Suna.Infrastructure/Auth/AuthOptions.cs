namespace Suna.Infrastructure.Auth;

public sealed class AuthOptions
{
    public const string SectionName = "Auth";

    /// <summary>Signs the access tokens. A change ends the access tokens in use, and the browsers renew them.</summary>
    public string Secret { get; init; } = string.Empty;

    /// <summary>Origin of the web app, which opens the magic links.</summary>
    public string WebAppUrl { get; init; } = string.Empty;

    /// <summary>The ID of the web app in Google. It is public. Without it, in development, Google sign-in is off.</summary>
    public string GoogleClientId { get; init; } = string.Empty;

    /// <summary>True when the web app and the API have different sites, such as two hosting domains.</summary>
    public bool CrossSiteCookie { get; init; }
}
