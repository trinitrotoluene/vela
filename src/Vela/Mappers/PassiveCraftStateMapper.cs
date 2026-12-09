using SpacetimeDB.Types;
using Vela.Events;

namespace Vela.Mappers
{
  public class PassiveCraftStateMapper : MappedDbEntityBase<PassiveCraftState, BitcraftPassiveCraft>
  {
    public override BitcraftPassiveCraft Map(PassiveCraftState entity) =>
        new(
          Id: entity.EntityId.ToString(),
          OwnerEntityId: entity.OwnerEntityId.ToString(),
          BuildingEntityId: entity.BuildingEntityId.ToString(),
          RecipeId: entity.RecipeId,
          Status: (byte)entity.Status,
          TimestampMicros: entity.Timestamp.MicrosecondsSinceUnixEpoch
        );
  }
}
