using Sdk = SpacetimeDB.Types;
using Vela.Events;

namespace Vela.Mappers
{
  public class PlaceableDescMapper : MappedDbEntityBase<Sdk::PlaceableDesc, BitcraftPlaceableDesc>
  {
    public override BitcraftPlaceableDesc Map(
      Sdk::PlaceableDesc entity
    ) => new(
        Id: entity.Id.ToString(),
        Name: entity.Name,
        Tag: entity.Tag,
        Tier: entity.Tier,
        Description: entity.Description,
        Rarity: (BitcraftItemRarity)entity.Rarity,
        ModelAssetName: entity.ModelAssetName,
        IconAssetName: entity.IconAssetName,
        MaxHealth: entity.MaxHealth,
        VisibleToOthers: entity.VisibleToOthers,
        SpawnsOnLand: entity.SpawnsOnLand,
        LandElevationMin: entity.LandElevationMin,
        LandElevationMax: entity.LandElevationMax,
        SpawnsInWater: entity.SpawnsInWater,
        WaterDepthMin: entity.WaterDepthMin,
        WaterDepthMax: entity.WaterDepthMax,
        EnemyParamsId: entity.EnemyParamsId == null ? null : [.. entity.EnemyParamsId]
      );
  }
}
