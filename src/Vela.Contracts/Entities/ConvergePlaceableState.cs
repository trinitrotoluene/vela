using Convergence.Client;

namespace Vela.Contracts.Entities;

// Something in the world that is one player's: a crop or trap they placed, or a find that gathering
// turned up for them. Only its owner can use it by hand, but a building that covers it, such as a
// sprinkler, can take it to its next stage.
//
// Every stage is a new entity: when a crop is watered, grows, or is harvested into something else, this
// row goes and one with another id and description takes its place. Nothing links the two.
//
// When it changes by itself is in PlaceableGrowthTimer, under the same entity id. What can be done with
// it (water, harvest) and what that takes is static, by PlaceableDescriptionId: the game's
// placeable_interaction_desc. A placeable with no timer stays as it is until its owner, or a building
// that covers it, does one of those. The game doesn't store when it was placed.
[ConvergenceEntity("PlaceableState")]
public partial struct ConvergePlaceableState
{
    // The region it stands in. Its owner may be in another.
    [Field(0, MaxLength = 128)] public string Module { get; set; }
    // The player it belongs to.
    [Field(1)] public ulong OwnerEntityId { get; set; }
    // The game's placeable_desc id, which says the stage as well: a planted crop, the same one
    // growing and the same one grown are three descriptions.
    [Field(2)] public int PlaceableDescriptionId { get; set; }

    public ReadOnlyMemory<byte> EntityId { get; init; }
}
