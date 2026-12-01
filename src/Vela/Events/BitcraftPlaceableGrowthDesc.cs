namespace Vela.Events
{
  // How a placeable grows into others. Time is [min, max] seconds.
  [Postgres]
  public record BitcraftPlaceableGrowthDesc(
    string Id,
    int PlaceableId,
    float[] Time,
    BitcraftPlaceableGrowthOutcome[] Outcomes,
    bool ShowTimeLeft,
    BitcraftPlaceableGrowthOutcomeV2[]? OutcomesV2
  ) : BitcraftEventBase(Id);

  public record BitcraftPlaceableGrowthOutcome(
    float Probability,
    int PlaceableId
  );

  public record BitcraftPlaceableGrowthOutcomeV2(
    float Probability,
    int PlaceableId,
    int RadiusMin,
    int RadiusMax
  );
}
