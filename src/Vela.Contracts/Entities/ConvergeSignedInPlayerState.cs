using Convergence.Client;

namespace Vela.Contracts.Entities;

// Mirrors signed_in_player_state: a row exists only while the player is signed in to the region.
[ConvergenceEntity("SignedInPlayerState")]
public partial struct ConvergeSignedInPlayerState
{
    [Field(0, MaxLength = 128)] public string Module { get; set; }

    public ReadOnlyMemory<byte> EntityId { get; init; }
}
