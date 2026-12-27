using Convergence.Client;

namespace Vela.Contracts.Entities;

// A player's experience in every skill, keyed by the player's entity id, for players signed in or not.
// The game keeps no levels: they follow from the experience. ExperienceGainEvent tells of each gain.
[ConvergenceEntity("ExperienceState")]
public partial struct ConvergeExperienceState
{
    [Field(0, MaxLength = 128)] public string Module { get; set; }
    // ConvergeDB drops the whole row when there are more than MaxCount, so raise it before the game
    // gets to that many skills.
    [Field(1, MaxCount = 64)] public ConvergeExperienceStack[] Skills { get; set; }

    public ReadOnlyMemory<byte> EntityId { get; init; }
}
