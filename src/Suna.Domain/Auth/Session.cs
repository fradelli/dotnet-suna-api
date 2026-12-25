namespace Suna.Domain.Auth;

/// <summary>A sign-in on one browser. It ends after 14 days without use or 30 days in total (SU-BR-010).</summary>
public sealed class Session(Guid id, Guid accountId, SessionSource source, DateTimeOffset createdAt)
{
    public static readonly TimeSpan IdleLifetime = TimeSpan.FromDays(14);
    public static readonly TimeSpan TotalLifetime = TimeSpan.FromDays(30);

    public Guid Id { get; private set; } = id;

    public Guid AccountId { get; private set; } = accountId;

    public SessionSource Source { get; private set; } = source;

    public DateTimeOffset CreatedAt { get; private set; } = createdAt;

    public DateTimeOffset LastUsedAt { get; private set; } = createdAt;

    /// <summary>When the session ends if nobody uses it again. Never later than 30 days after the sign-in.</summary>
    public DateTimeOffset ExpiresAt { get; private set; } = createdAt + IdleLifetime;

    public DateTimeOffset? RevokedAt { get; private set; }

    public bool IsExpired(DateTimeOffset now) => now >= ExpiresAt;

    public bool IsActive(DateTimeOffset now) => RevokedAt is null && !IsExpired(now);

    public void Use(DateTimeOffset now)
    {
        var idleEnd = now + IdleLifetime;
        var totalEnd = CreatedAt + TotalLifetime;

        LastUsedAt = now;
        ExpiresAt = idleEnd < totalEnd ? idleEnd : totalEnd;
    }

    public void Revoke(DateTimeOffset now) => RevokedAt ??= now;
}
