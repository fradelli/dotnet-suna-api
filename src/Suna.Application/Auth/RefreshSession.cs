using Suna.Application.Results;
using Suna.Domain.Auth;

namespace Suna.Application.Auth;

/// <summary>Replaces the refresh token and issues a new access token.</summary>
public sealed class RefreshSession(
    IAuthTransaction transaction,
    ISessionStore sessions,
    ITokenService tokens,
    TimeProvider clock)
{
    public async Task<Result<SignedInSession>> ExecuteAsync(string refreshToken, CancellationToken cancellationToken)
    {
        if (await sessions.FindSessionIdAsync(OpaqueToken.Hash(refreshToken), cancellationToken) is not { } sessionId)
        {
            return AuthErrors.InvalidRefreshToken;
        }

        return await transaction.RunAsync(() => RefreshAsync(sessionId, refreshToken, cancellationToken), cancellationToken);
    }

    private async Task<Result<SignedInSession>> RefreshAsync(
        Guid sessionId,
        string refreshToken,
        CancellationToken cancellationToken)
    {
        var session = await sessions.LockSessionAsync(sessionId, cancellationToken);
        var token = await sessions.FindRefreshTokenAsync(OpaqueToken.Hash(refreshToken), cancellationToken);

        if (session is null
            || token is null
            || await sessions.FindAccountAsync(session.AccountId, cancellationToken) is not { } account)
        {
            return AuthErrors.InvalidRefreshToken;
        }

        var now = clock.GetUtcNow();

        if (session.RevokedAt is not null)
        {
            return AuthErrors.RefreshTokenRevoked;
        }

        if (session.IsExpired(now))
        {
            return AuthErrors.RefreshTokenExpired;
        }

        if (token.IsReuse(now))
        {
            session.Revoke(now);

            return AuthErrors.RefreshTokenReused;
        }

        if (account.Status != AccountStatus.Active)
        {
            return AuthErrors.AccountForbidden;
        }

        var next = token.ReplacedById is null
            ? Replace(token, refreshToken, now)
            : await FindCurrentAsync(token, refreshToken, cancellationToken);

        if (next is null)
        {
            return AuthErrors.InvalidRefreshToken;
        }

        session.Use(now);

        return new SignedInSession(
            account,
            session.Id,
            tokens.IssueAccessToken(account.Id, session.Id, now),
            next,
            session.ExpiresAt);
    }

    private string Replace(RefreshToken token, string value, DateTimeOffset now)
    {
        var nextId = Guid.CreateVersion7();
        var next = tokens.DeriveRefreshToken(value, nextId);
        token.Replace(nextId, now);
        sessions.Add(new RefreshToken(nextId, token.SessionId, OpaqueToken.Hash(next), now));

        return next;
    }

    /// <summary>Follows the replacements to the token in use, which another tab has just received.</summary>
    private async Task<string?> FindCurrentAsync(RefreshToken token, string value, CancellationToken cancellationToken)
    {
        while (token.ReplacedById is { } nextId)
        {
            value = tokens.DeriveRefreshToken(value, nextId);

            // The hash differs only when the secret of the API changed after the replacement.
            if (await sessions.FindRefreshTokenAsync(nextId, cancellationToken) is not { } next
                || next.TokenHash != OpaqueToken.Hash(value))
            {
                return null;
            }

            token = next;
        }

        return value;
    }
}
