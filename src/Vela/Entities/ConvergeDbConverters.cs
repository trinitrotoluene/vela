using Convergence.Client;
using Vela.Contracts.Entities;
using Vela.Events;

namespace Vela.Entities;

public static class ConvergeDbConverters
{
    private static ReadOnlyMemory<byte> NumericId(string id) => EntityId.FromULong(ulong.Parse(id));
    private static ReadOnlyMemory<byte> IdentityId(string hexId) => Convert.FromHexString(hexId);

    // --- Dynamic state entities (module-scoped) ---

    public static ConvergeBuildingState ToConverge(BitcraftBuildingState e, string module) => new()
    {
        EntityId = NumericId(e.Id),
        Module = module,
        ClaimEntityId = ulong.Parse(e.ClaimEntityId),
        BuildingDescriptionId = e.BuildingDescriptionId,
    };

    public static ConvergeBuildingNicknameState ToConverge(BitcraftBuildingNicknameState e, string module) => new()
    {
        EntityId = NumericId(e.Id),
        Module = module,
        Nickname = e.Nickname,
    };

    public static ConvergeLocationState ToConverge(BitcraftLocationState e, string module) => new()
    {
        EntityId = NumericId(e.Id),
        Module = module,
        X = e.X,
        Z = e.Z,
        Dimension = e.Dimension,
    };

    public static ConvergeBarterStallState ToConverge(BitcraftBarterStallState e, string module) => new()
    {
        EntityId = NumericId(e.Id),
        Module = module,
    };

    public static ConvergeTradeOrderState ToConverge(BitcraftTradeOrderState e, string module) => new()
    {
        EntityId = NumericId(e.Id),
        Module = module,
        ShopId = ulong.Parse(e.ShopId),
        RemainingStock = e.RemainingStock,
        OfferItems = [.. e.OfferItems.Select(ToConverge)],
        RequiredItems = [.. e.RequiredItems.Select(ToConverge)],
    };

    public static ConvergeDimensionDescriptionState ToConverge(BitcraftDimensionDescriptionState e, string module) => new()
    {
        EntityId = NumericId(e.Id),
        Module = module,
        DimensionNetworkId = ulong.Parse(e.DimensionNetworkId),
        DimensionId = e.DimensionId,
    };

    public static ConvergeDimensionNetworkState ToConverge(BitcraftDimensionNetworkState e, string module) => new()
    {
        EntityId = NumericId(e.Id),
        Module = module,
        BuildingId = ulong.Parse(e.BuildingId),
        ClaimEntityId = ulong.Parse(e.ClaimEntityId),
    };

    public static ConvergePlayerHousingState ToConverge(BitcraftPlayerHousingState e, string module) => new()
    {
        EntityId = NumericId(e.Id),
        Module = module,
        EntranceBuildingId = ulong.Parse(e.EntranceBuildingId),
        NetworkId = ulong.Parse(e.NetworkId),
    };

    public static ConvergeEmpireNodeState ToConverge(BitcraftEmpireNodeState e, string module) => new()
    {
        EntityId = NumericId(e.Id),
        Module = module,
        EmpireId = ulong.Parse(e.EmpireId),
        IsActive = e.IsActive,
        ChunkIndex = e.ChunkIndex,
        Dimension = e.Dimension,
        LocationX = e.LocationX,
        LocationZ = e.LocationZ,
        Upkeep = e.Upkeep,
        Energy = e.Energy,
    };

    public static ConvergeEmpireNodeSiegeState ToConverge(BitcraftEmpireNodeSiegeState e, string module) => new()
    {
        EntityId = NumericId(e.Id),
        Module = module,
        EmpireId = ulong.Parse(e.EmpireId),
        IsActive = e.IsActive,
        BuildingEntityId = ulong.Parse(e.BuildingEntityId),
        Energy = e.Energy,
    };

    public static ConvergeUserState ToConverge(BitcraftUserState e, string module) => new()
    {
        EntityId = IdentityId(e.Id),
        Module = module,
        UserEntityId = ulong.Parse(e.UserEntityId),
        CanSignIn = e.CanSignIn,
    };

    public static ConvergeProgressiveAction ToConverge(BitcraftProgressiveAction e, string module) => new()
    {
        EntityId = NumericId(e.Id),
        Module = module,
        RecipeId = int.Parse(e.RecipeId),
        CraftCount = e.CraftCount,
        Progress = e.Progress,
        OwnerEntityId = ulong.Parse(e.OwnerEntityId),
        BuildingEntityId = ulong.Parse(e.BuildingEntityId),
    };

