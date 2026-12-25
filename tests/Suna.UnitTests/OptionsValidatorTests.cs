using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Suna.Api.Cors;
using Suna.Infrastructure.Auth;
using Suna.Infrastructure.Email;
using Suna.Infrastructure.Persistence;

namespace Suna.UnitTests;

public sealed class OptionsValidatorTests
{
    private const string GoogleClientId = "suna.apps.googleusercontent.com";

    [Theory]
    [InlineData("")]
    [InlineData("Host=db;Password=top-secret")]
    [InlineData("top-secret")]
    public void Database_failure_names_the_variable_and_hides_the_value(string connectionString)
    {
        var result = new DatabaseOptionsValidator()
            .Validate(null, new DatabaseOptions { ConnectionString = connectionString });

        Assert.True(result.Failed);
        Assert.Contains("Database__ConnectionString", result.FailureMessage, StringComparison.Ordinal);
        Assert.DoesNotContain("top-secret", result.FailureMessage, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("Development", "http://localhost:3001", true)]
    [InlineData("Staging", "http://localhost:3001", false)]
    [InlineData("Staging", "http://app.example.com", false)]
    [InlineData("Production", "https://app.example.com", true)]
    [InlineData("Production", "https://app.example.com/", false)]
    [InlineData("Production", "*", false)]
    public void Cors_origin_must_fit_the_environment(string environment, string origin, bool valid)
    {
        var result = Validate(environment, new CorsOptions { AllowedOrigins = [origin] });

        Assert.Equal(valid, result);
    }

    [Theory]
    [InlineData("Staging", "suna-web", "team", true)]
    [InlineData("Staging", "suna-web", "", false)]
    [InlineData("Production", "suna-web", "team", false)]
    public void Vercel_preview_needs_both_slugs_and_no_production(
        string environment,
        string project,
        string team,
        bool valid)
    {
        var result = Validate(environment, new CorsOptions
        {
            AllowedOrigins = ["https://app.example.com"],
            VercelPreview = new VercelPreviewOptions { ProjectSlug = project, TeamSlug = team },
        });

        Assert.Equal(valid, result);
    }

    [Theory]
    [InlineData("Development", "http://localhost:3001", false, true)]
    [InlineData("Development", "http://localhost:3001", true, false)]
    [InlineData("Staging", "https://app.example.com", true, true)]
    [InlineData("Production", "http://app.example.com", false, false)]
    [InlineData("Production", "https://app.example.com/", false, false)]
    public void Web_app_and_cookie_must_fit_the_environment(
        string environment,
        string webAppUrl,
        bool crossSiteCookie,
        bool valid)
    {
        var result = new AuthOptionsValidator(new StubEnvironment { EnvironmentName = environment }).Validate(
            null,
            new AuthOptions
            {
                CrossSiteCookie = crossSiteCookie,
                GoogleClientId = GoogleClientId,
                Secret = new string('s', 32),
                WebAppUrl = webAppUrl,
            });

        Assert.Equal(valid, result.Succeeded);
    }

    [Theory]
    [InlineData("Development", "", true)]
    [InlineData("Staging", "", false)]
    [InlineData("Production", GoogleClientId, true)]
    [InlineData("Production", "top-secret", false)]
    [InlineData("Development", "top-secret", false)]
    public void Google_client_id_is_optional_only_in_development(string environment, string clientId, bool valid)
    {
        var result = new AuthOptionsValidator(new StubEnvironment { EnvironmentName = environment }).Validate(
            null,
            new AuthOptions
            {
                GoogleClientId = clientId,
                Secret = new string('s', 32),
                WebAppUrl = "https://app.example.com",
            });

        Assert.Equal(valid, result.Succeeded);
        Assert.DoesNotContain("top-secret", result.FailureMessage ?? string.Empty, StringComparison.Ordinal);
    }

    [Fact]
    public void Short_secret_is_refused_and_hidden()
    {
        var result = new AuthOptionsValidator(new StubEnvironment { EnvironmentName = "Production" })
            .Validate(null, new AuthOptions { Secret = "top-secret", WebAppUrl = "https://app.example.com" });

        Assert.Contains("Auth__Secret", result.FailureMessage, StringComparison.Ordinal);
        Assert.DoesNotContain("top-secret", result.FailureMessage, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("smtp.example.com", 587, "user", "password", "a@example.com", true)]
    [InlineData("smtp.example.com", 587, "", "", "a@example.com", true)]
    [InlineData("smtp.example.com", 587, "user", "", "a@example.com", false)]
    [InlineData("smtp.example.com", 0, "", "", "a@example.com", false)]
    [InlineData("", 587, "", "", "a@example.com", false)]
    [InlineData("smtp.example.com", 587, "", "", "", false)]
    public void Email_needs_a_server_a_sender_and_complete_credentials(
        string host,
        int port,
        string user,
        string password,
        string from,
        bool valid)
    {
        var result = new EmailOptionsValidator().Validate(
            null,
            new EmailOptions { Host = host, Port = port, User = user, Password = password, FromAddress = from });

        Assert.Equal(valid, result.Succeeded);
    }

    private static bool Validate(string environment, CorsOptions options) =>
        new CorsOptionsValidator(new StubEnvironment { EnvironmentName = environment })
            .Validate(null, options)
            .Succeeded;

    private sealed class StubEnvironment : IHostEnvironment
    {
        public required string EnvironmentName { get; set; }

        public string ApplicationName { get; set; } = "Suna.Api";

        public string ContentRootPath { get; set; } = string.Empty;

        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
