namespace Suna.Domain.Auth;

/// <summary>One person. The same account holds every context of that person (SU-BR-001).</summary>
public sealed class Account(Guid id, string email, DateTimeOffset createdAt, string? displayName = null)
{
    public Guid Id { get; private set; } = id;

    public string Email { get; private set; } = email;

    public string? DisplayName { get; private set; } = displayName;

    public AccountStatus Status { get; private set; } = AccountStatus.Active;

    public DateTimeOffset CreatedAt { get; private set; } = createdAt;
}
