using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Vela.Migrations
{
    /// <inheritdoc />
    public partial class AddRecipeSkills : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "allow_use_hands",
                table: "bitcraft_recipe",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "experience_per_progress",
                table: "bitcraft_recipe",
                type: "jsonb",
                nullable: false,
                defaultValue: "[]");

            migrationBuilder.AddColumn<string>(
                name: "experience_per_progress",
                table: "bitcraft_extraction_recipe",
                type: "jsonb",
                nullable: false,
                defaultValue: "[]");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "allow_use_hands",
                table: "bitcraft_recipe");

            migrationBuilder.DropColumn(
                name: "experience_per_progress",
                table: "bitcraft_recipe");

            migrationBuilder.DropColumn(
                name: "experience_per_progress",
                table: "bitcraft_extraction_recipe");
        }
    }
}
