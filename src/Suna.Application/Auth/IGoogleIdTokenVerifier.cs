using Suna.Application.Results;

namespace Suna.Application.Auth;

public interface IGoogleIdTokenVerifier
{
    /// <summary>Accepts only a token that Google signed for the web app and that has not expired.</summary>
    Task<Result<GoogleIdentity>> VerifyAsync(string idToken, CancellationToken cancellationToken);
}

/// <summary>What Google says about the person. The caller decides what to do with an email that is not verified.</summary>
public sealed record GoogleIdentity(string Subject, string Email, bool IsEmailVerified, string? Name);
