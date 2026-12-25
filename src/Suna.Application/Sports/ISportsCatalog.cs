using Suna.Domain.Sports;

namespace Suna.Application.Sports;

public interface ISportsCatalog
{
    /// <summary>Returns every sport in the order of the catalog.</summary>
    Task<IReadOnlyList<Sport>> ListAsync(CancellationToken cancellationToken);
}
