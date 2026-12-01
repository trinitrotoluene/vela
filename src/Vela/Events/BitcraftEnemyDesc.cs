namespace Vela.Events
{
  // An animal or monster. Id is the game's enemy_type (its numeric EnemyType value), which is what
  // contribution_loot_desc and enemy_scaling_desc call enemy_type_id.
  [Postgres]
  public record BitcraftEnemyDesc(
    string Id,
    string Name,
    int PathfindingId,
    int TargetingMatrixId,
    int[] CombatActionsIds,
    string Description,
    int MinSpeed,
    int MaxSpeed,
    float Radius,
    float AwarenessDestinationThreshold,
    float MinAwarenessTickSec,
    float MaxAwarenessTickSec,
    int MaxHealth,
    bool IgnoreDamage,
    float HealthRegenQuantity,
    int Armor,
    int Accuracy,
    int Evasion,
    int Strength,
    int MinDamage,
    int MaxDamage,
    float CooldownMultiplier,
    int DaytimeDetectRange,
    int DaytimeAggroRange,
    int DaytimeDeaggroRange,
    int NighttimeDetectRange,
    int NighttimeAggroRange,
    int NighttimeDeaggroRange,
    int EvadeRange,
    float DeaggroHealthThreshold,
    int AttackLevel,
    int DefenseLevel,
    string PrefabAddress,
    string IconAddress,
    // What a kill gives: the extraction recipe's drop shape plus the stack's durability.
    BitcraftEnemyDrop[] ExtractedItemStacks,
    BitcraftExperienceStack[] ExperiencePerDamageDealt,
    int Tier,
    string Tag,
    BitcraftItemRarity Rarity,
    bool Huntable
  ) : BitcraftEventBase(Id);

  public record BitcraftEnemyDrop(
    string ItemId,
    int Quantity,
    BitcraftItemType ItemType,
    int? Durability,
    float Probability
  );

  public record BitcraftExperienceStack(
    int SkillId,
    float Quantity
  );
}
