namespace Suna.Application.Health;

/// <summary>Tells whether a dependency that every request needs is reachable.</summary>
public interface IReadinessProbe
{
    Task<bool> IsReadyAsync(CancellationToken cancellationToken);
}
