namespace Vela.Events
{
  // One step of digging or filling. Id is the difference from the ground's original height the step works towards.
  [Postgres]
  public record BitcraftTerraformRecipeDesc(
    string Id,
    int ActionsCount,
    ToolRequirement? ToolRequirement,
    float StaminaPerAction,
    float TimePerAction,
    // Rolled once for each point of progress.
    BitcraftProbabilisticItemStack[] OutputItemStacks
  ) : BitcraftEventBase(Id);
}
