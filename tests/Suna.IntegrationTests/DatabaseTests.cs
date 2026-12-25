using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Suna.Infrastructure.Persistence;

namespace Suna.IntegrationTests;

public sealed class DatabaseTests(PostgresFixture postgres)
{
    [Fact]
    public async Task Starting_the_api_applies_no_migration()
    {
        await using var factory = await postgres.CreateApiOnEmptyDatabaseAsync();
        using var client = factory.CreateClient();
        using var ready = await client.GetAsync("/health/ready", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, ready.StatusCode);
        Assert.Equal(0L, await CountTablesAsync(factory));
    }

    [Fact]
    public async Task Migrations_build_the_current_model_and_can_run_again()
    {
        await using var factory = await postgres.CreateApiAsync();
        await DatabaseMigrator.MigrateAsync(factory.Services, TestContext.Current.CancellationToken);
        await using var scope = factory.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<SunaDbContext>().Database;

        Assert.False(database.HasPendingModelChanges());
        Assert.Empty(await database.GetPendingMigrationsAsync(TestContext.Current.CancellationToken));
    }

    private static async Task<object?> CountTablesAsync(ApiFactory factory)
    {
        await using var command = factory.Services.GetRequiredService<NpgsqlDataSource>()
            .CreateCommand("SELECT count(*) FROM information_schema.tables WHERE table_schema = 'public'");

        return await command.ExecuteScalarAsync(TestContext.Current.CancellationToken);
    }
}
