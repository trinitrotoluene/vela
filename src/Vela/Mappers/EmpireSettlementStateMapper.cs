using SpacetimeDB.Types;
using Vela.Events;

namespace Vela.Mappers
{
  public class EmpireSettlementStateMapper : MappedDbEntityBase<EmpireSettlementState, BitcraftEmpireSettlementState>
  {
    public override BitcraftEmpireSettlementState Map(EmpireSettlementState entity) =>
        new(
          Id: entity.BuildingEntityId.ToString(),
          ClaimEntityId: entity.ClaimEntityId.ToString(),
          EmpireEntityId: entity.EmpireEntityId.ToString()
        );
  }
}
