namespace Suna.Domain.Auth;

/// <summary>Permission of one email to sign in during the closed Beta (SU-BR-006).</summary>
public sealed class BetaInvitation(Guid id, string email, DateTimeOffset createdAt)
{
    public Guid Id { get; private set; } = id;

    public string Email { get; private set; } = email;

    public DateTimeOffset CreatedAt { get; private set; } = createdAt;

    public DateTimeOffset? RevokedAt { get; private set; }

    public bool IsActive => RevokedAt is null;

    public void Reactivate() => RevokedAt = null;

    public void Revoke(DateTimeOffset now) => RevokedAt ??= now;
}
