using Microsoft.EntityFrameworkCore;
using Suna.Application.Auth;
using Suna.Domain.Auth;
using Suna.Infrastructure.Persistence;

namespace Suna.Infrastructure.Auth;

internal sealed class MagicLinkStore(SunaDbContext context) : IMagicLinkStore
{
    public async Task<BetaInvitation?> LockInvitationAsync(string email, CancellationToken cancellationToken)
    {
        var invitations = await context.BetaInvitations
            .FromSql($"SELECT * FROM beta_invitations WHERE email = {email} FOR UPDATE")
            .ToListAsync(cancellationToken);

        return invitations.SingleOrDefault();
    }

    public Task<string?> FindEmailAsync(string tokenHash, CancellationToken cancellationToken) =>
        context.MagicLinks
            .Where(link => link.TokenHash == tokenHash)
            .Select(link => link.Email)
            .SingleOrDefaultAsync(cancellationToken);

    public Task<MagicLink?> FindAsync(string tokenHash, CancellationToken cancellationToken) =>
        context.MagicLinks.SingleOrDefaultAsync(link => link.TokenHash == tokenHash, cancellationToken);

    public Task CancelAsync(string email, DateTimeOffset now, CancellationToken cancellationToken) =>
        context.MagicLinks
            .Where(link => link.Email == email && link.UsedAt == null && link.CancelledAt == null)
            .ExecuteUpdateAsync(update => update.SetProperty(link => link.CancelledAt, now), cancellationToken);

    public void Add(MagicLink link) => context.Add(link);
}
