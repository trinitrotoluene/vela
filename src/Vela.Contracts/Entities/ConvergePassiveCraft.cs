using Convergence.Client;

namespace Vela.Contracts.Entities;

// Mirrors passive_craft_state: one row per single passive craft at a station (a kiln, a loom). The
// game takes its inputs when it is queued, and gives its owner the output when they collect it.
[ConvergenceEntity("PassiveCraft")]
public partial struct ConvergePassiveCraft
{
    [Field(0, MaxLength = 128)] public string Module { get; set; }
    [Field(1)] public ulong OwnerEntityId { get; set; }
    [Field(2)] public ulong BuildingEntityId { get; set; }
    [Field(3)] public int RecipeId { get; set; }
    // The game's PassiveCraftStatus: 0 queued, 1 processing, 2 complete.
    [Field(4)] public byte Status { get; set; }
    // When it was queued, started processing or completed, by its status.
    [Field(5)] public long TimestampMicros { get; set; }

    public ReadOnlyMemory<byte> EntityId { get; init; }
}
