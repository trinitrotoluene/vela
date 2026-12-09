using Convergence.Client;

namespace Vela.Contracts.Entities;

// Mirrors progressive_action_state: one row per craft at a crafting station, public or not. The game
// takes a craft's inputs when it starts, and gives its owner the output when they collect it.
// Fields 4 and 5 were added later: ConvergeDB appends new fields, so they stay after the others.
[ConvergenceEntity("ProgressiveAction")]
public partial struct ConvergeProgressiveAction
{
    [Field(0, MaxLength = 128)] public string Module { get; set; }
    [Field(1)] public int RecipeId { get; set; }
    [Field(2)] public int CraftCount { get; set; }
    [Field(3)] public int Progress { get; set; }
    [Field(4)] public ulong OwnerEntityId { get; set; }
    [Field(5)] public ulong BuildingEntityId { get; set; }

    public ReadOnlyMemory<byte> EntityId { get; init; }
}
