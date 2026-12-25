using System.Net.Mail;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Suna.Application.Auth;
using Suna.Application.Results;

namespace Suna.Infrastructure.Auth;

internal sealed partial class GoogleIdTokenVerifier(
    IOptions<AuthOptions> options,
    GoogleSigningKeys keys,
    TimeProvider clock,
    ILogger<GoogleIdTokenVerifier> logger) : IGoogleIdTokenVerifier
{
    private static readonly string[] _issuers = ["https://accounts.google.com", "accounts.google.com"];

    private readonly JsonWebTokenHandler _handler = new();

    public async Task<Result<GoogleIdentity>> VerifyAsync(string idToken, CancellationToken cancellationToken)
    {
        var clientId = options.Value.GoogleClientId;

        if (clientId.Length == 0)
        {
            return AuthErrors.GoogleUnavailable;
        }

        if (ReadKeyId(idToken) is not { } keyId)
        {
            return AuthErrors.InvalidGoogleCredential;
        }

        SecurityKey? key;

        try
        {
            key = await keys.FindAsync(keyId, cancellationToken);
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            LogUnavailable(exception.GetType().FullName);

            return AuthErrors.GoogleUnavailable;
        }

        if (key is null)
        {
            return AuthErrors.InvalidGoogleCredential;
        }

        var result = await _handler.ValidateTokenAsync(idToken, new TokenValidationParameters
        {
            ValidIssuers = _issuers,
            ValidAudience = clientId,
            ValidAlgorithms = [SecurityAlgorithms.RsaSha256],
            IssuerSigningKey = key,
            LifetimeValidator = (_, expires, _, _) => expires > clock.GetUtcNow().UtcDateTime,
        });

        return result is { IsValid: true, SecurityToken: JsonWebToken token } && ReadIdentity(token) is { } identity
            ? identity
            : AuthErrors.InvalidGoogleCredential;
    }

    private static string? ReadKeyId(string idToken)
    {
        try
        {
            return new JsonWebToken(idToken).Kid is { Length: > 0 } keyId ? keyId : null;
        }
        catch (ArgumentException)
        {
            return null;
        }
    }

    private static GoogleIdentity? ReadIdentity(JsonWebToken token)
    {
        token.TryGetPayloadValue<string>("email", out var email);
        token.TryGetPayloadValue<bool>("email_verified", out var isEmailVerified);
        token.TryGetPayloadValue<string>("name", out var name);

        return !string.IsNullOrWhiteSpace(token.Subject) && MailAddress.TryCreate(email, out _)
            ? new GoogleIdentity(
                token.Subject,
                email!,
                isEmailVerified,
                string.IsNullOrWhiteSpace(name) ? null : name.Trim())
            : null;
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "The keys of Google could not be read: {ExceptionType}")]
    private partial void LogUnavailable(string? exceptionType);
}
