using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Suna.IntegrationTests;

internal static class RowLock
{
    /// <summary>
    /// Starts the requests while the test holds a row, and frees it only when every request waits for a lock.
    /// Without that, requests in the same process rarely meet in the database. The SQL can also change the row.
    /// </summary>
    public static async Task<HttpResponseMessage[]> MeetAsync(
        ApiFactory factory,
        string lockSql,
        params Func<Task<HttpResponseMessage>>[] requests)
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var database = factory.Services.GetRequiredService<NpgsqlDataSource>();
        await using var connection = await database.OpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        await using var hold = new NpgsqlCommand(lockSql, connection, transaction);
        Assert.NotNull(await hold.ExecuteScalarAsync(cancellationToken));

        var responses = Task.WhenAll(requests.Select(request => request()));
        await WaitForLocksAsync(database, requests.Length, cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return await responses;
    }

    private static async Task WaitForLocksAsync(NpgsqlDataSource database, long expected, CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT count(*) FROM pg_stat_activity
            WHERE datname = current_database() AND wait_event_type = 'Lock'
            """;

        for (var attempt = 0; attempt < 200; attempt++)
        {
            await using var command = database.CreateCommand(sql);

            if ((long)(await command.ExecuteScalarAsync(cancellationToken))! == expected)
            {
                return;
            }

            await Task.Delay(50, cancellationToken);
        }

        Assert.Fail("The requests did not wait for the row.");
    }
}
