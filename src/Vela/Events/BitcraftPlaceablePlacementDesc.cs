using System.Text.Json.Serialization;

namespace Vela.Events
{
  // What it takes to place a placeable. PlacedPlaceableId is a BitcraftPlaceableDesc id.
  [Postgres]
  public record BitcraftPlaceablePlacementDesc(
    string Id,
    int PlacedPlaceableId,
    BitcraftPlaceableItemStack InputItem,
    float RequiredTime,
    LevelRequirement[] LevelRequirements,
    ToolRequirement[] ToolRequirements,
    int[] RequiredKnowledges,
    int[] BlockingKnowledges,
    BitcraftBiome[] RequiredBiomes,
    bool PlaceOnLand,
    int LandElevationMin,
    int LandElevationMax,
    bool PlaceOnWater,
    int WaterDepthMin,
    int WaterDepthMax,
    int RequiredPavingTier,
    int RequiredInteriorTier,
    int RequiredClaimTier,
    int MinDistanceToPlayerClaims,
    int MinDistanceToGroup,
    int MinDistanceToOtherPlaceables,
    int MinDistanceToExistingFootprints,
    int MaxDistanceToBuildings,
    int[] Buildings,
    int RecipePerformanceId,
    BitcraftPlaceableSelfBuff[]? SelfBuffs,
    int[]? AcceptablePavements
  ) : BitcraftEventBase(Id);

  // The game's item stack, which also carries a durability (like BitcraftEnemyDrop, without a probability).
  public record BitcraftPlaceableItemStack(
    string ItemId,
    int Quantity,
    BitcraftItemType ItemType,
    int? Durability
  );

  public record BitcraftPlaceableSelfBuff(
    int BuffId,
    float Chance,
    int? Duration
  );

  [JsonConverter(typeof(JsonStringEnumConverter))]
  public enum BitcraftBiome
  {
    Dev = 0,
    CalmForest = 1,
    PineWoods = 2,
    SnowyPeaks = 3,
    BreezyPlains = 4,
    AutumnForest = 5,
    Tundra = 6,
    Desert = 7,
    Swamp = 8,
    Canyon = 9,
    Ocean = 10,
    SafeMeadows = 11,
    Cave = 12,
    Jungle = 13,
    Sapwoods = 14,
    DesertedBeach = 15,
    TropicalCanopy = 16,
    VolcanicCrag = 17,
    UnchartedOcean = 18,
  }
}
