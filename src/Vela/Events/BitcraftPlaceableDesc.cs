namespace Vela.Events
{
  // A placeable (a planted seed, a trap, a campfire...). Id is the game's placeable id.
  [Postgres]
  public record BitcraftPlaceableDesc(
    string Id,
    string Name,
    string Tag,
    int Tier,
    string Description,
    BitcraftItemRarity Rarity,
    string ModelAssetName,
    string IconAssetName,
    int MaxHealth,
    bool VisibleToOthers,
    bool SpawnsOnLand,
    int LandElevationMin,
    int LandElevationMax,
    bool SpawnsInWater,
    int WaterDepthMin,
    int WaterDepthMax,
    int[]? EnemyParamsId
  ) : BitcraftEventBase(Id);
}
