using System.Diagnostics.Metrics;
using System.Reflection;
using Convergence.Client;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using SpacetimeDB;
using SpacetimeDB.Types;
using Vela.Contracts.Entities;
using Vela.Entities;
using Vela.Events;
using Vela.Mappers;
using Vela.Services.Contracts;
using Vela.Services.Impl;
using Xunit;
using ContractReason = Vela.Contracts.Entities.BarterStallInventoryChangeReason;
using SpacetimeReason = SpacetimeDB.Types.BarterStallInventoryChangeReason;

namespace Vela.Tests;

// Mapping and conversion of the SpacetimeDB event tables that are emitted as ConvergeDB event kinds.
public class ConvergeDbEventTests
{
    [Fact]
    public void EventRecords_AreClassifiedAsEventOnly()
    {
        Assert.Contains(typeof(BitcraftMarketTradeEvent), BitcraftEventBase.ConvergeDbEventTypes);
        Assert.Contains(typeof(BitcraftBarterStallInventoryEvent), BitcraftEventBase.ConvergeDbEventTypes);
        Assert.DoesNotContain(typeof(BitcraftMarketTradeEvent), BitcraftEventBase.ConvergeDbTypes);
        Assert.DoesNotContain(typeof(BitcraftBarterStallInventoryEvent), BitcraftEventBase.ConvergeDbTypes);
    }

    // The constructor throws if any [ConvergeDb]/[ConvergeDbEvent] type is mis-wired - the same
    // check that would otherwise only fire at gateway startup.
    [Fact]
    public void Subscriber_DispatcherCoverage_IsComplete() => _ = Subscriber(new RecordingWriter());

    [Fact]
    public void DirectTable_WhoseKindIsNotRegistered_StopsTheRegistration()
    {
        // A writer that registered no kinds.
        var writer = new ConvergeDbWriter(NullLogger<ConvergeDbWriter>.Instance, new StubFatalRestart(), null!);

        Assert.Throws<InvalidOperationException>(() => Subscriber(writer).RegisterAllEventHandlers(new DbConnection()));
    }

    [Fact]
    public void Experience_OnlyAnUpdateIsAGain_OneEventForEachSkillThatWentUp()
    {
        var writer = new RecordingWriter();
        var conn = new DbConnection();
        Subscriber(writer).RegisterAllEventHandlers(conn);
        // Skill 4 fell, skill 5 stayed, and skill 6 wasn't in the row.
        var before = Experience(9, (2, 100), (3, 0), (4, 50), (5, 70));
        var after = Experience(9, (2, 130), (3, 7), (4, 10), (5, 70), (6, 5000));

        // A snapshot, then an arrival from another region.
        Fire(conn, "InvokeInsert", new Event<Reducer>.SubscribeApplied(), before);
        Fire(conn, "InvokeInsert", new Event<Reducer>.Transaction(), before);
        Assert.Empty(writer.Emitted);

        Fire(conn, "InvokeUpdate", new Event<Reducer>.Transaction(), before, after);
        Assert.Equal(
            [("test-0", 9UL, 2, 30, 130), ("test-0", 9UL, 3, 7, 7)],
            writer.Emitted.Cast<ConvergeExperienceGainEvent>().Select(e => (e.Module, e.PlayerId, e.SkillId, e.Gained, e.Total)));
    }

