using Microsoft.Extensions.Logging;
using Npgsql;
using Suna.Application.Health;

namespace Suna.Infrastructure.Persistence;

internal sealed partial class DatabaseReadinessProbe(
    NpgsqlDataSource dataSource,
    ILogger<DatabaseReadinessProbe> logger) : IReadinessProbe
{
    private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(2);

    public async Task<bool> IsReadyAsync(CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(_timeout);

        try
        {
            await using var command = dataSource.CreateCommand("SELECT 1");
            await command.ExecuteScalarAsync(timeout.Token);

            return true;
        }
        catch (NpgsqlException exception)
        {
            LogUnavailable(exception.GetType().Name);

            return false;
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            LogUnavailable("Timeout");

            return false;
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Database is not ready: {Reason}")]
    private partial void LogUnavailable(string reason);
}
