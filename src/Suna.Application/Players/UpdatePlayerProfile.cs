using Suna.Application.Results;
using Suna.Domain.Players;
using Suna.Domain.Sports;

namespace Suna.Application.Players;

/// <summary>Changes only the values that are not null.</summary>
public sealed class UpdatePlayerProfile(IPlayerProfileStore profiles, TimeProvider clock)
{
    public async Task<Result<PlayerProfile>> ExecuteAsync(
        Guid accountId,
        string? displayName,
        SportCode? mainSport,
        PlayerLevel? mainSportLevel,
        CancellationToken cancellationToken)
    {
        var profile = await profiles.ChangeAsync(
            accountId,
            current => current.Change(displayName, mainSport, mainSportLevel, clock.GetUtcNow()),
            cancellationToken);

        return profile is null ? PlayerErrors.ProfileNotFound : profile;
    }
}