    [Fact]
    public void ExperienceState_FollowsTheRow_AndGoesWithIt()
    {
        var writer = new RecordingWriter();
        var conn = new DbConnection();
        Subscriber(writer).RegisterAllEventHandlers(conn);

        Fire(conn, "InvokeInsert", new Event<Reducer>.Transaction(), Experience(9, (2, 100)));
        Fire(conn, "InvokeUpdate", new Event<Reducer>.Transaction(), Experience(9, (2, 100)), Experience(9, (2, 130), (3, 7)));
        // Leaving for another region deletes the row here.
        Fire(conn, "InvokeDelete", new Event<Reducer>.Transaction(), Experience(9, (2, 130), (3, 7)));

        Assert.Equal([1, 2], writer.Asserted.Cast<ConvergeExperienceState>().Select(e => e.Skills.Length));
        var last = (ConvergeExperienceState)writer.Asserted[1];
        Assert.Equal(("test-0", 3, 7), (last.Module, last.Skills[1].SkillId, last.Skills[1].Quantity));
        Assert.Equal(EntityId.FromULong(9).ToArray(), last.EntityId.ToArray());
        Assert.Equal(EntityId.FromULong(9).ToArray(), Assert.Single(writer.Retracted));
    }

    // Calls the table's handlers as the SDK does when it applies a message.
    private static void Fire(DbConnection conn, string invoke, Event<Reducer> evt, params object[] rows) =>
        Fire(conn, conn.Db.ExperienceState, invoke, evt, rows);

    private static void Fire<TRow>(
        DbConnection conn, RemoteTableHandle<EventContext, TRow> table, string invoke, Event<Reducer> evt, params object[] rows)
        where TRow : class, SpacetimeDB.BSATN.IStructuralReadWrite, new()
    {
        var method = typeof(RemoteTableHandle<EventContext, TRow>)
            .GetMethod(invoke, BindingFlags.Instance | BindingFlags.NonPublic)
            ?? typeof(RemoteTableHandleBase<EventContext, TRow>)
                .GetMethod(invoke, BindingFlags.Instance | BindingFlags.NonPublic);
        method!.Invoke(table, [new EventContext(conn, evt), .. rows]);
    }

    [Fact]
    public void Placeable_AndItsTimer_ShareTheEntityId_AndGoWithTheRows()
    {
        var writer = new RecordingWriter();
        var conn = new DbConnection();
        Subscriber(writer).RegisterAllEventHandlers(conn);
        var placeable = new PlaceableState(EntityId: 5, OwnerEntityId: 9, PlaceableId: 1202652289, DirectionIndex: 3);
        var timer = new GrowthTimer(
            ScheduledId: 77, ScheduledAt: new ScheduleAt.Time(new Timestamp(1_700_000_000_000_000)), EntityId: 5, GrowthRecipeId: 4);

        Fire(conn, conn.Db.PlaceableState, "InvokeInsert", new Event<Reducer>.Transaction(), placeable);
        Fire(conn, conn.Db.PlaceableGrowthTimer, "InvokeInsert", new Event<Reducer>.Transaction(), timer);

        var state = (ConvergePlaceableState)writer.Asserted[0];
        Assert.Equal(("test-0", 9UL, 1202652289), (state.Module, state.OwnerEntityId, state.PlaceableDescriptionId));
        var ends = (ConvergePlaceableGrowthTimer)writer.Asserted[1];
        Assert.Equal(("test-0", 1_700_000_000_000_000), (ends.Module, ends.EndsAtMicros));
        Assert.Equal(EntityId.FromULong(5).ToArray(), state.EntityId.ToArray());
        Assert.Equal(EntityId.FromULong(5).ToArray(), ends.EntityId.ToArray());

        Fire(conn, conn.Db.PlaceableState, "InvokeDelete", new Event<Reducer>.Transaction(), placeable);
        Fire(conn, conn.Db.PlaceableGrowthTimer, "InvokeDelete", new Event<Reducer>.Transaction(), timer);
        Assert.Equal([EntityId.FromULong(5).ToArray(), EntityId.FromULong(5).ToArray()], writer.Retracted);
    }

