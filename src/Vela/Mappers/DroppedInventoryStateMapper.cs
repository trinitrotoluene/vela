using SpacetimeDB.Types;
using Vela.Events;

namespace Vela.Mappers
{
  public class DroppedInventoryStateMapper : MappedDbEntityBase<DroppedInventoryState, BitcraftDroppedInventoryState>
  {
    public override BitcraftDroppedInventoryState Map(DroppedInventoryState entity) =>
        new(
          Id: entity.EntityId.ToString(),
          OwnerEntityId: entity.OwnerEntityId.ToString()
        );
  }
}
