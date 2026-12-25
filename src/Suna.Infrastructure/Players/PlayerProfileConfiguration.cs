using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Suna.Domain.Auth;
using Suna.Domain.Players;
using Suna.Domain.Sports;
using Suna.Infrastructure.Persistence;

namespace Suna.Infrastructure.Players;

internal sealed class PlayerProfileConfiguration : IEntityTypeConfiguration<PlayerProfile>
{
    public void Configure(EntityTypeBuilder<PlayerProfile> builder)
    {
        builder.HasIndex(profile => profile.AccountId).IsUnique();
        builder.HasOne<Account>().WithMany().HasForeignKey(profile => profile.AccountId);
        builder.HasOne<Sport>()
            .WithMany()
            .HasForeignKey(profile => profile.MainSportCode)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Property(profile => profile.Id).ValueGeneratedNever();
        builder.Property(profile => profile.MainSportCode).HasConversion<SnakeCaseEnumConverter<SportCode>>();
        builder.Property(profile => profile.MainSportLevel).HasConversion<SnakeCaseEnumConverter<PlayerLevel>>();
    }
}
