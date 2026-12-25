using Microsoft.EntityFrameworkCore;
using Suna.Domain.Auth;
using Suna.Domain.Players;
using Suna.Domain.Sports;

namespace Suna.Infrastructure.Persistence;

internal sealed class SunaDbContext(DbContextOptions<SunaDbContext> options) : DbContext(options)
{
    public DbSet<Account> Accounts => Set<Account>();

    public DbSet<BetaInvitation> BetaInvitations => Set<BetaInvitation>();

    public DbSet<ExternalIdentity> ExternalIdentities => Set<ExternalIdentity>();

    public DbSet<MagicLink> MagicLinks => Set<MagicLink>();

    public DbSet<PlayerProfile> PlayerProfiles => Set<PlayerProfile>();

    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    public DbSet<Session> Sessions => Set<Session>();

    public DbSet<Sport> Sports => Set<Sport>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(SunaDbContext).Assembly);
}
