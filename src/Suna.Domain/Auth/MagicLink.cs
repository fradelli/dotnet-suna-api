namespace Suna.Domain.Auth;

/// <summary>A link that signs in once (SU-BR-007). Only the hash of its token is stored.</summary>
public sealed class MagicLink(Guid id, string email, string tokenHash, DateTimeOffset createdAt)
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(15);

    public Guid Id { get; private set; } = id;

    public string Email { get; private set; } = email;

    public string TokenHash { get; private set; } = tokenHash;

    public DateTimeOffset CreatedAt { get; private set; } = createdAt;

    public DateTimeOffset ExpiresAt { get; private set; } = createdAt + Lifetime;

    public DateTimeOffset? UsedAt { get; private set; }

    /// <summary>When a newer link or a revoked invitation cancelled this one (SU-BR-065).</summary>
    public DateTimeOffset? CancelledAt { get; private set; }

    public bool IsExpired(DateTimeOffset now) => now >= ExpiresAt;

    public void Use(DateTimeOffset now) => UsedAt = now;
}
