using Sdk = SpacetimeDB.Types;
using Vela.Events;

namespace Vela.Mappers
{
  // Shapes shared by the placeable descriptor mappers.
  internal static class PlaceableMapping
  {
    public static BitcraftPlaceableItemStack Stack(Sdk::ItemStack x) => new(
      ItemId: x.ItemId.ToString(),
      Quantity: x.Quantity,
      ItemType: (BitcraftItemType)x.ItemType,
      Durability: x.Durability
    );

    public static BitcraftPlaceableSelfBuff[]? Buffs(List<Sdk::PlaceableSelfBuffChance>? buffs) =>
      buffs == null ? null : [.. buffs.Select(x => new BitcraftPlaceableSelfBuff(BuffId: x.BuffId, Chance: x.Chance, Duration: x.Duration))];

    public static BitcraftPlaceableGrowthOutcomeV2[]? OutcomesV2(List<Sdk::PlaceableGrowthOutcomeV2>? outcomes) =>
      outcomes == null ? null : [.. outcomes.Select(x => new BitcraftPlaceableGrowthOutcomeV2(
        Probability: x.Probability, PlaceableId: x.PlaceableId, RadiusMin: x.RadiusMin, RadiusMax: x.RadiusMax))];
  }
}
