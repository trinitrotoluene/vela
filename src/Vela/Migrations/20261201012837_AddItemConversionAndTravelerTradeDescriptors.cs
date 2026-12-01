using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Vela.Migrations
{
    /// <inheritdoc />
    public partial class AddItemConversionAndTravelerTradeDescriptors : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "bitcraft_item_conversion_recipe",
                columns: table => new
                {
                    id = table.Column<string>(type: "text", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    string_context = table.Column<string>(type: "text", nullable: false),
                    location_context = table.Column<int>(type: "integer", nullable: false),
                    time_cost = table.Column<long>(type: "bigint", nullable: false),
                    stamina_cost = table.Column<long>(type: "bigint", nullable: false),
                    input_items = table.Column<string>(type: "jsonb", nullable: false),
                    output_item = table.Column<string>(type: "jsonb", nullable: true),
                    required_equipment_id = table.Column<int>(type: "integer", nullable: false),
                    required_equipment_tier = table.Column<int>(type: "integer", nullable: false),
                    allow_use_hands = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_bitcraft_item_conversion_recipe", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "bitcraft_traveler_trade_order",
                columns: table => new
                {
                    id = table.Column<string>(type: "text", nullable: false),
                    traveler = table.Column<string>(type: "text", nullable: false),
                    offer_items = table.Column<string>(type: "jsonb", nullable: false),
                    offer_cargo_ids = table.Column<string>(type: "jsonb", nullable: false),
                    required_items = table.Column<string>(type: "jsonb", nullable: false),
                    required_cargo_ids = table.Column<string>(type: "jsonb", nullable: false),
                    level_requirements = table.Column<string>(type: "jsonb", nullable: false),
                    required_knowledges = table.Column<string>(type: "jsonb", nullable: false),
                    blocking_knowledges = table.Column<string>(type: "jsonb", nullable: false),
                    always_offered = table.Column<bool>(type: "boolean", nullable: false),
                    starting_stock = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_bitcraft_traveler_trade_order", x => x.id);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "bitcraft_item_conversion_recipe");

            migrationBuilder.DropTable(
                name: "bitcraft_traveler_trade_order");
        }
    }
}
