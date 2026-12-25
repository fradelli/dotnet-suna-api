using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;

namespace Suna.Api.Cors;

internal sealed partial class CorsOptionsValidator(IHostEnvironment environment) : IValidateOptions<CorsOptions>
{
    private const string Origins = "Cors__AllowedOrigins";
    private const string Preview = "Cors__VercelPreview";

    public ValidateOptionsResult Validate(string? name, CorsOptions options)
    {
        var failures = new List<string>();

        if (options.AllowedOrigins.Count == 0)
        {
            failures.Add($"{Origins}__0 is required.");
        }

        for (var index = 0; index < options.AllowedOrigins.Count; index++)
        {
            if (!IsOrigin(options.AllowedOrigins[index], out var uri))
            {
                failures.Add($"{Origins}__{index} must be an origin without path, query, or trailing slash.");
            }
            else if (!environment.IsDevelopment() && (uri.Scheme != Uri.UriSchemeHttps || uri.IsLoopback))
            {
                failures.Add($"{Origins}__{index} must use https and a public host outside development.");
            }
        }

        ValidatePreview(options.VercelPreview, failures);

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }

    private void ValidatePreview(VercelPreviewOptions preview, List<string> failures)
    {
        if (preview.ProjectSlug.Length == 0 && preview.TeamSlug.Length == 0)
        {
            return;
        }

        if (!Slug().IsMatch(preview.ProjectSlug) || !Slug().IsMatch(preview.TeamSlug))
        {
            failures.Add($"{Preview}__ProjectSlug and {Preview}__TeamSlug must both be valid slugs.");
        }

        if (environment.IsProduction())
        {
            failures.Add($"{Preview} is not allowed in production.");
        }
    }

    private static bool IsOrigin(string value, out Uri uri) =>
        Uri.TryCreate(value, UriKind.Absolute, out uri!)
        && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp)
        && uri.GetLeftPart(UriPartial.Authority) == value
        && uri.UserInfo.Length == 0;

    [GeneratedRegex(@"\A[a-z0-9](?:[a-z0-9-]*[a-z0-9])?\z")]
    private static partial Regex Slug();
}
