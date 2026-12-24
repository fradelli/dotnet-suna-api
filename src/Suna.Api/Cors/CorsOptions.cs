namespace Suna.Api.Cors;

internal sealed class CorsOptions
{
    public const string SectionName = "Cors";

    /// <summary>Exact origins, such as <c>https://appsuna.com.br</c>.</summary>
    public IReadOnlyList<string> AllowedOrigins { get; init; } = [];

    /// <summary>Accepts the preview deployments of one Vercel project. Not allowed in production.</summary>
    public VercelPreviewOptions VercelPreview { get; init; } = new();
}

internal sealed class VercelPreviewOptions
{
    public string ProjectSlug { get; init; } = string.Empty;

    public string TeamSlug { get; init; } = string.Empty;

    public bool IsConfigured => ProjectSlug.Length > 0 && TeamSlug.Length > 0;
}
