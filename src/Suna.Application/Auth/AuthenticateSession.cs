using Suna.Application.Results;
using Suna.Domain.Auth;

namespace Suna.Application.Auth;

/// <summary>
/// Checks an access token against the database on every request, so a revoked session stops at once
/// and not when the token expires.
/// </summary>
public sealed class AuthenticateSession(ISessionStore sessions, ITokenService tokens, TimeProvider clock)
{
    public async Task<Result<CurrentSession>> ExecuteAsync(string accessToken, CancellationToken cancellationToken)
    {
        if (await tokens.ReadAccessTokenAsync(accessToken) is not { } claims
            || await sessions.FindSessionAsync(claims.SessionId, cancellationToken) is not { } session
            || session.AccountId != claims.AccountId
            || await sessions.FindAccountAsync(claims.AccountId, cancellationToken) is not { } account)
        {
            return AuthErrors.InvalidAccessToken;
        }

        if (!session.IsActive(clock.GetUtcNow()))
        {
            return AuthErrors.SessionInactive;
        }

        return account.Status == AccountStatus.Active
            ? new CurrentSession(account, session.Id)
            : AuthErrors.AccountForbidden;
    }
}
