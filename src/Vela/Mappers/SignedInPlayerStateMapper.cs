using SpacetimeDB.Types;
using Vela.Events;

namespace Vela.Mappers
{
  public class SignedInPlayerStateMapper : MappedDbEntityBase<SignedInPlayerState, BitcraftSignedInPlayerState>
  {
    public override BitcraftSignedInPlayerState Map(SignedInPlayerState entity) =>
        new(
          Id: entity.EntityId.ToString()
        );
  }
}
