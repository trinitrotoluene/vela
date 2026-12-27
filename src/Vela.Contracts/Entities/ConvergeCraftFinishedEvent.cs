using Convergence.Client;

namespace Vela.Contracts.Entities;

// A craft reached its full progress. Its ProgressiveAction stays until its owner collects it.
//
// Event-only kind: every write targets a single per-module entity, so consume it via
// SubscribeEventsAsync (assert events only) rather than the converged state.
[ConvergenceEntity("CraftFinishedEvent", EventStream = true)]
public partial struct ConvergeCraftFinishedEvent : IConvergeEvent<ConvergeCraftFinishedEvent>
{
    [Field(0, MaxLength = 128)] public string Module { get; set; }
    // Who did the last step, not the craft's owner.
    [Field(1)] public ulong PlayerId { get; set; }
    // The entity id of the craft's ProgressiveAction.
    [Field(2)] public ulong CraftId { get; set; }
    [Field(3)] public int RecipeId { get; set; }
    [Field(4)] public int CraftCount { get; set; }

    public ReadOnlyMemory<byte> EntityId { get; init; }

    public ConvergeCraftFinishedEvent WithEntityId(ReadOnlyMemory<byte> entityId) => this with { EntityId = entityId };
}
