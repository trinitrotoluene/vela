using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Vela.Migrations
{
    /// <inheritdoc />
    public partial class AddConstructionRecipesAndClaimTechDetails : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "cannot_be_researched",
                table: "bitcraft_claim_tech_desc",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "input",
                table: "bitcraft_claim_tech_desc",
                type: "jsonb",
                nullable: false,
                defaultValue: "[]");

            migrationBuilder.AddColumn<bool>(
                name: "not_shown_in_ui",
                table: "bitcraft_claim_tech_desc",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "requirements",
                table: "bitcraft_claim_tech_desc",
                type: "jsonb",
                nullable: false,
                defaultValue: "[]");

            migrationBuilder.AddColumn<string>(
                name: "unlocks_techs",
                table: "bitcraft_claim_tech_desc",
                type: "jsonb",
                nullable: false,
                defaultValue: "[]");

            migrationBuilder.CreateTable(
                name: "bitcraft_construction_recipe_desc",
                columns: table => new
                {
                    id = table.Column<string>(type: "text", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    building_description_id = table.Column<int>(type: "integer", nullable: false),
                    time_requirement = table.Column<float>(type: "real", nullable: false),
                    stamina_requirement = table.Column<float>(type: "real", nullable: false),
                    actions_required = table.Column<int>(type: "integer", nullable: false),
                    instantly_built = table.Column<bool>(type: "boolean", nullable: false),
                    level_requirements = table.Column<string>(type: "jsonb", nullable: false),
                    tool_requirements = table.Column<string>(type: "jsonb", nullable: false),
                    consumed_item_stacks = table.Column<string>(type: "jsonb", nullable: false),
                    consumed_cargo_stacks = table.Column<string>(type: "jsonb", nullable: false),
                    consumed_building = table.Column<int>(type: "integer", nullable: false),
                    required_knowledges = table.Column<string>(type: "jsonb", nullable: false),
                    required_claim_tech_ids = table.Column<string>(type: "jsonb", nullable: false),
                    experience_per_progress = table.Column<string>(type: "jsonb", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_bitcraft_construction_recipe_desc", x => x.id);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "bitcraft_construction_recipe_desc");

            migrationBuilder.DropColumn(
                name: "cannot_be_researched",
                table: "bitcraft_claim_tech_desc");

            migrationBuilder.DropColumn(
                name: "input",
                table: "bitcraft_claim_tech_desc");

            migrationBuilder.DropColumn(
                name: "not_shown_in_ui",
                table: "bitcraft_claim_tech_desc");

            migrationBuilder.DropColumn(
                name: "requirements",
                table: "bitcraft_claim_tech_desc");

            migrationBuilder.DropColumn(
                name: "unlocks_techs",
                table: "bitcraft_claim_tech_desc");
        }
    }
}