    [Fact]
    public void CraftEvents_NameTheActor_AndTheCraft()
    {
        var step = ConvergeDbConverters.ToConverge(new CraftEvent(ActorEntityId: 1, TargetEntityId: 2, Progress: 3, IsCrit: true), "m");
        var finished = ConvergeDbConverters.ToConverge(
            new CraftCompletedEvent(ActorEntityId: 1, ProgressiveActionEntityId: 2, BuildingEntityId: 3, RecipeId: 4, CraftCount: 5), "m");

        Assert.Equal(("m", 1UL, 2UL, 3, true), (step.Module, step.PlayerId, step.CraftId, step.Progress, step.IsCrit));
        Assert.Equal(("m", 1UL, 2UL, 4, 5), (finished.Module, finished.PlayerId, finished.CraftId, finished.RecipeId, finished.CraftCount));
    }

    private static ExperienceState Experience(ulong player, params (int Skill, int Quantity)[] stacks) =>
        new(player, [.. stacks.Select(s => new ExperienceStack(s.Skill, s.Quantity))]);

    private static EventSubscriberService Subscriber(IConvergeDbWriter writer) => new(
        NullLogger<EventGatewayService>.Instance,
        Options.Create(new BitcraftServiceOptions { Uri = "", Module = "test-0", AuthToken = "" }),
        new ServiceCollection().AddMetrics().BuildServiceProvider().GetRequiredService<IMeterFactory>(),
        new StubMetricHelpers(),
        writer,
        new StubDescriptorWriter());

    [Fact]
    public void MarketTrade_MapsAndConverts()
    {
        var row = new MarketTradeEvent(
            ClaimEntityId: 1,
            ListingEntityId: 2,
            ListingType: MarketOrderType.BuyOrder,
            BuyerEntityId: 3,
            SellerEntityId: 4,
            ItemId: 5,
            ItemType: ItemType.Cargo,
            Quantity: 6,
            UnitPrice: 7,
            ListingRemainingQuantity: 8,
            Timestamp: new Timestamp(1_700_000_000_000_000));

        var converged = ConvergeDbConverters.ToConverge(new MarketTradeEventMapper().Map(row), "bitcraft-live-3");

        Assert.Equal("bitcraft-live-3", converged.Module);
        Assert.Equal(1UL, converged.ClaimId);
        Assert.Equal(2UL, converged.ListingId);
        Assert.True(converged.IsBuyOrder);
        Assert.Equal(3UL, converged.BuyerId);
        Assert.Equal(4UL, converged.SellerId);
        Assert.Equal(5, converged.ItemId);
        Assert.True(converged.IsCargo);
        Assert.Equal(6, converged.Quantity);
        Assert.Equal(7, converged.UnitPrice);
        Assert.Equal(8, converged.ListingRemainingQuantity);
        Assert.Equal(1_700_000_000_000_000, converged.TimestampMicros);
    }

    [Fact]
    public void BarterStall_WithTrade_MapsAndConverts()
    {
        var row = BarterRow(tradeOrderId: 40, tradeAmount: 2);

        var converged = ConvergeDbConverters.ToConverge(new BarterStallInventoryEventMapper().Map(row), "m");

        Assert.Equal(10UL, converged.ShopId);
        Assert.Equal(20UL, converged.ClaimId);
        Assert.Equal(30UL, converged.ActorId);
        Assert.Equal(ContractReason.Sale, converged.Reason);
        Assert.True(converged.HasTrade);
        Assert.Equal(40UL, converged.TradeOrderId);
        Assert.Equal(2, converged.TradeAmount);
        var added = Assert.Single(converged.AddedItems);
        Assert.Equal((100, 1, false), (added.ItemId, added.Quantity, added.IsCargo));
        var removed = Assert.Single(converged.RemovedItems);
        Assert.Equal((200, 3, true), (removed.ItemId, removed.Quantity, removed.IsCargo));
        Assert.Equal(50, converged.TreasuryCoinsAdded);
        Assert.Equal(60, converged.TreasuryCoinsRemoved);
        Assert.Equal(42, converged.TimestampMicros);
    }

