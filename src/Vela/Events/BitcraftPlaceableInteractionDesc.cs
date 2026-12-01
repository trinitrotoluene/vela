namespace Vela.Events
{
  // An interaction with a placeable (water it, harvest it...).
  [Postgres]
  public record BitcraftPlaceableInteractionDesc(
    string Id,
    string VerbPhrase,
    int PlaceableId,
    int[] RequiredKnowledges,
    int[] BlockingKnowledges,
    BitcraftPlaceableInputStack[] ConsumedItemStacks,
    BitcraftPlaceableItemStack[] OutputItemStacks,
    ToolRequirement[] ToolRequirements,
    LevelRequirement[] LevelRequirements,
    BitcraftExperienceStack[] ExperiencePerProgress,
    float TimeRequirement,
    float StaminaRequirement,
    int ToolDurabilityLost,
    int Range,
    bool AllowUseHands,
    float PowerMultiplier,
    int RecipePerformanceId,
    int OnDestroySpawnedPlaceableId,
    float OnDestroySpawnedPlaceableChance,
    BitcraftPlaceableGrowthOutcomeV2[]? OnDestroyOutcomes,
    BitcraftPlaceableSelfBuff[]? SelfBuffs,
    int ToolMeshIndex,
    BitcraftPlaceableItemStack[]? OnDestroyYield
  ) : BitcraftEventBase(Id);

  public record BitcraftPlaceableInputStack(
    string ItemId,
    int Quantity,
    BitcraftItemType ItemType,
    int DiscoveryScore,
    float ConsumptionChance
  );
}
