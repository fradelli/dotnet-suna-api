using Suna.Domain.Auth;

namespace Suna.Application.Auth;

public interface IExternalIdentityStore
{
    Task<Account?> FindAccountAsync(IdentityProvider provider, string subject, CancellationToken cancellationToken);

    /// <summary>Returns true when the account already has an identity of the provider.</summary>
    Task<bool> IsLinkedAsync(Guid accountId, IdentityProvider provider, CancellationToken cancellationToken);

    void Add(ExternalIdentity identity);
}
