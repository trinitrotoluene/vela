using Sdk = SpacetimeDB.Types;
using Vela.Events;

namespace Vela.Mappers
{
  public class TravelerTradeOrderDescMapper : MappedDbEntityBase<Sdk::TravelerTradeOrderDesc, BitcraftTravelerTradeOrder>
  {
    public override BitcraftTravelerTradeOrder Map(
      Sdk::TravelerTradeOrderDesc entity
    ) => new(
        Id: entity.Id.ToString(),
        Traveler: (BitcraftNpcType)entity.Traveler,
        OfferItems: [.. entity.OfferItems.Select(x => new ItemStack(ItemId: x.ItemId.ToString(), Quantity: x.Quantity, ItemType: (BitcraftItemType)x.ItemType))],
        OfferCargoIds: [.. entity.OfferCargoId],
        RequiredItems: [.. entity.RequiredItems.Select(x => new ItemStack(ItemId: x.ItemId.ToString(), Quantity: x.Quantity, ItemType: (BitcraftItemType)x.ItemType))],
        RequiredCargoIds: [.. entity.RequiredCargoId],
        LevelRequirements: [.. entity.LevelRequirements.Select(x => new LevelRequirement(SkillId: x.SkillId, Level: x.Level))],
        RequiredKnowledges: [.. entity.RequiredKnowledges],
        BlockingKnowledges: [.. entity.BlockingKnowledges],
        AlwaysOffered: entity.AlwaysOffered,
        StartingStock: entity.StartingStock
      );
  }
}
