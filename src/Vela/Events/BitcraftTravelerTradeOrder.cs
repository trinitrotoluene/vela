using System.Text.Json.Serialization;

namespace Vela.Events
{
  [Postgres]
  public record BitcraftTravelerTradeOrder(
    string Id,
    BitcraftNpcType Traveler,
    ItemStack[] OfferItems,
    int[] OfferCargoIds,
    ItemStack[] RequiredItems,
    int[] RequiredCargoIds,
    LevelRequirement[] LevelRequirements,
    int[] RequiredKnowledges,
    int[] BlockingKnowledges,
    bool AlwaysOffered,
    int StartingStock
  ) : BitcraftEventBase(Id);

  [JsonConverter(typeof(JsonStringEnumConverter))]
  public enum BitcraftNpcType
  {
    None = 0,
    Rumbagh = 1,
    Svim = 2,
    Heimlich = 3,
    Twins = 4,
    Brico = 5,
    Tamer = 6,
    Slayer = 7,
  }
}
