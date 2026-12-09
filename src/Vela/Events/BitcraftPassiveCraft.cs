namespace Vela.Events
{
  [ConvergeDb]
  public record BitcraftPassiveCraft(
    string Id,
    string OwnerEntityId,
    string BuildingEntityId,
    int RecipeId,
    byte Status,
    long TimestampMicros
  ) : BitcraftEventBase(Id);
}
