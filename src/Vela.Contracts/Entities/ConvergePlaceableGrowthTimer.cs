using Convergence.Client;

namespace Vela.Contracts.Entities;

// When a placeable changes by itself, keyed by the PlaceableState's entity id, not the timer's own. Never
// updated: the timer and its placeable come together and go together, but as separate writes, so a
// reader may see either first and should pass over a timer whose placeable it doesn't have.
//
// The end isn't always growth: the game's placeable_growth_desc (one per placeable description) has
// what it turns into, and for many finds that is nothing (outcome placeable 0): they disappear.
[ConvergenceEntity("PlaceableGrowthTimer")]
public partial struct ConvergePlaceableGrowthTimer
{
    [Field(0, MaxLength = 128)] public string Module { get; set; }
    // Exact, in microseconds since the Unix epoch. The change can come a little later, when the region
    // is busy or was down.
    [Field(1)] public long EndsAtMicros { get; set; }

    public ReadOnlyMemory<byte> EntityId { get; init; }
}
