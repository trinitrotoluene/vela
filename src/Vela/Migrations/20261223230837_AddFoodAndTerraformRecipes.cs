using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Vela.Migrations
{
    /// <inheritdoc />
    public partial class AddFoodAndTerraformRecipes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "bitcraft_food_desc",
                columns: table => new
                {
                    id = table.Column<string>(type: "text", nullable: false),
                    hp = table.Column<float>(type: "real", nullable: false),
                    up_to_hp = table.Column<float>(type: "real", nullable: false),
                    stamina = table.Column<float>(type: "real", nullable: false),
                    up_to_stamina = table.Column<float>(type: "real", nullable: false),
                    hunger = table.Column<float>(type: "real", nullable: false),
                    teleportation_energy = table.Column<float>(type: "real", nullable: false),
                    consumable_while_in_combat = table.Column<bool>(type: "boolean", nullable: false),
                    auto_consume = table.Column<bool>(type: "boolean", nullable: false),
                    buffs = table.Column<string>(type: "jsonb", nullable: false),
                    output_item_stacks = table.Column<string>(type: "jsonb", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_bitcraft_food_desc", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "bitcraft_terraform_recipe_desc",
                columns: table => new
                {
                    id = table.Column<string>(type: "text", nullable: false),
                    actions_count = table.Column<int>(type: "integer", nullable: false),
                    tool_requirement = table.Column<string>(type: "jsonb", nullable: true),
                    stamina_per_action = table.Column<float>(type: "real", nullable: false),
                    time_per_action = table.Column<float>(type: "real", nullable: false),
                    output_item_stacks = table.Column<string>(type: "jsonb", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_bitcraft_terraform_recipe_desc", x => x.id);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "bitcraft_food_desc");

            migrationBuilder.DropTable(
                name: "bitcraft_terraform_recipe_desc");
        }
    }
}
