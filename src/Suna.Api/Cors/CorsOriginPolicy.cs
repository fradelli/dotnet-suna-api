namespace Suna.Api.Cors;

internal static class CorsOriginPolicy
{
    public static bool IsAllowed(string origin, CorsOptions options) =>
        options.AllowedOrigins.Contains(origin, StringComparer.Ordinal)
        || IsVercelPreview(origin, options.VercelPreview);

    /// <summary>A preview address is <c>https://{project}-{anything}-{team}.vercel.app</c>.</summary>
    private static bool IsVercelPreview(string origin, VercelPreviewOptions preview)
    {
        if (!preview.IsConfigured
            || !Uri.TryCreate(origin, UriKind.Absolute, out var uri)
            || uri.Scheme != Uri.UriSchemeHttps
            || $"https://{uri.Host}" != origin)
        {
            return false;
        }

        var prefix = $"{preview.ProjectSlug}-";
        var suffix = $"-{preview.TeamSlug}.vercel.app";

        return uri.Host.Length > prefix.Length + suffix.Length
            && uri.Host.StartsWith(prefix, StringComparison.Ordinal)
            && uri.Host.EndsWith(suffix, StringComparison.Ordinal);
    }
}
