using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Suna.Domain.Sports;

namespace Suna.Infrastructure.Sports;

internal sealed class SportConfiguration : IEntityTypeConfiguration<Sport>
{
    public void Configure(EntityTypeBuilder<Sport> builder)
    {
        builder.HasKey(sport => sport.Code);
        builder.Property(sport => sport.Code).HasConversion(code => ToText(code), text => FromText(text));
        builder.HasIndex(sport => sport.Position).IsUnique();
        builder.HasData(
            new Sport(SportCode.Futevolei, "Futevolei", 1),
            new Sport(SportCode.BeachTennis, "Beach tennis", 2),
            new Sport(SportCode.BeachVolleyball, "Beach volleyball", 3));
    }

    private static string ToText(SportCode code) => JsonNamingPolicy.SnakeCaseLower.ConvertName(code.ToString());

    private static SportCode FromText(string text) => Enum.GetValues<SportCode>().Single(code => ToText(code) == text);
}
