namespace Vela.Events
{
  // What eating an item does. Id is the item's: an item can be eaten exactly when it has a row here.
  [Postgres]
  public record BitcraftFoodDesc(
    string Id,
    float Hp,
    float UpToHp,
    float Stamina,
    float UpToStamina,
    float Hunger,
    float TeleportationEnergy,
    bool ConsumableWhileInCombat,
    // Eaten as it is picked up, so it never reaches an inventory.
    bool AutoConsume,
    BitcraftBuffEffect[] Buffs,
    // What eating it puts in the player's inventories.
    ItemStack[] OutputItemStacks
  ) : BitcraftEventBase(Id);

  public record BitcraftBuffEffect(
    int BuffId,
    // Null for the buff's own duration.
    int? Duration
  );
}
