using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Suna.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class CreateSports : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "sports",
                columns: table => new
                {
                    code = table.Column<string>(type: "text", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    position = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_sports", x => x.code);
                });

            migrationBuilder.InsertData(
                table: "sports",
                columns: new[] { "code", "name", "position" },
                values: new object[,]
                {
                    { "beach_tennis", "Beach tennis", 2 },
                    { "beach_volleyball", "Beach volleyball", 3 },
                    { "futevolei", "Futevolei", 1 }
                });

            migrationBuilder.CreateIndex(
                name: "ix_sports_position",
                table: "sports",
                column: "position",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "sports");
        }
    }
}
