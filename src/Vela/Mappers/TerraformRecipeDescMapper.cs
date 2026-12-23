using Sdk = SpacetimeDB.Types;
using Vela.Events;

namespace Vela.Mappers
{
  public class TerraformRecipeDescMapper : MappedDbEntityBase<Sdk::TerraformRecipeDesc, BitcraftTerraformRecipeDesc>
  {
    public override BitcraftTerraformRecipeDesc Map(
      Sdk::TerraformRecipeDesc entity
    ) => new(
        Id: entity.Difference.ToString(),
        ActionsCount: entity.ActionsCount,
        ToolRequirement: entity.ToolRequirement is { } t ? new ToolRequirement(ToolType: t.ToolType, Level: t.Level, Power: t.Power) : null,
        StaminaPerAction: entity.StaminaPerAction,
        TimePerAction: entity.TimePerAction,
        // A probabilistic entry with no stack yields nothing, so there's nothing to record.
        OutputItemStacks: [.. (entity.OutputItemStacks ?? [])
          .Where(x => x.ItemStack != null)
          .Select(x => new BitcraftProbabilisticItemStack(
            ItemId: x.ItemStack!.ItemId.ToString(),
            Quantity: x.ItemStack.Quantity,
            ItemType: (BitcraftItemType)x.ItemStack.ItemType,
            Probability: x.Probability
          ))]
      );
  }
}
