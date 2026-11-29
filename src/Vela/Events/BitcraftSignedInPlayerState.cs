namespace Vela.Events
{
  [ConvergeDb]
  public record BitcraftSignedInPlayerState(
    string Id
  ) : BitcraftEventBase(Id);
}
