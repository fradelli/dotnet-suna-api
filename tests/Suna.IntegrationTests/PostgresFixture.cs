using Npgsql;
using Suna.Infrastructure.Persistence;
using Testcontainers.PostgreSql;

[assembly: AssemblyFixture(typeof(Suna.IntegrationTests.PostgresFixture))]

namespace Suna.IntegrationTests;

/// <summary>One disposable PostgreSQL for all the tests, where each test creates its own database.</summary>
public sealed class PostgresFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _server = new PostgreSqlBuilder("postgres:18-bookworm").Build();

    public async ValueTask InitializeAsync() => await _server.StartAsync(TestContext.Current.CancellationToken);

    public async ValueTask DisposeAsync() => await _server.DisposeAsync();

    /// <summary>Returns the API on an empty database.</summary>
    public async Task<ApiFactory> CreateApiOnEmptyDatabaseAsync()
    {
        var name = $"test_{Guid.NewGuid():N}";
        await using var server = NpgsqlDataSource.Create(_server.GetConnectionString());
        await using var create = server.CreateCommand($"CREATE DATABASE {name}");
        await create.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);

        var factory = new ApiFactory();
        factory.Settings["Database:ConnectionString"] =
            new NpgsqlConnectionStringBuilder(_server.GetConnectionString()) { Database = name }.ConnectionString;

        return factory;
    }

    /// <summary>Returns the API on a database that has every migration.</summary>
    public async Task<ApiFactory> CreateApiAsync(params (string Key, string Value)[] settings)
    {
        var factory = await CreateApiOnEmptyDatabaseAsync();

        foreach (var (key, value) in settings)
        {
            factory.Settings[key] = value;
        }

        await DatabaseMigrator.MigrateAsync(factory.Services, TestContext.Current.CancellationToken);

        return factory;
    }
}
