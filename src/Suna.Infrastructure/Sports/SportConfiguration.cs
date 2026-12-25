using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Suna.Domain.Sports;
using Suna.Infrastructure.Persistence;

namespace Suna.Infrastructure.Sports;

internal sealed class SportConfiguration : IEntityTypeConfiguration<Sport>
{
    public void Configure(EntityTypeBuilder<Sport> builder)
    {
        builder.HasKey(sport => sport.Code);
        builder.Property(sport => sport.Code).HasConversion<SnakeCaseEnumConverter<SportCode>>();
        builder.HasIndex(sport => sport.Position).IsUnique();
        builder.HasData(
            new Sport(SportCode.Futevolei, "Futevolei", 1),
            new Sport(SportCode.BeachTennis, "Beach tennis", 2),
            new Sport(SportCode.BeachVolleyball, "Beach volleyball", 3));
    }
}
