namespace Vela.Events
{
  // From empire_settlement_state, keyed by the claim's town hall building (its primary key).
  [ConvergeDb]
  public record BitcraftEmpireSettlementState(
    string Id,
    string ClaimEntityId,
    string EmpireEntityId
  ) : BitcraftEventBase(Id);
}
