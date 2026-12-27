using Convergence.Client;

namespace Vela.Contracts.Entities;

// A player's experience in a skill went up. The game doesn't say why: crafting, gathering, a quest,
// or the player restoring stored skills, which raises each to the higher of the two amounts and can
// be very large. Nothing marks a restore, so a reader that minds has to judge by the size.
//
// Events of one player and skill follow on from each other. When Total - Gained isn't the Total of
// the last one seen, events in between were missed, or an admin lowered the skill.
// ExperienceState has what every player has now.
//
// Event-only kind: every write targets a single per-module entity, so consume it via
// SubscribeEventsAsync (assert events only) rather than the converged state.
[ConvergenceEntity("ExperienceGainEvent", EventStream = true)]
public partial struct ConvergeExperienceGainEvent : IConvergeEvent<ConvergeExperienceGainEvent>
{
    [Field(0, MaxLength = 128)] public string Module { get; set; }
    [Field(1)] public ulong PlayerId { get; set; }
    [Field(2)] public int SkillId { get; set; }
    [Field(3)] public int Gained { get; set; }
    // All the experience the player now has in the skill.
    [Field(4)] public int Total { get; set; }

    public ReadOnlyMemory<byte> EntityId { get; init; }

    public ConvergeExperienceGainEvent WithEntityId(ReadOnlyMemory<byte> entityId) => this with { EntityId = entityId };
}
