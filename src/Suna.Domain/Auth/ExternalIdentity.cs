namespace Suna.Domain.Auth;

/// <summary>Links an account to its identity in another provider (SU-BR-009).</summary>
public sealed class ExternalIdentity(
    Guid id,
    Guid accountId,
    IdentityProvider provider,
    string subject,
    DateTimeOffset createdAt)
{
    public Guid Id { get; private set; } = id;

    public Guid AccountId { get; private set; } = accountId;

    public IdentityProvider Provider { get; private set; } = provider;

    /// <summary>The ID of the person in the provider. Unlike the email, it never changes.</summary>
    public string Subject { get; private set; } = subject;

    public DateTimeOffset CreatedAt { get; private set; } = createdAt;
}
