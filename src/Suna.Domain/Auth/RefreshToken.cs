namespace Suna.Domain.Auth;

/// <summary>A token that renews a session once. Only its hash is stored.</summary>
public sealed class RefreshToken(Guid id, Guid sessionId, string tokenHash, DateTimeOffset createdAt)
{
    /// <summary>How long a replaced token still renews the session, so two open tabs stay signed in.</summary>
    public static readonly TimeSpan ReplacementGrace = TimeSpan.FromSeconds(30);

    public Guid Id { get; private set; } = id;

    public Guid SessionId { get; private set; } = sessionId;

    public string TokenHash { get; private set; } = tokenHash;

    public DateTimeOffset CreatedAt { get; private set; } = createdAt;

    public DateTimeOffset? ReplacedAt { get; private set; }

    public Guid? ReplacedById { get; private set; }

    /// <summary>True when the token was replaced too long ago, which means that someone may have stolen it.</summary>
    public bool IsReuse(DateTimeOffset now) => ReplacedAt is { } replacedAt && now - replacedAt >= ReplacementGrace;

    public void Replace(Guid nextId, DateTimeOffset now)
    {
        ReplacedAt = now;
        ReplacedById = nextId;
    }
}