    public static ConvergePassiveCraft ToConverge(BitcraftPassiveCraft e, string module) => new()
    {
        EntityId = NumericId(e.Id),
        Module = module,
        OwnerEntityId = ulong.Parse(e.OwnerEntityId),
        BuildingEntityId = ulong.Parse(e.BuildingEntityId),
        RecipeId = e.RecipeId,
        Status = e.Status,
        TimestampMicros = e.TimestampMicros,
    };

    public static ConvergeDroppedInventoryState ToConverge(BitcraftDroppedInventoryState e, string module) => new()
    {
        EntityId = NumericId(e.Id),
        Module = module,
        OwnerEntityId = ulong.Parse(e.OwnerEntityId),
    };

    public static ConvergeStaminaState ToConverge(BitcraftStaminaState e, string module) => new()
    {
        EntityId = NumericId(e.Id),
        Module = module,
        Stamina = e.Stamina,
    };

    public static ConvergePublicProgressiveAction ToConverge(BitcraftPublicProgressiveAction e, string module) => new()
    {
        EntityId = NumericId(e.Id),
        Module = module,
        BuildingEntityId = ulong.Parse(e.BuildingEntityId),
        OwnerEntityId = ulong.Parse(e.OwnerEntityId),
    };

    public static ConvergeClosedListingState ToConverge(BitcraftClosedListingState e, string module) => new()
    {
        EntityId = NumericId(e.Id),
        Module = module,
        OwnerId = ulong.Parse(e.OwnerId),
        ClaimId = ulong.Parse(e.ClaimId),
        ItemStack = new ConvergeItemStack
        {
            ItemId = e.ItemStack.ItemId,
            Quantity = e.ItemStack.Quantity,
            IsCargo = e.ItemStack.IsCargo,
        },
        Timestamp = e.Timestamp,
    };

    // --- Event stream entities (module-scoped) ---

    public static ConvergeChatMessage ToConverge(BitcraftChatMessage e, string module) => new()
    {
        EntityId = NumericId(e.Id),
        Module = module,
        ChannelId = e.ChannelId,
        SenderId = ulong.Parse(e.SenderId),
        SenderUsername = e.SenderUsername,
        Content = e.Content,
    };

    public static ConvergeActionLogState ToConverge(BitcraftActionLogState e, string module) => new()
    {
        EntityId = NumericId(e.Id),
        Module = module,
        SubjectEntityId = ulong.Parse(e.SubjectEntityId),
        SubjectName = e.SubjectName,
        SubjectType = (byte)e.SubjectType,
        ObjectEntityId = ulong.Parse(e.ObjectEntityId),
        ActionType = e.Action switch
        {
            DepositItemStateAction => 0,
            WithdrawItemStateAction => 1,
            _ => 2,
        },
        ActionItemId = e.Action switch
        {
            DepositItemStateAction d => ulong.Parse(d.ItemId),
            WithdrawItemStateAction w => ulong.Parse(w.ItemId),
            _ => 0,
        },
        ActionQuantity = e.Action switch
        {
            DepositItemStateAction d => d.Quantity,
            WithdrawItemStateAction w => w.Quantity,
            _ => 0,
        },
        ActionIsCargo = e.Action switch
        {
            DepositItemStateAction d => d.ItemType == BitcraftItemType.Cargo,
            WithdrawItemStateAction w => w.ItemType == BitcraftItemType.Cargo,
            _ => false,
        },
    };

    public static ConvergeInventoryState ToConverge(BitcraftInventoryState e, string module) => new()
    {
        EntityId = NumericId(e.Id),
        Module = module,
        Pockets = [.. e.Pockets.Select(ToConverge)],
        OwnerEntityId = ulong.Parse(e.OwnerEntityId),
        PlayerOwnerEntityId = ulong.Parse(e.PlayerOwnerEntityId),
        InventoryIndex = e.InventoryIndex,
        CargoIndex = e.CargoIndex,
    };

    public static ConvergeEquipmentState ToConverge(BitcraftEquipmentState e, string module) => new()
    {
        EntityId = NumericId(e.Id),
        Module = module,
        Slots = [.. e.Slots.Select(ToConverge)],
    };

    public static ConvergeCharacterStatsState ToConverge(BitcraftCharacterStatsState e, string module) => new()
    {
        EntityId = NumericId(e.Id),
        Module = module,
        Values = e.Values,
    };

