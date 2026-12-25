using Microsoft.EntityFrameworkCore;
using Suna.Application.Auth;
using Suna.Domain.Auth;
using Suna.Infrastructure.Persistence;

namespace Suna.Infrastructure.Auth;

internal sealed class SessionStore(SunaDbContext context) : ISessionStore
{
    public Task<Account?> FindAccountAsync(Guid id, CancellationToken cancellationToken) =>
        context.Accounts.SingleOrDefaultAsync(account => account.Id == id, cancellationToken);

    public Task<Account?> FindAccountAsync(string email, CancellationToken cancellationToken) =>
        context.Accounts.SingleOrDefaultAsync(account => account.Email == email, cancellationToken);

    // Not tracked: LockSessionAsync would return this copy instead of the row that it reads under the lock.
    public Task<Session?> FindSessionAsync(Guid id, CancellationToken cancellationToken) =>
        context.Sessions.AsNoTracking().SingleOrDefaultAsync(session => session.Id == id, cancellationToken);

    public async Task<Session?> LockSessionAsync(Guid id, CancellationToken cancellationToken)
    {
        var sessions = await context.Sessions
            .FromSql($"SELECT * FROM sessions WHERE id = {id} FOR UPDATE")
            .ToListAsync(cancellationToken);

        return sessions.SingleOrDefault();
    }

    public Task<Guid?> FindSessionIdAsync(string refreshTokenHash, CancellationToken cancellationToken) =>
        context.RefreshTokens
            .Where(token => token.TokenHash == refreshTokenHash)
            .Select(token => (Guid?)token.SessionId)
            .SingleOrDefaultAsync(cancellationToken);

    public Task<RefreshToken?> FindRefreshTokenAsync(string tokenHash, CancellationToken cancellationToken) =>
        context.RefreshTokens.SingleOrDefaultAsync(token => token.TokenHash == tokenHash, cancellationToken);

    public Task<RefreshToken?> FindRefreshTokenAsync(Guid id, CancellationToken cancellationToken) =>
        context.RefreshTokens.SingleOrDefaultAsync(token => token.Id == id, cancellationToken);

    public Task RevokeSessionAsync(Guid id, DateTimeOffset now, CancellationToken cancellationToken) =>
        RevokeAsync(context.Sessions.Where(session => session.Id == id), now, cancellationToken);

    public Task RevokeSessionsAsync(Guid accountId, DateTimeOffset now, CancellationToken cancellationToken) =>
        RevokeAsync(context.Sessions.Where(session => session.AccountId == accountId), now, cancellationToken);

    public void Add(Account account) => context.Add(account);

    public void Add(Session session) => context.Add(session);

    public void Add(RefreshToken token) => context.Add(token);

    private static Task<int> RevokeAsync(
        IQueryable<Session> sessions,
        DateTimeOffset now,
        CancellationToken cancellationToken) =>
        sessions
            .Where(session => session.RevokedAt == null)
            .ExecuteUpdateAsync(update => update.SetProperty(session => session.RevokedAt, now), cancellationToken);
}
