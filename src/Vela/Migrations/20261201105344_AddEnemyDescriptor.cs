using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Vela.Migrations
{
    /// <inheritdoc />
    public partial class AddEnemyDescriptor : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "bitcraft_enemy_desc",
                columns: table => new
                {
                    id = table.Column<string>(type: "text", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    pathfinding_id = table.Column<int>(type: "integer", nullable: false),
                    targeting_matrix_id = table.Column<int>(type: "integer", nullable: false),
                    combat_actions_ids = table.Column<string>(type: "jsonb", nullable: false),
                    description = table.Column<string>(type: "text", nullable: false),
                    min_speed = table.Column<int>(type: "integer", nullable: false),
                    max_speed = table.Column<int>(type: "integer", nullable: false),
                    radius = table.Column<float>(type: "real", nullable: false),
                    awareness_destination_threshold = table.Column<float>(type: "real", nullable: false),
                    min_awareness_tick_sec = table.Column<float>(type: "real", nullable: false),
                    max_awareness_tick_sec = table.Column<float>(type: "real", nullable: false),
                    max_health = table.Column<int>(type: "integer", nullable: false),
                    ignore_damage = table.Column<bool>(type: "boolean", nullable: false),
                    health_regen_quantity = table.Column<float>(type: "real", nullable: false),
                    armor = table.Column<int>(type: "integer", nullable: false),
                    accuracy = table.Column<int>(type: "integer", nullable: false),
                    evasion = table.Column<int>(type: "integer", nullable: false),
                    strength = table.Column<int>(type: "integer", nullable: false),
                    min_damage = table.Column<int>(type: "integer", nullable: false),
                    max_damage = table.Column<int>(type: "integer", nullable: false),
                    cooldown_multiplier = table.Column<float>(type: "real", nullable: false),
                    daytime_detect_range = table.Column<int>(type: "integer", nullable: false),
                    daytime_aggro_range = table.Column<int>(type: "integer", nullable: false),
                    daytime_deaggro_range = table.Column<int>(type: "integer", nullable: false),
                    nighttime_detect_range = table.Column<int>(type: "integer", nullable: false),
                    nighttime_aggro_range = table.Column<int>(type: "integer", nullable: false),
                    nighttime_deaggro_range = table.Column<int>(type: "integer", nullable: false),
                    evade_range = table.Column<int>(type: "integer", nullable: false),
                    deaggro_health_threshold = table.Column<float>(type: "real", nullable: false),
                    attack_level = table.Column<int>(type: "integer", nullable: false),
                    defense_level = table.Column<int>(type: "integer", nullable: false),
                    prefab_address = table.Column<string>(type: "text", nullable: false),
                    icon_address = table.Column<string>(type: "text", nullable: false),
                    extracted_item_stacks = table.Column<string>(type: "jsonb", nullable: false),
                    experience_per_damage_dealt = table.Column<string>(type: "jsonb", nullable: false),
                    tier = table.Column<int>(type: "integer", nullable: false),
                    tag = table.Column<string>(type: "text", nullable: false),
                    rarity = table.Column<string>(type: "text", nullable: false),
                    huntable = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_bitcraft_enemy_desc", x => x.id);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "bitcraft_enemy_desc");
        }
    }
}
