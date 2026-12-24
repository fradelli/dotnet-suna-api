using Microsoft.Extensions.Options;

namespace Suna.IntegrationTests;

public sealed class StartupTests
{
    [Theory]
    [InlineData("Database:ConnectionString", "Database__ConnectionString")]
    [InlineData("Cors:AllowedOrigins:0", "Cors__AllowedOrigins__0")]
    public void Missing_variable_stops_the_startup_and_is_named(string key, string variable)
    {
        using var factory = new ApiFactory();
        factory.Settings.Remove(key);

        var exception = Assert.Throws<OptionsValidationException>(factory.CreateClient);

        Assert.Contains(variable, exception.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("top-secret", exception.Message, StringComparison.Ordinal);
    }
}
