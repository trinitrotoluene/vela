using Sdk = SpacetimeDB.Types;
using Vela.Events;

namespace Vela.Mappers
{
  public class PlaceablePlacementDescMapper : MappedDbEntityBase<Sdk::PlaceablePlacementDesc, BitcraftPlaceablePlacementDesc>
  {
    public override BitcraftPlaceablePlacementDesc Map(
      Sdk::PlaceablePlacementDesc entity
    ) => new(
        Id: entity.Id.ToString(),
        PlacedPlaceableId: entity.PlacedPlaceableId,
        InputItem: PlaceableMapping.Stack(entity.InputItem),
        RequiredTime: entity.RequiredTime,
        LevelRequirements: [.. entity.LevelRequirements.Select(x => new LevelRequirement(SkillId: x.SkillId, Level: x.Level))],
        ToolRequirements: [.. entity.ToolRequirements.Select(x => new ToolRequirement(ToolType: x.ToolType, Level: x.Level, Power: x.Power))],
        RequiredKnowledges: [.. entity.RequiredKnowledges],
        BlockingKnowledges: [.. entity.BlockingKnowledges],
        RequiredBiomes: [.. entity.RequiredBiomes.Select(x => (BitcraftBiome)x)],
        PlaceOnLand: entity.PlaceOnLand,
        LandElevationMin: entity.LandElevationMin,
        LandElevationMax: entity.LandElevationMax,
        PlaceOnWater: entity.PlaceOnWater,
        WaterDepthMin: entity.WaterDepthMin,
        WaterDepthMax: entity.WaterDepthMax,
        RequiredPavingTier: entity.RequiredPavingTier,
        RequiredInteriorTier: entity.RequiredInteriorTier,
        RequiredClaimTier: entity.RequiredClaimTier,
        MinDistanceToPlayerClaims: entity.MinDistanceToPlayerClaims,
        MinDistanceToGroup: entity.MinDistanceToGroup,
        MinDistanceToOtherPlaceables: entity.MinDistanceToOtherPlaceables,
        MinDistanceToExistingFootprints: entity.MinDistanceToExistingFootprints,
        MaxDistanceToBuildings: entity.MaxDistanceToBuildings,
        Buildings: [.. entity.Buildings],
        RecipePerformanceId: entity.RecipePerformanceId,
        SelfBuffs: PlaceableMapping.Buffs(entity.SelfBuffs),
        AcceptablePavements: entity.AcceptablePavements == null ? null : [.. entity.AcceptablePavements]
      );
  }
}
