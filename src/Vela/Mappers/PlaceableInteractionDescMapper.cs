using Sdk = SpacetimeDB.Types;
using Vela.Events;

namespace Vela.Mappers
{
  public class PlaceableInteractionDescMapper : MappedDbEntityBase<Sdk::PlaceableInteractionDesc, BitcraftPlaceableInteractionDesc>
  {
    public override BitcraftPlaceableInteractionDesc Map(
      Sdk::PlaceableInteractionDesc entity
    ) => new(
        Id: entity.Id.ToString(),
        VerbPhrase: entity.VerbPhrase,
        PlaceableId: entity.PlaceableId,
        RequiredKnowledges: [.. entity.RequiredKnowledges],
        BlockingKnowledges: [.. entity.BlockingKnowledges],
        ConsumedItemStacks: [.. entity.ConsumedItemStacks.Select(x => new BitcraftPlaceableInputStack(
          ItemId: x.ItemId.ToString(),
          Quantity: x.Quantity,
          ItemType: (BitcraftItemType)x.ItemType,
          DiscoveryScore: x.DiscoveryScore,
          ConsumptionChance: x.ConsumptionChance
        ))],
        OutputItemStacks: [.. entity.OutputItemStacks.Select(PlaceableMapping.Stack)],
        ToolRequirements: [.. entity.ToolRequirements.Select(x => new ToolRequirement(ToolType: x.ToolType, Level: x.Level, Power: x.Power))],
        LevelRequirements: [.. entity.LevelRequirements.Select(x => new LevelRequirement(SkillId: x.SkillId, Level: x.Level))],
        ExperiencePerProgress: [.. entity.ExperiencePerProgress.Select(x => new BitcraftExperienceStack(SkillId: x.SkillId, Quantity: x.Quantity))],
        TimeRequirement: entity.TimeRequirement,
        StaminaRequirement: entity.StaminaRequirement,
        ToolDurabilityLost: entity.ToolDurabilityLost,
        Range: entity.Range,
        AllowUseHands: entity.AllowUseHands,
        PowerMultiplier: entity.PowerMultiplier,
        RecipePerformanceId: entity.RecipePerformanceId,
        OnDestroySpawnedPlaceableId: entity.OnDestroySpawnedPlaceableId,
        OnDestroySpawnedPlaceableChance: entity.OnDestroySpawnedPlaceableChance,
        OnDestroyOutcomes: PlaceableMapping.OutcomesV2(entity.OnDestroyOutcomes),
        SelfBuffs: PlaceableMapping.Buffs(entity.SelfBuffs),
        ToolMeshIndex: entity.ToolMeshIndex,
        OnDestroyYield: entity.OnDestroyYield == null ? null : [.. entity.OnDestroyYield.Select(PlaceableMapping.Stack)]
      );
  }
}
