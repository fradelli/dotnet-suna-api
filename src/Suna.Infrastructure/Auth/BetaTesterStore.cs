using Microsoft.EntityFrameworkCore;
using Suna.Application.Auth;
using Suna.Domain.Auth;
using Suna.Infrastructure.Persistence;

namespace Suna.Infrastructure.Auth;

internal sealed class BetaTesterStore(SunaDbContext context) : IBetaTesterStore
{
    public void Add(BetaInvitation invitation) => context.Add(invitation);

    public async Task<BetaTesterData> CountAsync(string email, CancellationToken cancellationToken)
    {
        var accounts = context.Accounts.Where(account => account.Email == email);

        return new BetaTesterData(
            await context.BetaInvitations.CountAsync(invitation => invitation.Email == email, cancellationToken),
            await context.MagicLinks.CountAsync(link => link.Email == email, cancellationToken),
            await accounts.CountAsync(cancellationToken),
            await context.ExternalIdentities.CountAsync(
                identity => accounts.Any(account => account.Id == identity.AccountId),
                cancellationToken),
            await context.Sessions.CountAsync(
                session => accounts.Any(account => account.Id == session.AccountId),
                cancellationToken),
            await context.PlayerProfiles.CountAsync(
                profile => accounts.Any(account => account.Id == profile.AccountId),
                cancellationToken));
    }

    public async Task DeleteAsync(string email, CancellationToken cancellationToken)
    {
        await context.MagicLinks.Where(link => link.Email == email).ExecuteDeleteAsync(cancellationToken);

        // The foreign keys delete everything else about the account: identities, sessions, tokens, and player profile.
        await context.Accounts.Where(account => account.Email == email).ExecuteDeleteAsync(cancellationToken);
        await context.BetaInvitations
            .Where(invitation => invitation.Email == email)
            .ExecuteDeleteAsync(cancellationToken);
    }
}