    [Fact]
    public void BarterStall_WithoutTrade_ZeroesTradeFields()
    {
        var converged = ConvergeDbConverters.ToConverge(
            new BarterStallInventoryEventMapper().Map(BarterRow(tradeOrderId: null, tradeAmount: null)), "m");

        Assert.False(converged.HasTrade);
        Assert.Equal(0UL, converged.TradeOrderId);
        Assert.Equal(0, converged.TradeAmount);
    }

    [Fact]
    public void BarterStall_UnknownReason_FallsBackToUnknown()
    {
        var mapped = new BarterStallInventoryEventMapper().Map(BarterRow(tradeOrderId: null, tradeAmount: null))
            with { Reason = "SomethingNew" };

        Assert.Equal(ContractReason.Unknown, ConvergeDbConverters.ToConverge(mapped, "m").Reason);
    }

    [Fact]
    public void BarterStall_EveryReason_HasAContractValue()
    {
        // A new SpacetimeDB reason must be added to the contract enum, or it silently becomes Unknown.
        foreach (var name in Enum.GetNames<SpacetimeReason>())
            Assert.True(Enum.TryParse<ContractReason>(name, out _), $"Contract enum is missing reason '{name}'");
    }

    private static BarterStallInventoryEvent BarterRow(ulong? tradeOrderId, int? tradeAmount) => new(
        ShopEntityId: 10,
        ClaimEntityId: 20,
        ActorEntityId: 30,
        Reason: SpacetimeReason.Sale,
        TradeOrderEntityId: tradeOrderId,
        TradeAmount: tradeAmount,
        AddedItems: [new SpacetimeDB.Types.ItemStack(100, 1, ItemType.Item, null)],
        RemovedItems: [new SpacetimeDB.Types.ItemStack(200, 3, ItemType.Cargo, 9)],
        TreasuryCoinsAdded: 50,
        TreasuryCoinsRemoved: 60,
        Timestamp: new Timestamp(42));

    private sealed class RecordingWriter : IConvergeDbWriter
    {
        public List<object> Emitted { get; } = [];
        public List<object> Asserted { get; } = [];
        public List<byte[]> Retracted { get; } = [];

        public Task EmitAsync<T>(T evt) where T : struct, IConvergenceEntity<T>, IConvergeEvent<T>
        {
            Emitted.Add(evt);
            return Task.CompletedTask;
        }

        public Task AssertAsync<T>(T entity, EntityMetadata? metadata) where T : struct, IConvergenceEntity<T>
        {
            Asserted.Add(entity);
            return Task.CompletedTask;
        }

        public Task RetractAsync<T>(ReadOnlyMemory<byte> entityId, EntityMetadata? metadata) where T : struct, IConvergenceEntity<T>
        {
            Retracted.Add(entityId.ToArray());
            return Task.CompletedTask;
        }

        public KindHandle<T> GetKind<T>() where T : struct, IConvergenceEntity<T> => null!;

        public Task InitializeAsync(CancellationToken ct) => throw new NotSupportedException();
        public Task FlushPendingAsync(CancellationToken ct) => throw new NotSupportedException();
        public Task EpochAsync(Func<Task> body) => throw new NotSupportedException();
        public Task BeginEpochAsync(CancellationToken ct) => throw new NotSupportedException();
        public Task EndEpochAsync(CancellationToken ct) => throw new NotSupportedException();
        public ConvergenceBatch Batch() => throw new NotSupportedException();
    }

    private sealed class StubMetricHelpers : IMetricHelpers
    {
        public string ServiceName => "test";
    }

    private sealed class StubFatalRestart : IFatalRestart
    {
        public void Trigger(string reason) { }
    }

    private sealed class StubDescriptorWriter : IDescriptorDbWriter
    {
        public Task PopulateAsync(Type entityType, IReadOnlyList<BitcraftEventBase> entities) => Task.CompletedTask;
        public void EnqueueUpsert<T>(T entity) where T : BitcraftEventBase { }
        public void EnqueueDelete<T>(T entity) where T : BitcraftEventBase { }
    }
}
