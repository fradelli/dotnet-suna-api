using Suna.Application.Results;
using Suna.Domain.Players;
using Suna.Domain.Sports;

namespace Suna.Application.Players;

public sealed class CreatePlayerProfile(IPlayerProfileStore profiles, TimeProvider clock)
{
    public async Task<Result<PlayerProfile>> ExecuteAsync(
        Guid accountId,
        string displayName,
        SportCode mainSport,
        PlayerLevel mainSportLevel,
        CancellationToken cancellationToken)
    {
        var profile = new PlayerProfile(
            Guid.CreateVersion7(),
            accountId,
            displayName,
            mainSport,
            mainSportLevel,
            clock.GetUtcNow());

        return await profiles.TryAddAsync(profile, cancellationToken) ? profile : PlayerErrors.ProfileAlreadyExists;
    }
}
