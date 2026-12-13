namespace Vela.Events
{
  // A recipe for constructing a building from its project site. Id is the game's recipe id.
  [Postgres]
  public record BitcraftConstructionRecipeDesc(
    string Id,
    string Name,
    int BuildingDescriptionId,
    float TimeRequirement,
    float StaminaRequirement,
    int ActionsRequired,
    bool InstantlyBuilt,
    LevelRequirement[] LevelRequirements,
    ToolRequirement[] ToolRequirements,
    ItemStack[] ConsumedItemStacks,
    ItemStack[] ConsumedCargoStacks,
    // A building description consumed by the construction (an upgrade), 0 for none.
    int ConsumedBuilding,
    int[] RequiredKnowledges,
    int[] RequiredClaimTechIds,
    // The skills an action trains, the first being the recipe's skill: its speed and power stats apply.
    BitcraftExperienceStack[] ExperiencePerProgress
  ) : BitcraftEventBase(Id);
}
