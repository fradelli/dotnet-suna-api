namespace Suna.Domain.Sports;

/// <summary>A sport of the catalog. <c>Position</c> gives its order, from 1.</summary>
public sealed record Sport(SportCode Code, string Name, int Position);
