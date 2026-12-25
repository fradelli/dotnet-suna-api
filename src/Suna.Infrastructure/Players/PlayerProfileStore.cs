using Microsoft.EntityFrameworkCore;
using Npgsql;
using Suna.Application.Players;
using Suna.Domain.Players;
using Suna.Infrastructure.Persistence;

namespace Suna.Infrastructure.Players;

internal sealed class PlayerProfileStore(SunaDbContext context) : IPlayerProfileStore
{
    public Task<PlayerProfile?> FindAsync(Guid accountId, CancellationToken cancellationToken) =>
        context.PlayerProfiles
            .AsNoTracking()
            .SingleOrDefaultAsync(profile => profile.AccountId == accountId, cancellationToken);

    public async Task<bool> TryAddAsync(PlayerProfile profile, CancellationToken cancellationToken)
    {
        context.Add(profile);

        try
        {
            await context.SaveChangesAsync(cancellationToken);

            return true;
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // The unique index on the account decides, so two creations at the same time cannot both win.
            return false;
        }
    }

    public async Task<PlayerProfile?> ChangeAsync(
        Guid accountId,
        Action<PlayerProfile> change,
        CancellationToken cancellationToken)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        var profiles = await context.PlayerProfiles
            .FromSql($"SELECT * FROM player_profiles WHERE account_id = {accountId} FOR UPDATE")
            .ToListAsync(cancellationToken);

        if (profiles is not [var profile])
        {
            return null;
        }

        change(profile);
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return profile;
    }
}
