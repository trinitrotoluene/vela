using Convergence.Client;

namespace Vela.Contracts.Entities;

// A claim aligned with an empire, keyed by the claim's town hall building (the game table's
// primary key). From the game's empire_settlement_state: a claim has at most one row. The empire's
// capital is on EmpireState, not here.
[ConvergenceEntity("EmpireSettlementState")]
public partial struct ConvergeEmpireSettlementState
{
    [Field(0, MaxLength = 128)] public string Module { get; set; }
    [Field(1)] public ulong ClaimEntityId { get; set; }
    [Field(2)] public ulong EmpireEntityId { get; set; }

    public ReadOnlyMemory<byte> EntityId { get; init; }
}
