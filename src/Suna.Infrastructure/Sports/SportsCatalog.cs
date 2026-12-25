using Microsoft.EntityFrameworkCore;
using Suna.Application.Sports;
using Suna.Domain.Sports;
using Suna.Infrastructure.Persistence;

namespace Suna.Infrastructure.Sports;

internal sealed class SportsCatalog(SunaDbContext context) : ISportsCatalog
{
    public async Task<IReadOnlyList<Sport>> ListAsync(CancellationToken cancellationToken) =>
        await context.Sports.AsNoTracking().OrderBy(sport => sport.Position).ToListAsync(cancellationToken);
}
