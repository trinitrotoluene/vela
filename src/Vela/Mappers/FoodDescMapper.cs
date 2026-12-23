using Sdk = SpacetimeDB.Types;
using Vela.Events;

namespace Vela.Mappers
{
  public class FoodDescMapper : MappedDbEntityBase<Sdk::FoodDesc, BitcraftFoodDesc>
  {
    public override BitcraftFoodDesc Map(
      Sdk::FoodDesc entity
    ) => new(
        Id: entity.ItemId.ToString(),
        Hp: entity.Hp,
        UpToHp: entity.UpToHp,
        Stamina: entity.Stamina,
        UpToStamina: entity.UpToStamina,
        Hunger: entity.Hunger,
        TeleportationEnergy: entity.TeleportationEnergy,
        ConsumableWhileInCombat: entity.ConsumableWhileInCombat,
        AutoConsume: entity.AutoConsume,
        Buffs: [.. entity.Buffs.Select(x => new BitcraftBuffEffect(BuffId: x.BuffId, Duration: x.Duration))],
        OutputItemStacks: [.. (entity.OutputItemStacks ?? []).Select(x => new ItemStack(ItemId: x.ItemId.ToString(), Quantity: x.Quantity, ItemType: (BitcraftItemType)x.ItemType))]
      );
  }
}
