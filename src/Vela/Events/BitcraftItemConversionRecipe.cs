namespace Vela.Events
{
  [Postgres]
  public record BitcraftItemConversionRecipe(
    string Id,
    string Name,
    string StringContext,
    int LocationContext,
    uint TimeCost,
    uint StaminaCost,
    ItemStack[] InputItems,
    ItemStack? OutputItem,
    int RequiredEquipmentId,
    int RequiredEquipmentTier,
    bool AllowUseHands
  ) : BitcraftEventBase(Id);
}
