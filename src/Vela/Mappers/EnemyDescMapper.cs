using Sdk = SpacetimeDB.Types;
using Vela.Events;

namespace Vela.Mappers
{
  public class EnemyDescMapper : MappedDbEntityBase<Sdk::EnemyDesc, BitcraftEnemyDesc>
  {
    public override BitcraftEnemyDesc Map(
      Sdk::EnemyDesc entity
    ) => new(
        Id: entity.EnemyType.ToString(),
        Name: entity.Name,
        PathfindingId: entity.PathfindingId,
        TargetingMatrixId: entity.TargetingMatrixId,
        CombatActionsIds: [.. entity.CombatActionsIds],
        Description: entity.Description,
        MinSpeed: entity.MinSpeed,
        MaxSpeed: entity.MaxSpeed,
        Radius: entity.Radius,
        AwarenessDestinationThreshold: entity.AwarenessDestinationThreshold,
        MinAwarenessTickSec: entity.MinAwarenessTickSec,
        MaxAwarenessTickSec: entity.MaxAwarenessTickSec,
        MaxHealth: entity.MaxHealth,
        IgnoreDamage: entity.IgnoreDamage,
        HealthRegenQuantity: entity.HealthRegenQuantity,
        Armor: entity.Armor,
        Accuracy: entity.Accuracy,
        Evasion: entity.Evasion,
        Strength: entity.Strength,
        MinDamage: entity.MinDamage,
        MaxDamage: entity.MaxDamage,
        CooldownMultiplier: entity.CooldownMultiplier,
        DaytimeDetectRange: entity.DaytimeDetectRange,
        DaytimeAggroRange: entity.DaytimeAggroRange,
        DaytimeDeaggroRange: entity.DaytimeDeaggroRange,
        NighttimeDetectRange: entity.NighttimeDetectRange,
        NighttimeAggroRange: entity.NighttimeAggroRange,
        NighttimeDeaggroRange: entity.NighttimeDeaggroRange,
        EvadeRange: entity.EvadeRange,
        DeaggroHealthThreshold: entity.DeaggroHealthThreshold,
        AttackLevel: entity.AttackLevel,
        DefenseLevel: entity.DefenseLevel,
        PrefabAddress: entity.PrefabAddress,
        IconAddress: entity.IconAddress,
        // As for extraction recipes, an entry with no stack yields nothing, so there's nothing to record.
        ExtractedItemStacks: [.. entity.ExtractedItemStacks
          .Where(x => x.ItemStack != null)
          .Select(x => new BitcraftEnemyDrop(
            ItemId: x.ItemStack!.ItemId.ToString(),
            Quantity: x.ItemStack.Quantity,
            ItemType: (BitcraftItemType)x.ItemStack.ItemType,
            Durability: x.ItemStack.Durability,
            Probability: x.Probability
          ))],
        ExperiencePerDamageDealt: [.. entity.ExperiencePerDamageDealt.Select(x => new BitcraftExperienceStack(SkillId: x.SkillId, Quantity: x.Quantity))],
        Tier: entity.Tier,
        Tag: entity.Tag,
        Rarity: (BitcraftItemRarity)entity.Rarity,
        Huntable: entity.Huntable
      );
  }
}
