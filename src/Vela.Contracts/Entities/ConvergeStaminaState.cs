using Convergence.Client;

namespace Vela.Contracts.Entities;

// A player's stamina, keyed by the player's entity id. While they are signed in the game rewrites it
// every second as it refills, and each time some is spent. Signed out, the row stays as it was.
[ConvergenceEntity("StaminaState")]
public partial struct ConvergeStaminaState
{
    [Field(0, MaxLength = 128)] public string Module { get; set; }
    [Field(1)] public float Stamina { get; set; }

    public ReadOnlyMemory<byte> EntityId { get; init; }
}
