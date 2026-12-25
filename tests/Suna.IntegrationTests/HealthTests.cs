using System.Net;
using Testcontainers.PostgreSql;

namespace Suna.IntegrationTests;

public sealed class HealthTests : IAsyncLifetime
{
    private readonly PostgreSqlContainer _database = new PostgreSqlBuilder("postgres:18-bookworm").Build();

    public async ValueTask InitializeAsync() => await _database.StartAsync(TestContext.Current.CancellationToken);

    public async ValueTask DisposeAsync() => await _database.DisposeAsync();

    [Fact]
    public async Task Readiness_follows_the_database_and_liveness_does_not()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var factory = new ApiFactory();
        factory.Settings["Database:ConnectionString"] = _database.GetConnectionString();
        using var client = factory.CreateClient();

        using var ready = await client.GetAsync("/health/ready", cancellationToken);
        Assert.Equal(HttpStatusCode.OK, ready.StatusCode);
        Assert.Equal("""{"status":"ok"}""", await ready.Content.ReadAsStringAsync(cancellationToken));

        await _database.StopAsync(cancellationToken);

        using var unavailable = await client.GetAsync("/health/ready", cancellationToken);
        await ErrorTests.AssertProblem(unavailable, HttpStatusCode.ServiceUnavailable, "service_unavailable");

        using var live = await client.GetAsync("/health/live", cancellationToken);
        Assert.Equal(HttpStatusCode.OK, live.StatusCode);
    }
}
