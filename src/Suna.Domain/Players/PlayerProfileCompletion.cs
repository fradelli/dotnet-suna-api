namespace Suna.Domain.Players;

public enum PlayerProfileState
{
    Missing,
    Incomplete,
    Complete,
}

/// <summary>The fields that a complete profile needs.</summary>
public enum PlayerProfileField
{
    DisplayName,
    MainSportCode,
    MainSportLevel,
}

/// <summary>Says what a profile still needs before the Player area opens (SU-BR-013).</summary>
public sealed record PlayerProfileCompletion(
    PlayerProfileState State,
    IReadOnlyList<PlayerProfileField> MissingFields)
{
    public static PlayerProfileCompletion Of(PlayerProfile? profile)
    {
        if (profile is null)
        {
            return new PlayerProfileCompletion(PlayerProfileState.Missing, Enum.GetValues<PlayerProfileField>());
        }

        List<PlayerProfileField> missing = [];

        if (string.IsNullOrWhiteSpace(profile.DisplayName))
        {
            missing.Add(PlayerProfileField.DisplayName);
        }

        if (profile.MainSportLevel is null)
        {
            missing.Add(PlayerProfileField.MainSportLevel);
        }

        return new PlayerProfileCompletion(
            missing.Count == 0 ? PlayerProfileState.Complete : PlayerProfileState.Incomplete,
            missing);
    }
}
