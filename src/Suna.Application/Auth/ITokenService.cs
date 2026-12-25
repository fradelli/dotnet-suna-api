namespace Suna.Application.Auth;

/// <summary>The token operations that need the secret of the API.</summary>
public interface ITokenService
{
    AccessToken IssueAccessToken(Guid accountId, Guid sessionId, DateTimeOffset now);

    /// <summary>Returns null when the token is malformed, expired, or not signed by the API.</summary>
    Task<AccessTokenClaims?> ReadAccessTokenAsync(string token);

    /// <summary>
    /// Creates the refresh token that follows another. The same input gives the same token, so two
    /// renewals at the same time receive one token and the session never splits in two.
    /// </summary>
    string DeriveRefreshToken(string previousToken, Guid nextId);
}

public sealed record AccessToken(string Value, DateTimeOffset ExpiresAt);

public sealed record AccessTokenClaims(Guid AccountId, Guid SessionId);
