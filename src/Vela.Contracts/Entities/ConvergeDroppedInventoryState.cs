using Convergence.Client;

namespace Vela.Contracts.Entities;

// Mirrors dropped_inventory_state: one row per pile of items on the ground. EntityId is the pile's id,
// which is also the EntityId and OwnerEntityId of the InventoryState row holding its contents.
[ConvergenceEntity("DroppedInventoryState")]
public partial struct ConvergeDroppedInventoryState
{
    [Field(0, MaxLength = 128)] public string Module { get; set; }
    // The player the pile belongs to now; 0 while anyone may take it. A public pile becomes a player's,
    // with all it holds, when they add to it or take part of it.
    [Field(1)] public ulong OwnerEntityId { get; set; }

    public ReadOnlyMemory<byte> EntityId { get; init; }
}
