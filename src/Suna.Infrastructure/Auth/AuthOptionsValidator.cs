using System.Text;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace Suna.Infrastructure.Auth;

/// <summary>Names the variable that is wrong and never its value, which can be the secret.</summary>
public sealed class AuthOptionsValidator(IHostEnvironment environment) : IValidateOptions<AuthOptions>
{
    private const int MinimumSecretBytes = 32;
    private const string GoogleClientIdSuffix = ".apps.googleusercontent.com";

    public ValidateOptionsResult Validate(string? name, AuthOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var failures = new List<string>();

        if (Encoding.UTF8.GetByteCount(options.Secret) < MinimumSecretBytes)
        {
            failures.Add($"Auth__Secret must have at least {MinimumSecretBytes} characters.");
        }

        if (!Uri.TryCreate(options.WebAppUrl, UriKind.Absolute, out var url)
            || url.GetLeftPart(UriPartial.Authority) != options.WebAppUrl
            || !(url.Scheme == Uri.UriSchemeHttps || (environment.IsDevelopment() && url.Scheme == Uri.UriSchemeHttp)))
        {
            failures.Add("Auth__WebAppUrl must be an origin without path, with https outside development.");
        }

        if (!options.GoogleClientId.EndsWith(GoogleClientIdSuffix, StringComparison.Ordinal)
            && !(environment.IsDevelopment() && options.GoogleClientId.Length == 0))
        {
            failures.Add($"Auth__GoogleClientId must end with {GoogleClientIdSuffix}. Only development can leave it empty.");
        }

        if (options.CrossSiteCookie && environment.IsDevelopment())
        {
            failures.Add("Auth__CrossSiteCookie needs https, which development does not use.");
        }

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }
}
