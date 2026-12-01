using Sdk = SpacetimeDB.Types;
using Vela.Events;

namespace Vela.Mappers
{
  public class ItemConversionRecipeDescMapper : MappedDbEntityBase<Sdk::ItemConversionRecipeDesc, BitcraftItemConversionRecipe>
  {
    public override BitcraftItemConversionRecipe Map(
      Sdk::ItemConversionRecipeDesc entity
    ) => new(
        Id: entity.Id.ToString(),
        Name: entity.Name,
        StringContext: entity.StringContext,
        LocationContext: entity.LocationContext,
        TimeCost: entity.TimeCost,
        StaminaCost: entity.StaminaCost,
        InputItems: [.. entity.InputItems.Select(x => new ItemStack(ItemId: x.ItemId.ToString(), Quantity: x.Quantity, ItemType: (BitcraftItemType)x.ItemType))],
        OutputItem: entity.OutputItem is { } o
          ? new ItemStack(ItemId: o.ItemId.ToString(), Quantity: o.Quantity, ItemType: (BitcraftItemType)o.ItemType)
          : null,
        RequiredEquipmentId: entity.RequiredEquipmentId,
        RequiredEquipmentTier: entity.RequiredEquipmentTier,
        AllowUseHands: entity.AllowUseHands
      );
  }
}
