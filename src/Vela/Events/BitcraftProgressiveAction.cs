using Vela.Events;

[ConvergeDb]
public record BitcraftProgressiveAction(
  string Id,
  string RecipeId,
  int CraftCount,
  int Progress,
  string OwnerEntityId,
  string BuildingEntityId
) : BitcraftEventBase(Id);
