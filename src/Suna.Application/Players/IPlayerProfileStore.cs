using Suna.Domain.Players;

namespace Suna.Application.Players;

public interface IPlayerProfileStore
{
    Task<PlayerProfile?> FindAsync(Guid accountId, CancellationToken cancellationToken);

    /// <summary>Saves the profile. Returns false when the account already has one.</summary>
    Task<bool> TryAddAsync(PlayerProfile profile, CancellationToken cancellationToken);

    /// <summary>
    /// Locks the profile of the account, applies the change, and saves it. Returns null when there is no profile.
    /// </summary>
    Task<PlayerProfile?> ChangeAsync(
        Guid accountId,
        Action<PlayerProfile> change,
        CancellationToken cancellationToken);
}
