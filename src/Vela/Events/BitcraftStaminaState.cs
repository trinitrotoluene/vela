namespace Vela.Events
{
  // Keyed by the player's entity id.
  [ConvergeDb]
  public record BitcraftStaminaState(
    string Id,
    float Stamina
  ) : BitcraftEventBase(Id);
}
