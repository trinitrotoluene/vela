using SpacetimeDB.Types;
using Vela.Events;

namespace Vela.Mappers
{
  public class CharacterStatsStateMapper : MappedDbEntityBase<CharacterStatsState, BitcraftCharacterStatsState>
  {
    public override BitcraftCharacterStatsState Map(CharacterStatsState entity) =>
        new(
          Id: entity.EntityId.ToString(),
          Values: [.. entity.Values]
        );
  }
}
