using Convergence.Client;

namespace Vela.Contracts.Entities;

// A player's stats as the game last worked them out, keyed by the player's entity id: worn equipment,
// the toolbelt, knowledges and active buffs (food included) are already added in and clamped.
[ConvergenceEntity("CharacterStatsState")]
public partial struct ConvergeCharacterStatsState
{
    [Field(0, MaxLength = 128)] public string Module { get; set; }
    // One value per stat, indexed by the game's CharacterStatType (CraftingSpeed is 15, GatheringSpeed 16).
    // The game adds stats at the end, so a reader takes the indexes it knows and ignores the rest.
    // The game has 86 stats today; ConvergeDB drops the whole row past MaxCount, so raise it before the game gets there.
    [Field(1, MaxCount = 256)] public float[] Values { get; set; }

    public ReadOnlyMemory<byte> EntityId { get; init; }
}
