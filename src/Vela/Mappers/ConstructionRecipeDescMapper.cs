using Sdk = SpacetimeDB.Types;
using Vela.Events;

namespace Vela.Mappers
{
  public class ConstructionRecipeDescMapper : MappedDbEntityBase<Sdk::ConstructionRecipeDesc, BitcraftConstructionRecipeDesc>
  {
    public override BitcraftConstructionRecipeDesc Map(
      Sdk::ConstructionRecipeDesc entity
    ) => new(
        Id: entity.Id.ToString(),
        Name: entity.Name,
        BuildingDescriptionId: entity.BuildingDescriptionId,
        TimeRequirement: entity.TimeRequirement,
        StaminaRequirement: entity.StaminaRequirement,
        ActionsRequired: entity.ActionsRequired,
        InstantlyBuilt: entity.InstantlyBuilt,
        LevelRequirements: [.. entity.LevelRequirements.Select(x => new LevelRequirement(SkillId: x.SkillId, Level: x.Level))],
        ToolRequirements: [.. entity.ToolRequirements.Select(x => new ToolRequirement(ToolType: x.ToolType, Level: x.Level, Power: x.Power))],
        ConsumedItemStacks: [.. entity.ConsumedItemStacks.Select(Stack)],
        ConsumedCargoStacks: [.. entity.ConsumedCargoStacks.Select(Stack)],
        ConsumedBuilding: entity.ConsumedBuilding,
        RequiredKnowledges: [.. entity.RequiredKnowledges],
        RequiredClaimTechIds: [.. entity.RequiredClaimTechIds],
        ExperiencePerProgress: [.. entity.ExperiencePerProgress.Select(x => new BitcraftExperienceStack(SkillId: x.SkillId, Quantity: x.Quantity))]
      );

    private static ItemStack Stack(Sdk::InputItemStack x) =>
      new(ItemId: x.ItemId.ToString(), Quantity: x.Quantity, ItemType: (BitcraftItemType)x.ItemType);
  }
}
