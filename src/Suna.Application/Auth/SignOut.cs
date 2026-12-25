namespace Suna.Application.Auth;

public sealed class SignOut(ISessionStore sessions, TimeProvider clock)
{
    public Task ExecuteAsync(Guid sessionId, CancellationToken cancellationToken) =>
        sessions.RevokeSessionAsync(sessionId, clock.GetUtcNow(), cancellationToken);

    /// <summary>Ends every session of the account.</summary>
    public Task ExecuteForAllAsync(Guid accountId, CancellationToken cancellationToken) =>
        sessions.RevokeSessionsAsync(accountId, clock.GetUtcNow(), cancellationToken);
}
