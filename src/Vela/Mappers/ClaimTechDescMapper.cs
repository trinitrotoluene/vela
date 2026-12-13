using SpacetimeDB.Types;
using Vela.Events;

namespace Vela.Mappers
{
  public class ClaimTechDescMapper : MappedDbEntityBase<ClaimTechDesc, BitcraftClaimTechDesc>
  {
    public override BitcraftClaimTechDesc Map(
      ClaimTechDesc entity
    ) => new(
        Id: entity.Id.ToString(),
        Name: entity.Name,
        Tier: entity.Tier,
        TechType: entity.TechType.ToString(),
        Requirements: [.. entity.Requirements],
        Input: [.. entity.Input.Select(x => new Vela.Events.ItemStack(ItemId: x.ItemId.ToString(), Quantity: x.Quantity, ItemType: (BitcraftItemType)x.ItemType))],
        UnlocksTechs: [.. entity.UnlocksTechs],
        CannotBeResearched: entity.CannotBeResearched,
        NotShownInUi: entity.NotShownInUi
      );
  }
}
