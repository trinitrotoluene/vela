using Convergence.Client;

namespace Vela.Contracts.Entities;

// A hungry player's satiation, keyed by the player's entity id. Only players below 15 have a row, signed-out
// ones among them. It goes when they have eaten.
[ConvergenceEntity("SatiationState")]
public partial struct ConvergeSatiationState
{
    [Field(0, MaxLength = 128)] public string Module { get; set; }
    [Field(1)] public float Satiation { get; set; }

    public ReadOnlyMemory<byte> EntityId { get; init; }
}
