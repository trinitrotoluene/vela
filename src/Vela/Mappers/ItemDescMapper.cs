using SpacetimeDB.Types;
using Vela.Events;

namespace Vela.Mappers
{
  public class ItemDescMapper : MappedDbEntityBase<ItemDesc, BitcraftItem>
  {
    public override BitcraftItem Map(ItemDesc entity) =>
        new(
          Id: entity.Id.ToString(),
          Name: entity.Name,
          Description: entity.Description,
          Volume: entity.Volume,
          Tier: entity.Tier,
          Rarity: (BitcraftItemRarity)entity.Rarity,
          ItemListId: entity.ItemListId,
          HasCompendiumEntry: entity.CompendiumEntry,
          Tag: entity.Tag,
          IconAssetName: entity.IconAssetName,
          CannotListOnMarketplace: entity.CannotListOnMarketplace);
  }
}