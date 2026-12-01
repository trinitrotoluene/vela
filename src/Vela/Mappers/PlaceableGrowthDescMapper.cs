using Sdk = SpacetimeDB.Types;
using Vela.Events;

namespace Vela.Mappers
{
  public class PlaceableGrowthDescMapper : MappedDbEntityBase<Sdk::PlaceableGrowthDesc, BitcraftPlaceableGrowthDesc>
  {
    public override BitcraftPlaceableGrowthDesc Map(
      Sdk::PlaceableGrowthDesc entity
    ) => new(
        Id: entity.Id.ToString(),
        PlaceableId: entity.PlaceableId,
        Time: [.. entity.Time],
        Outcomes: [.. entity.Outcomes.Select(x => new BitcraftPlaceableGrowthOutcome(Probability: x.Probability, PlaceableId: x.PlaceableId))],
        ShowTimeLeft: entity.ShowTimeLeft,
        OutcomesV2: PlaceableMapping.OutcomesV2(entity.OutcomesV2)
      );
  }
}
