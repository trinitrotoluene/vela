using SpacetimeDB.Types;
using Vela.Events;

namespace Vela.Mappers
{
  public class StaminaStateMapper : MappedDbEntityBase<StaminaState, BitcraftStaminaState>
  {
    public override BitcraftStaminaState Map(StaminaState entity) =>
        new(
          Id: entity.EntityId.ToString(),
          Stamina: entity.Stamina
        );
  }
}
