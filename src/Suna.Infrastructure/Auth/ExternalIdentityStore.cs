using Microsoft.EntityFrameworkCore;
using Suna.Application.Auth;
using Suna.Domain.Auth;
using Suna.Infrastructure.Persistence;

namespace Suna.Infrastructure.Auth;

internal sealed class ExternalIdentityStore(SunaDbContext context) : IExternalIdentityStore
{
    public Task<Account?> FindAccountAsync(
        IdentityProvider provider,
        string subject,
        CancellationToken cancellationToken) =>
        context.ExternalIdentities
            .Where(identity => identity.Provider == provider && identity.Subject == subject)
            .Join(context.Accounts, identity => identity.AccountId, account => account.Id, (_, account) => account)
            .SingleOrDefaultAsync(cancellationToken);

    public Task<bool> IsLinkedAsync(Guid accountId, IdentityProvider provider, CancellationToken cancellationToken) =>
        context.ExternalIdentities.AnyAsync(
            identity => identity.AccountId == accountId && identity.Provider == provider,
            cancellationToken);

    public void Add(ExternalIdentity identity) => context.Add(identity);
}
