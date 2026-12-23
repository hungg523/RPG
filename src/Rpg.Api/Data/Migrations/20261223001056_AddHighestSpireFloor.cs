using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Rpg.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddHighestSpireFloor : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "HighestSpireFloor",
                table: "characters",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_characters_HighestSpireFloor_Level",
                table: "characters",
                columns: new[] { "HighestSpireFloor", "Level" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_characters_HighestSpireFloor_Level",
                table: "characters");

            migrationBuilder.DropColumn(
                name: "HighestSpireFloor",
                table: "characters");
        }
    }
}
