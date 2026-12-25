using Suna.Application.Auth;
using Suna.Infrastructure.Persistence;

namespace Suna.Infrastructure.Auth;

internal sealed class AuthTransaction(SunaDbContext context) : IAuthTransaction
{
    public async Task<T> RunAsync<T>(Func<Task<T>> work, CancellationToken cancellationToken)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        var result = await work();
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return result;
    }
}
