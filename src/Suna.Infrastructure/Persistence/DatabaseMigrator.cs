using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Suna.Infrastructure.Persistence;

/// <summary>Brings a database to the current schema. A deploy step runs it; the API never does at startup.</summary>
public static class DatabaseMigrator
{
    public const string Command = "migrate";

    public static async Task MigrateAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<SunaDbContext>().Database.MigrateAsync(cancellationToken);
    }
}
