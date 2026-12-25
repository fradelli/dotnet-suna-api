using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Suna.Domain.Auth;
using Suna.Infrastructure.Persistence;

namespace Suna.Infrastructure.Auth;

internal sealed class AccountConfiguration : IEntityTypeConfiguration<Account>
{
    public void Configure(EntityTypeBuilder<Account> builder)
    {
        builder.HasIndex(account => account.Email).IsUnique();
        builder.Property(account => account.Id).ValueGeneratedNever();
        builder.Property(account => account.Status).HasConversion<SnakeCaseEnumConverter<AccountStatus>>();
    }
}

internal sealed class BetaInvitationConfiguration : IEntityTypeConfiguration<BetaInvitation>
{
    public void Configure(EntityTypeBuilder<BetaInvitation> builder)
    {
        builder.HasIndex(invitation => invitation.Email).IsUnique();
        builder.Property(invitation => invitation.Id).ValueGeneratedNever();
    }
}

internal sealed class ExternalIdentityConfiguration : IEntityTypeConfiguration<ExternalIdentity>
{
    public void Configure(EntityTypeBuilder<ExternalIdentity> builder)
    {
        // One account for each identity, and one identity of each provider for each account.
        builder.HasIndex(identity => new { identity.Provider, identity.Subject }).IsUnique();
        builder.HasIndex(identity => new { identity.AccountId, identity.Provider }).IsUnique();
        builder.HasOne<Account>().WithMany().HasForeignKey(identity => identity.AccountId);
        builder.Property(identity => identity.Id).ValueGeneratedNever();
        builder.Property(identity => identity.Provider).HasConversion<SnakeCaseEnumConverter<IdentityProvider>>();
    }
}

internal sealed class MagicLinkConfiguration : IEntityTypeConfiguration<MagicLink>
{
    public void Configure(EntityTypeBuilder<MagicLink> builder)
    {
        builder.HasIndex(link => link.Email);
        builder.HasIndex(link => link.TokenHash).IsUnique();
        builder.Property(link => link.Id).ValueGeneratedNever();
    }
}

internal sealed class SessionConfiguration : IEntityTypeConfiguration<Session>
{
    public void Configure(EntityTypeBuilder<Session> builder)
    {
        builder.HasOne<Account>().WithMany().HasForeignKey(session => session.AccountId);
        builder.Property(session => session.Id).ValueGeneratedNever();
        builder.Property(session => session.Source).HasConversion<SnakeCaseEnumConverter<SessionSource>>();
    }
}

internal sealed class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.HasIndex(token => token.TokenHash).IsUnique();
        builder.HasOne<Session>().WithMany().HasForeignKey(token => token.SessionId);
        builder.Property(token => token.Id).ValueGeneratedNever();
    }
}
