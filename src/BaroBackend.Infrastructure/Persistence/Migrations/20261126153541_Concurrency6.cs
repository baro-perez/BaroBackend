using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BaroBackend.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Concurrency6 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_player_hero_level_is_positive",
                table: "player_heroes");

            migrationBuilder.AddCheckConstraint(
                name: "ck_player_hero_level_is_positive",
                table: "player_heroes",
                sql: "level >= 1");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_player_hero_level_is_positive",
                table: "player_heroes");

            migrationBuilder.AddCheckConstraint(
                name: "ck_player_hero_level_is_positive",
                table: "player_heroes",
                sql: "level >= 0");
        }
    }
}
