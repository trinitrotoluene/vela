namespace Vela.Events
{
  // Keyed by the player's entity id.
  [ConvergeDb]
  public record BitcraftCharacterStatsState(
    string Id,
    float[] Values
  ) : BitcraftEventBase(Id);
}
