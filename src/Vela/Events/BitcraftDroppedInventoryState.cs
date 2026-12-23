namespace Vela.Events
{
  [ConvergeDb]
  public record BitcraftDroppedInventoryState(
    string Id,
    string OwnerEntityId
  ) : BitcraftEventBase(Id);
}
