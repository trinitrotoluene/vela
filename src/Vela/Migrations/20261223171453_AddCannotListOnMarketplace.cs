using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Vela.Migrations
{
    /// <inheritdoc />
    public partial class AddCannotListOnMarketplace : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "cannot_list_on_marketplace",
                table: "bitcraft_item",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "cannot_list_on_marketplace",
                table: "bitcraft_cargo_item",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "cannot_list_on_marketplace",
                table: "bitcraft_item");

            migrationBuilder.DropColumn(
                name: "cannot_list_on_marketplace",
                table: "bitcraft_cargo_item");
        }
    }
}
