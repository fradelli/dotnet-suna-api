using Suna.Domain.Players;
using Suna.Domain.Sports;

namespace Suna.UnitTests;

public sealed class PlayerProfileTests
{
    private static readonly DateTimeOffset _created = new(2026, 12, 25, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Missing_profile_needs_every_field()
    {
        var completion = PlayerProfileCompletion.Of(null);

        Assert.Equal(PlayerProfileState.Missing, completion.State);
        Assert.Equal(
            [PlayerProfileField.DisplayName, PlayerProfileField.MainSportCode, PlayerProfileField.MainSportLevel],
            completion.MissingFields);
    }

    [Fact]
    public void Profile_with_name_sport_and_level_is_complete()
    {
        var completion = PlayerProfileCompletion.Of(Create("Ana", PlayerLevel.Beginner));

        Assert.Equal(PlayerProfileState.Complete, completion.State);
        Assert.Empty(completion.MissingFields);
    }

    [Theory]
    [InlineData("  ", PlayerLevel.Beginner, PlayerProfileField.DisplayName)]
    [InlineData("Ana", null, PlayerProfileField.MainSportLevel)]
    public void Incomplete_profile_names_the_missing_field(string name, PlayerLevel? level, PlayerProfileField missing)
    {
        var completion = PlayerProfileCompletion.Of(Create(name, level));

        Assert.Equal(PlayerProfileState.Incomplete, completion.State);
        Assert.Equal([missing], completion.MissingFields);
    }

    [Theory]
    [InlineData(SportCode.Futevolei, null, PlayerLevel.Advanced)]
    [InlineData(SportCode.BeachTennis, null, null)]
    [InlineData(SportCode.BeachTennis, PlayerLevel.Beginner, PlayerLevel.Beginner)]
    [InlineData(null, PlayerLevel.Beginner, PlayerLevel.Beginner)]
    [InlineData(null, null, PlayerLevel.Advanced)]
    public void Level_stays_only_with_its_sport(SportCode? sport, PlayerLevel? level, PlayerLevel? expected)
    {
        var profile = Create("Ana", PlayerLevel.Advanced);

        profile.Change(null, sport, level, _created.AddHours(1));

        Assert.Equal("Ana", profile.DisplayName);
        Assert.Equal(sport ?? SportCode.Futevolei, profile.MainSportCode);
        Assert.Equal(expected, profile.MainSportLevel);
        Assert.Equal(_created, profile.CreatedAt);
        Assert.Equal(_created.AddHours(1), profile.UpdatedAt);
    }

    private static PlayerProfile Create(string name, PlayerLevel? level) =>
        new(Guid.CreateVersion7(), Guid.CreateVersion7(), name, SportCode.Futevolei, level, _created);
}
