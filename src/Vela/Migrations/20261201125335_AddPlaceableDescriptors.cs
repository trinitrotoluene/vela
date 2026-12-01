using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Vela.Migrations
{
    /// <inheritdoc />
    public partial class AddPlaceableDescriptors : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "bitcraft_placeable_desc",
                columns: table => new
                {
                    id = table.Column<string>(type: "text", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    tag = table.Column<string>(type: "text", nullable: false),
                    tier = table.Column<int>(type: "integer", nullable: false),
                    description = table.Column<string>(type: "text", nullable: false),
                    rarity = table.Column<string>(type: "text", nullable: false),
                    model_asset_name = table.Column<string>(type: "text", nullable: false),
                    icon_asset_name = table.Column<string>(type: "text", nullable: false),
                    max_health = table.Column<int>(type: "integer", nullable: false),
                    visible_to_others = table.Column<bool>(type: "boolean", nullable: false),
                    spawns_on_land = table.Column<bool>(type: "boolean", nullable: false),
                    land_elevation_min = table.Column<int>(type: "integer", nullable: false),
                    land_elevation_max = table.Column<int>(type: "integer", nullable: false),
                    spawns_in_water = table.Column<bool>(type: "boolean", nullable: false),
                    water_depth_min = table.Column<int>(type: "integer", nullable: false),
                    water_depth_max = table.Column<int>(type: "integer", nullable: false),
                    enemy_params_id = table.Column<string>(type: "jsonb", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_bitcraft_placeable_desc", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "bitcraft_placeable_growth_desc",
                columns: table => new
                {
                    id = table.Column<string>(type: "text", nullable: false),
                    placeable_id = table.Column<int>(type: "integer", nullable: false),
                    time = table.Column<string>(type: "jsonb", nullable: false),
                    outcomes = table.Column<string>(type: "jsonb", nullable: false),
                    show_time_left = table.Column<bool>(type: "boolean", nullable: false),
                    outcomes_v2 = table.Column<string>(type: "jsonb", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_bitcraft_placeable_growth_desc", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "bitcraft_placeable_interaction_desc",
                columns: table => new
                {
                    id = table.Column<string>(type: "text", nullable: false),
                    verb_phrase = table.Column<string>(type: "text", nullable: false),
                    placeable_id = table.Column<int>(type: "integer", nullable: false),
                    required_knowledges = table.Column<string>(type: "jsonb", nullable: false),
                    blocking_knowledges = table.Column<string>(type: "jsonb", nullable: false),
                    consumed_item_stacks = table.Column<string>(type: "jsonb", nullable: false),
                    output_item_stacks = table.Column<string>(type: "jsonb", nullable: false),
                    tool_requirements = table.Column<string>(type: "jsonb", nullable: false),
                    level_requirements = table.Column<string>(type: "jsonb", nullable: false),
                    experience_per_progress = table.Column<string>(type: "jsonb", nullable: false),
                    time_requirement = table.Column<float>(type: "real", nullable: false),
                    stamina_requirement = table.Column<float>(type: "real", nullable: false),
                    tool_durability_lost = table.Column<int>(type: "integer", nullable: false),
                    range = table.Column<int>(type: "integer", nullable: false),
                    allow_use_hands = table.Column<bool>(type: "boolean", nullable: false),
                    power_multiplier = table.Column<float>(type: "real", nullable: false),
                    recipe_performance_id = table.Column<int>(type: "integer", nullable: false),
                    on_destroy_spawned_placeable_id = table.Column<int>(type: "integer", nullable: false),
                    on_destroy_spawned_placeable_chance = table.Column<float>(type: "real", nullable: false),
                    on_destroy_outcomes = table.Column<string>(type: "jsonb", nullable: true),
                    self_buffs = table.Column<string>(type: "jsonb", nullable: true),
                    tool_mesh_index = table.Column<int>(type: "integer", nullable: false),
                    on_destroy_yield = table.Column<string>(type: "jsonb", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_bitcraft_placeable_interaction_desc", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "bitcraft_placeable_placement_desc",
                columns: table => new
                {
                    id = table.Column<string>(type: "text", nullable: false),
                    placed_placeable_id = table.Column<int>(type: "integer", nullable: false),
                    input_item = table.Column<string>(type: "jsonb", nullable: false),
                    required_time = table.Column<float>(type: "real", nullable: false),
                    level_requirements = table.Column<string>(type: "jsonb", nullable: false),
                    tool_requirements = table.Column<string>(type: "jsonb", nullable: false),
                    required_knowledges = table.Column<string>(type: "jsonb", nullable: false),
                    blocking_knowledges = table.Column<string>(type: "jsonb", nullable: false),
                    required_biomes = table.Column<string>(type: "jsonb", nullable: false),
                    place_on_land = table.Column<bool>(type: "boolean", nullable: false),
                    land_elevation_min = table.Column<int>(type: "integer", nullable: false),
                    land_elevation_max = table.Column<int>(type: "integer", nullable: false),
                    place_on_water = table.Column<bool>(type: "boolean", nullable: false),
                    water_depth_min = table.Column<int>(type: "integer", nullable: false),
                    water_depth_max = table.Column<int>(type: "integer", nullable: false),
                    required_paving_tier = table.Column<int>(type: "integer", nullable: false),
                    required_interior_tier = table.Column<int>(type: "integer", nullable: false),
                    required_claim_tier = table.Column<int>(type: "integer", nullable: false),
                    min_distance_to_player_claims = table.Column<int>(type: "integer", nullable: false),
                    min_distance_to_group = table.Column<int>(type: "integer", nullable: false),
                    min_distance_to_other_placeables = table.Column<int>(type: "integer", nullable: false),
                    min_distance_to_existing_footprints = table.Column<int>(type: "integer", nullable: false),
                    max_distance_to_buildings = table.Column<int>(type: "integer", nullable: false),
                    buildings = table.Column<string>(type: "jsonb", nullable: false),
                    recipe_performance_id = table.Column<int>(type: "integer", nullable: false),
                    self_buffs = table.Column<string>(type: "jsonb", nullable: true),
                    acceptable_pavements = table.Column<string>(type: "jsonb", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_bitcraft_placeable_placement_desc", x => x.id);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "bitcraft_placeable_desc");

            migrationBuilder.DropTable(
                name: "bitcraft_placeable_growth_desc");

            migrationBuilder.DropTable(
                name: "bitcraft_placeable_interaction_desc");

            migrationBuilder.DropTable(
                name: "bitcraft_placeable_placement_desc");
        }
    }
}
