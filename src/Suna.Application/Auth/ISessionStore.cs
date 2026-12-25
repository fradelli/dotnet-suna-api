using Suna.Domain.Auth;

namespace Suna.Application.Auth;

public interface ISessionStore
{
    Task<Account?> FindAccountAsync(Guid id, CancellationToken cancellationToken);

    Task<Account?> FindAccountAsync(string email, CancellationToken cancellationToken);

    Task<Session?> FindSessionAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>Makes every other renewal of the session wait for the end of the transaction.</summary>
    Task<Session?> LockSessionAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>Finds the session of a refresh token, without a lock.</summary>
    Task<Guid?> FindSessionIdAsync(string refreshTokenHash, CancellationToken cancellationToken);

    Task<RefreshToken?> FindRefreshTokenAsync(string tokenHash, CancellationToken cancellationToken);

    Task<RefreshToken?> FindRefreshTokenAsync(Guid id, CancellationToken cancellationToken);

    Task RevokeSessionAsync(Guid id, DateTimeOffset now, CancellationToken cancellationToken);

    Task RevokeSessionsAsync(Guid accountId, DateTimeOffset now, CancellationToken cancellationToken);

    void Add(Account account);

    void Add(Session session);

    void Add(RefreshToken token);
}
