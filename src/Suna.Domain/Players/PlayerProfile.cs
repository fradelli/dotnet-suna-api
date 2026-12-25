using Suna.Domain.Sports;

namespace Suna.Domain.Players;

/// <summary>How an account appears as a player. An account has at most one (SU-BR-012).</summary>
public sealed class PlayerProfile(
    Guid id,
    Guid accountId,
    string displayName,
    SportCode mainSportCode,
    PlayerLevel? mainSportLevel,
    DateTimeOffset createdAt)
{
    public Guid Id { get; private set; } = id;

    public Guid AccountId { get; private set; } = accountId;

    public string DisplayName { get; private set; } = displayName;

    /// <summary>The only main sport (SU-BR-015).</summary>
    public SportCode MainSportCode { get; private set; } = mainSportCode;

    /// <summary>The level in the main sport, or null until the player declares it.</summary>
    public PlayerLevel? MainSportLevel { get; private set; } = mainSportLevel;

    public DateTimeOffset CreatedAt { get; private set; } = createdAt;

    public DateTimeOffset UpdatedAt { get; private set; } = createdAt;

    /// <summary>Changes the values that are not null.</summary>
    public void Change(string? displayName, SportCode? mainSport, PlayerLevel? mainSportLevel, DateTimeOffset now)
    {
        if (mainSport is { } sport && sport != MainSportCode)
        {
            // A level belongs to one sport (SU-BR-016), so another sport starts without one (SU-BR-018).
            MainSportCode = sport;
            MainSportLevel = null;
        }

        DisplayName = displayName ?? DisplayName;
        MainSportLevel = mainSportLevel ?? MainSportLevel;
        UpdatedAt = now;
    }
}
