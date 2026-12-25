using System.ComponentModel.DataAnnotations;
using Suna.Domain.Players;
using Suna.Domain.Sports;

namespace Suna.Api.Contracts;

/// <summary>The length of a display name, without the outer spaces (SU-BR-075).</summary>
internal static class DisplayNameLength
{
    public const int Minimum = 2;
    public const int Maximum = 80;
}

public sealed record CreatePlayerProfileRequest
{
    /// <summary>The API removes the spaces at the start and at the end.</summary>
    [Required]
    [StringLength(DisplayNameLength.Maximum, MinimumLength = DisplayNameLength.Minimum)]
    [NoNullCharacter]
    public required string DisplayName { get; init => field = value?.Trim()!; }

    [Required]
    public required SportCode MainSportCode { get; init; }

    [Required]
    public required PlayerLevel MainSportLevel { get; init; }
}

/// <summary>Changes only the fields that it has. A null field counts as absent.</summary>
public sealed record UpdatePlayerProfileRequest : IValidatableObject
{
    /// <summary>The API removes the spaces at the start and at the end.</summary>
    [StringLength(DisplayNameLength.Maximum, MinimumLength = DisplayNameLength.Minimum)]
    [NoNullCharacter]
    public string? DisplayName { get; init => field = value?.Trim(); }

    /// <summary>Another sport without a level clears the level.</summary>
    public SportCode? MainSportCode { get; init; }

    public PlayerLevel? MainSportLevel { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (this is { DisplayName: null, MainSportCode: null, MainSportLevel: null })
        {
            yield return new ValidationResult("Send at least one field of the profile.", ["profile"]);
        }
    }
}

/// <summary>PostgreSQL text cannot hold this character, so without the check the request would answer 500.</summary>
[AttributeUsage(AttributeTargets.Property)]
internal sealed class NoNullCharacterAttribute() : ValidationAttribute("The field {0} has an invalid character.")
{
    public override bool IsValid(object? value) => value is not string text || !text.Contains('\0', StringComparison.Ordinal);
}

internal sealed record PlayerProfileCompletionResponse(
    [property: Required] PlayerProfileState State,
    [property: Required] bool IsComplete,
    [property: Required] IReadOnlyList<PlayerProfileField> MissingFields)
{
    public static PlayerProfileCompletionResponse From(PlayerProfile? profile)
    {
        var completion = PlayerProfileCompletion.Of(profile);

        return new PlayerProfileCompletionResponse(
            completion.State,
            completion.State == PlayerProfileState.Complete,
            completion.MissingFields);
    }
}

/// <param name="SportCode">The only main sport.</param>
/// <param name="Level">Null until the player chooses a level for this sport.</param>
internal sealed record PlayerMainSportResponse(
    [property: Required] SportCode SportCode,
    [property: Required] PlayerLevel? Level);

internal sealed record PlayerProfileResponse(
    [property: Required] Guid Id,
    [property: Required] string DisplayName,
    [property: Required] PlayerMainSportResponse MainSport,
    [property: Required] PlayerProfileCompletionResponse Completion,
    [property: Required] DateTime CreatedAt,
    [property: Required] DateTime UpdatedAt)
{
    public static PlayerProfileResponse From(PlayerProfile profile) => new(
        profile.Id,
        profile.DisplayName,
        new PlayerMainSportResponse(profile.MainSportCode, profile.MainSportLevel),
        PlayerProfileCompletionResponse.From(profile),
        ToStoredPrecision(profile.CreatedAt),
        ToStoredPrecision(profile.UpdatedAt));

    // PostgreSQL keeps microseconds, so the answer to a write equals the next read.
    private static DateTime ToStoredPrecision(DateTimeOffset time) =>
        time.UtcDateTime.AddTicks(-(time.Ticks % TimeSpan.TicksPerMicrosecond));
}

/// <param name="Profile">Null when the account has no player profile.</param>
/// <param name="Completion">What the profile still needs.</param>
internal sealed record CurrentPlayerProfileResponse(
    [property: Required] PlayerProfileResponse? Profile,
    [property: Required] PlayerProfileCompletionResponse Completion)
{
    public static CurrentPlayerProfileResponse From(PlayerProfile? profile) => new(
        profile is null ? null : PlayerProfileResponse.From(profile),
        PlayerProfileCompletionResponse.From(profile));
}
