using Microsoft.Extensions.Options;

namespace Suna.IntegrationTests;

public sealed class StartupTests
{
    [Theory]
    [InlineData("Database:ConnectionString", "Database__ConnectionString")]
    [InlineData("Auth:GoogleClientId", "Auth__GoogleClientId")]
    [InlineData("Auth:Secret", "Auth__Secret")]
    [InlineData("Auth:WebAppUrl", "Auth__WebAppUrl")]
    [InlineData("Email:FromAddress", "Email__FromAddress")]
    [InlineData("Email:Host", "Email__Host")]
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
