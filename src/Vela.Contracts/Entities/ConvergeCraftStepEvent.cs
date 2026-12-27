using Convergence.Client;

namespace Vela.Contracts.Entities;

// A player worked on a craft, their own or someone else's public one.
//
// Event-only kind: every write targets a single per-module entity, so consume it via
// SubscribeEventsAsync (assert events only) rather than the converged state.
[ConvergenceEntity("CraftStepEvent", EventStream = true)]
public partial struct ConvergeCraftStepEvent : IConvergeEvent<ConvergeCraftStepEvent>
{
    [Field(0, MaxLength = 128)] public string Module { get; set; }
    // Who did the step, not the craft's owner.
    [Field(1)] public ulong PlayerId { get; set; }
    // The entity id of the craft's ProgressiveAction.
    [Field(2)] public ulong CraftId { get; set; }
    // What this step added to the craft's progress.
    [Field(3)] public int Progress { get; set; }
    [Field(4)] public bool IsCrit { get; set; }

    public ReadOnlyMemory<byte> EntityId { get; init; }

    public ConvergeCraftStepEvent WithEntityId(ReadOnlyMemory<byte> entityId) => this with { EntityId = entityId };
}
