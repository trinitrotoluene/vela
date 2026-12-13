namespace Vela.Events
{
  [Postgres]
  public record BitcraftClaimTechDesc(
    string Id,
    string Name,
    int Tier,
    string TechType,
    // The techs a claim must have learned before researching this one.
    int[] Requirements,
    ItemStack[] Input,
    int[] UnlocksTechs,
    bool CannotBeResearched,
    bool NotShownInUi
  ) : BitcraftEventBase(Id);
}