    public static ConvergeEquipmentPresetState ToConverge(BitcraftEquipmentPresetState e, string module) => new()
    {
        EntityId = NumericId(e.Id),
        Module = module,
        PlayerEntityId = ulong.Parse(e.PlayerEntityId),
        Index = e.Index,
        Active = e.Active,
        Slots = [.. e.Slots.Select(ToConverge)],
    };

    public static ConvergeDeployableState ToConverge(BitcraftDeployableState e, string module) => new()
    {
        EntityId = NumericId(e.Id),
        Module = module,
        OwnerId = ulong.Parse(e.OwnerId),
        ClaimEntityId = ulong.Parse(e.ClaimEntityId),
        Hidden = e.Hidden,
        DeployableDescriptionId = e.DeployableDescriptionId,
    };

    public static ConvergeClaimMemberState ToConverge(BitcraftClaimMemberState e, string module) => new()
    {
        EntityId = NumericId(e.Id),
        Module = module,
        ClaimEntityId = ulong.Parse(e.ClaimEntityId),
        PlayerEntityId = ulong.Parse(e.PlayerEntityId),
        InventoryPermission = e.InventoryPermission,
        BuildPermission = e.BuildPermission,
        OfficerPermission = e.OfficerPermission,
        CoOwnerPermission = e.CoOwnerPermission,
    };

    // An inventory pocket or equipment slot. Empty ones keep their place, with ItemType 0.
    private static ConvergeInventoryPocket ToConverge(BitcraftInventoryPocket p) => new()
    {
        ItemId = p.ItemId is not null ? ulong.Parse(p.ItemId) : 0,
        Quantity = p.Quantity ?? 0,
        ItemType = p.ItemType switch
        {
            "Item" => 1,
            "Cargo" => 2,
            _ => 0,
        },
    };

    // --- Global entities ---

    public static ConvergeClaimState ToConverge(BitcraftClaimState e, string module) => new()
    {
        EntityId = NumericId(e.Id),
        Module = module,
        OwnerPlayerId = ulong.Parse(e.OwnerPlayerId),
        OwnerBuildingId = ulong.Parse(e.OwnerBuildingId),
        Name = e.Name,
        IsNeutral = e.IsNeutral,
    };

    public static ConvergeClaimLocalState ToConverge(BitcraftClaimLocalState e, string module) => new()
    {
        EntityId = NumericId(e.Id),
        Module = module,
        Supplies = e.Supplies,
        Treasury = e.Treasury,
        BuildingDescriptionId = e.BuildingDescriptionId,
        HasLocation = e.Location is not null,
        Location = e.Location is { } loc
            ? new ConvergeLocation { X = loc.X, Z = loc.Z, Dimension = loc.Dimension }
            : default,
    };

    public static ConvergeClaimTechState ToConverge(BitcraftClaimTechState e, string module) => new()
    {
        EntityId = NumericId(e.Id),
        Module = module,
        Learned = e.Learned,
        Researching = e.Researching,
    };

    public static ConvergeEmpireState ToConverge(BitcraftEmpireState e, string module) => new()
    {
        EntityId = NumericId(e.Id),
        Module = module,
        Name = e.Name,
        ShardTreasury = e.ShardTreasury,
        CapitalBuildingEntityId = ulong.Parse(e.CapitalBuildingEntityId),
    };

    public static ConvergeEmpireSettlementState ToConverge(BitcraftEmpireSettlementState e, string module) => new()
    {
        EntityId = NumericId(e.Id),
        Module = module,
        ClaimEntityId = ulong.Parse(e.ClaimEntityId),
        EmpireEntityId = ulong.Parse(e.EmpireEntityId),
    };

    public static ConvergeSignedInPlayerState ToConverge(BitcraftSignedInPlayerState e, string module) => new()
    {
        EntityId = NumericId(e.Id),
        Module = module,
    };

    public static ConvergeUsernameState ToConverge(BitcraftUsernameState e, string module) => new()
    {
        EntityId = NumericId(e.Id),
        Module = module,
        Username = e.Username,
    };

    public static ConvergeAuctionListingState ToConverge(BitcraftAuctionListingState e, string module) => new()
    {
        EntityId = NumericId(e.Id),
        Module = module,
        OwnerId = ulong.Parse(e.OwnerId),
        ClaimId = ulong.Parse(e.ClaimId),
        Price = e.Price,
        Quantity = e.Quantity,
        StoredCoins = e.StoredCoins,
        ItemId = e.ItemId,
        IsCargoItem = e.IsCargoItem,
    };

    // Event-only entities
    // EntityId is left unset: EmitAsync stamps the per-module event entity id.

