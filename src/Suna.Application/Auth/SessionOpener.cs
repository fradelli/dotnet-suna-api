using Suna.Application.Results;
using Suna.Domain.Auth;

namespace Suna.Application.Auth;

/// <summary>Opens the same kind of session for every sign-in method (SU-BR-004). Call it inside a transaction.</summary>
public sealed class SessionOpener(ISessionStore sessions, ITokenService tokens)
{
    public Result<SignedInSession> Open(Account account, SessionSource source, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(account);

        if (account.Status != AccountStatus.Active)
        {
            return AuthErrors.AccountForbidden;
        }

        var session = new Session(Guid.CreateVersion7(), account.Id, source, now);
        var refreshToken = OpaqueToken.Create();
        sessions.Add(session);
        sessions.Add(new RefreshToken(Guid.CreateVersion7(), session.Id, OpaqueToken.Hash(refreshToken), now));

        return new SignedInSession(
            account,
            session.Id,
            tokens.IssueAccessToken(account.Id, session.Id, now),
            refreshToken,
            session.ExpiresAt);
    }
}
