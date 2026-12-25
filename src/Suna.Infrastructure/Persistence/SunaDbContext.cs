using Microsoft.EntityFrameworkCore;
using Suna.Domain.Sports;

namespace Suna.Infrastructure.Persistence;

internal sealed class SunaDbContext(DbContextOptions<SunaDbContext> options) : DbContext(options)
{
    public DbSet<Sport> Sports => Set<Sport>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(SunaDbContext).Assembly);
}