    public static ConvergeMarketTradeEvent ToConverge(BitcraftMarketTradeEvent e, string module) => new()
    {
        Module = module,
        ClaimId = ulong.Parse(e.ClaimId),
        ListingId = ulong.Parse(e.Id),
        IsBuyOrder = e.IsBuyOrder,
        BuyerId = ulong.Parse(e.BuyerId),
        SellerId = ulong.Parse(e.SellerId),
        ItemId = e.ItemId,
        IsCargo = e.IsCargo,
        Quantity = e.Quantity,
        UnitPrice = e.UnitPrice,
        ListingRemainingQuantity = e.ListingRemainingQuantity,
        TimestampMicros = e.TimestampMicros,
    };

    public static ConvergeBarterStallInventoryEvent ToConverge(BitcraftBarterStallInventoryEvent e, string module) => new()
    {
        Module = module,
        ShopId = ulong.Parse(e.Id),
        ClaimId = ulong.Parse(e.ClaimId),
        ActorId = ulong.Parse(e.ActorId),
        Reason = Enum.TryParse<BarterStallInventoryChangeReason>(e.Reason, out var reason)
            ? reason
            : BarterStallInventoryChangeReason.Unknown,
        HasTrade = e.TradeOrderId is not null,
        TradeOrderId = e.TradeOrderId is not null ? ulong.Parse(e.TradeOrderId) : 0,
        TradeAmount = e.TradeAmount ?? 0,
        AddedItems = [.. e.AddedItems.Select(ToConverge)],
        RemovedItems = [.. e.RemovedItems.Select(ToConverge)],
        TreasuryCoinsAdded = e.TreasuryCoinsAdded,
        TreasuryCoinsRemoved = e.TreasuryCoinsRemoved,
        TimestampMicros = e.TimestampMicros,
    };

    // --- Converted straight from the game's row ---

    public static ConvergeExperienceState ToConverge(SpacetimeDB.Types.ExperienceState e, string module) => new()
    {
        EntityId = EntityId.FromULong(e.EntityId),
        Module = module,
        Skills = [.. e.ExperienceStacks.Select(s => new ConvergeExperienceStack { SkillId = s.SkillId, Quantity = s.Quantity })],
    };

    public static ConvergeExperienceGainEvent ToConverge(
        (ulong PlayerId, SpacetimeDB.Types.ExperienceStack Before, SpacetimeDB.Types.ExperienceStack After) e, string module) => new()
    {
        Module = module,
        PlayerId = e.PlayerId,
        SkillId = e.After.SkillId,
        Gained = e.After.Quantity - e.Before.Quantity,
        Total = e.After.Quantity,
    };

    public static ConvergeCraftStepEvent ToConverge(SpacetimeDB.Types.CraftEvent e, string module) => new()
    {
        Module = module,
        PlayerId = e.ActorEntityId,
        CraftId = e.TargetEntityId,
        Progress = e.Progress,
        IsCrit = e.IsCrit,
    };

    public static ConvergeCraftFinishedEvent ToConverge(SpacetimeDB.Types.CraftCompletedEvent e, string module) => new()
    {
        Module = module,
        PlayerId = e.ActorEntityId,
        CraftId = e.ProgressiveActionEntityId,
        RecipeId = e.RecipeId,
        CraftCount = e.CraftCount,
    };

    public static ConvergePlaceableState ToConverge(SpacetimeDB.Types.PlaceableState e, string module) => new()
    {
        EntityId = EntityId.FromULong(e.EntityId),
        Module = module,
        OwnerEntityId = e.OwnerEntityId,
        PlaceableDescriptionId = e.PlaceableId,
    };

    // Keyed by the placeable it is for, not by the timer's own id.
    public static ConvergePlaceableGrowthTimer ToConverge(SpacetimeDB.Types.GrowthTimer e, string module) => new()
    {
        EntityId = EntityId.FromULong(e.EntityId),
        Module = module,
        EndsAtMicros = e.ScheduledAt is SpacetimeDB.ScheduleAt.Time(var at)
            ? at.MicrosecondsSinceUnixEpoch
            : throw new ArgumentException($"The timer of placeable {e.EntityId} has no end"),
    };

    public static ConvergeSatiationState ToConverge(SpacetimeDB.Types.SatiationState e, string module) => new()
    {
        EntityId = EntityId.FromULong(e.EntityId),
        Module = module,
        Satiation = e.Satiation,
    };

    private static ConvergeItemStack ToConverge(BitcraftItemStack s) => new()
    {
        ItemId = s.ItemId,
        Quantity = s.Quantity,
        IsCargo = s.IsCargo,
    };
}
