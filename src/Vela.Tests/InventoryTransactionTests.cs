using System.Collections;
using System.Reflection;
using Microsoft.Extensions.Logging.Abstractions;
using SpacetimeDB.BSATN;
using SpacetimeDB.ClientApi;
using SpacetimeDB.Types;
using Vela.Contracts.Entities;
using Vela.Services.Impl;
using Xunit;

namespace Vela.Tests;

// Messages go through the SDK as the game's do, so these also hold for its patch and for a new SDK version.
public class InventoryTransactionTests
{
    private readonly DbConnection _conn = new();
    private readonly List<ConvergeInventoryTransaction> _sent = [];
    private readonly InventoryTransactions _transactions;
    private bool _failNext;

    public InventoryTransactionTests() => _transactions = new(_conn, "test-0", t =>
    {
        if (_failNext)
        {
            _failNext = false;
            throw new InvalidOperationException();
        }
        _sent.Add(t);
    }, NullLogger.Instance);

    [Fact]
    public void OneTransaction_InSeveralQuerySets_IsOneEvent()
    {
        var bag = Inventory(1, owner: 9, (10, 5, false));
        var pile = Inventory(2, owner: 2, (10, 1, false), (10, 2, true));
        Start(bag);
        var fuller = Inventory(1, owner: 9, (10, 7, false), (11, 1, false));

        Tick([
            [Rows("inventory_state", [fuller, pile], [bag])],
            [Events("extract_event", new ExtractEvent(9, 77, 12, false))],
            [Rows("dropped_inventory_state", [new DroppedInventoryState(2, 9, 0)])],
        ]);

        var t = Assert.Single(_sent);
        Assert.Equal(("test-0", 1UL, false), (t.Module, t.Sequence, t.Truncated));
        Assert.True(t.RunStartedAtMicros > 0 && t.ReceivedAtMicros > 0);
        int bagAt = Array.FindIndex(t.Inventories, i => i.Id == 1), pileAt = Array.FindIndex(t.Inventories, i => i.Id == 2);
        Assert.Equal((9UL, (byte)1), (t.Inventories[bagAt].OwnerId, t.Inventories[bagAt].Op));
        Assert.Equal((2UL, (byte)0), (t.Inventories[pileAt].OwnerId, t.Inventories[pileAt].Op));
        Assert.Equal(
            new[] { (bagAt, 10, false, 2L), (bagAt, 11, false, 1L), (pileAt, 10, false, 1L), (pileAt, 10, true, 2L) }.Order(),
            t.Items.Select(i => (i.Inventory, i.ItemId, i.IsCargo, i.Change)).Order());
        Assert.Equal(
            [("dropped_inventory_state", (byte)0, 2UL, 9UL, 0), ("extract_event", (byte)3, 9UL, 77UL, 12)],
            t.Rows.Select(r => (r.Table, r.Op, r.Id, r.OtherId, r.Number)).Order());
    }

    [Fact]
    public void TwoTransactionsInOneFrame_AreTwoEvents()
    {
        var one = Inventory(1, owner: 9, (10, 1, false));
        var two = Inventory(1, owner: 9, (10, 2, false));
        var four = Inventory(1, owner: 9, (10, 4, false));
        Start(one);

        Tick([[Rows("inventory_state", [two], [one])]], [[Rows("inventory_state", [four], [two])]]);

        Assert.Equal([(1UL, 1L), (2UL, 2L)], _sent.Select(t => (t.Sequence, Assert.Single(t.Items).Change)));
    }

    [Fact]
    public void SortingSplittingAndWear_SendNothing()
    {
        var bag = Inventory(1, owner: 9, (10, 5, false), (11, 1, false));
        var sorted = Inventory(1, owner: 9, (11, 1, false), (10, 2, false), (10, 3, false));
        sorted.Pockets[0].Contents!.Durability = 7;
        Start(bag);

        Tick([[Rows("inventory_state", [sorted], [bag])], [Events("extract_event", new ExtractEvent(9, 77, 12, false))]]);

        Assert.Empty(_sent);
    }

    [Fact]
    public void AKill_IsSentAlone()
    {
        Start();

        Tick([[Events("enemy_despawn_event", new EnemyDespawnEvent { EntityId = 5, EnemyType = EnemyType.DistractedOx, Location = new(), Destination = new() })]]);

        var t = Assert.Single(_sent);
        Assert.Empty(t.Inventories);
        var kill = Assert.Single(t.Rows);
        Assert.Equal(("enemy_despawn_event", 5UL, (int)EnemyType.DistractedOx), (kill.Table, kill.Id, kill.Number));
    }

    [Fact]
    public void ARun_StartsWithAWholeTransaction_AfterBegin()
    {
        Tick([[Rows("inventory_state", [Inventory(1, owner: 9, (10, 1, false))])]]);
        // Begins while a transaction is being applied.
        _conn.Db.InventoryState.OnInsert += (_, _) => _transactions.Begin();
        Tick([[Rows("inventory_state", [Inventory(2, owner: 9, (10, 1, false))])]]);
        Assert.Empty(_sent);

        Tick([[Rows("inventory_state", [Inventory(3, owner: 9, (10, 1, false))])]]);
        Assert.Equal((1UL, 3UL), (_sent.Single().Sequence, _sent.Single().Inventories.Single().Id));
    }

    [Fact]
    public void PastACap_ItSaysSo()
    {
        Start();
        var stacks = Enumerable.Range(1, ConvergeInventoryTransaction.MaxItems + 1).Select(i => (i, 1, false)).ToArray();

        Tick([[Rows("inventory_state", [Inventory(1, owner: 9, stacks)])]], [[Rows("inventory_state", [Inventory(2, owner: 9, (10, 1, false))])]]);

        Assert.Equal([(true, ConvergeInventoryTransaction.MaxItems), (false, 1)], _sent.Select(t => (t.Truncated, t.Items.Length)));
    }

    [Fact]
    public void PastTheCapOfRows_TheSignalStays()
    {
        Start();
        var buildings = Enumerable.Range(1, ConvergeInventoryTransaction.MaxRows + 1)
            .Select(i => new BuildingState { EntityId = (ulong)i }).ToArray();

        Tick([[Rows("building_state", buildings), Events("market_trade_event", new MarketTradeEvent { ListingEntityId = 5, BuyerEntityId = 9 })]]);

        var t = Assert.Single(_sent);
        Assert.Equal((true, ConvergeInventoryTransaction.MaxRows), (t.Truncated, t.Rows.Length));
        Assert.Contains(t.Rows, r => (r.Table, r.Id, r.OtherId) == ("market_trade_event", 5, 9));
    }

    [Fact]
    public void AListing_SaysWhetherItsNumberIsCargo()
    {
        Start();

        Tick([[
            Rows("inventory_state", [Inventory(1, owner: 9, (10, 1, true))]),
            Rows("closed_listing_state", [
                new ClosedListingState { EntityId = 1, ItemStack = new(10, 1, ItemType.Cargo, null) },
                new ClosedListingState { EntityId = 2, ItemStack = new(10, 1, ItemType.Item, null) },
            ]),
            Rows("sell_order_state", [
                new AuctionListingState { EntityId = 3, ItemId = 10, ItemType = (int)ItemType.Cargo },
                new AuctionListingState { EntityId = 4, ItemId = 10, ItemType = (int)ItemType.Item },
            ]),
        ]]);

        Assert.Equal(
            [(1UL, 10, true), (2UL, 10, false), (3UL, 10, true), (4UL, 10, false)],
            Assert.Single(_sent).Rows.Select(r => (r.Id, r.Number, r.IsCargo)).Order());
    }

    [Fact]
    public void AnEventThatCannotBeSent_LeavesAGap()
    {
        Start();
        _failNext = true;

        Tick([[Rows("inventory_state", [Inventory(1, owner: 9, (10, 1, false))])]], [[Rows("inventory_state", [Inventory(2, owner: 9, (11, 1, false))])]]);

        var t = Assert.Single(_sent);
        Assert.Equal((2UL, 11), (t.Sequence, Assert.Single(t.Items).ItemId));
    }

    // Loads the inventories, then starts a run.
    private void Start(params InventoryState[] inventories)
    {
        _transactions.Begin();
        Tick([[Rows("inventory_state", inventories)]]);
        Assert.Empty(_sent);
    }

    // Receives transactions, each a list of query sets, and applies them all in one frame.
    private void Tick(params TableUpdate[][][] transactions)
    {
        const BindingFlags hidden = BindingFlags.Instance | BindingFlags.NonPublic;
        var sdk = typeof(DbConnection).BaseType!;
        foreach (var sets in transactions)
        {
            var update = new TransactionUpdate([.. sets.Select((tables, i) => new QuerySetUpdate(new((uint)i), [.. tables]))]);
            var bytes = Bytes(w => new ServerMessage.BSATN().Write(w, new ServerMessage.TransactionUpdate(update)));
            sdk.GetMethod("OnMessageReceived", hidden)!.Invoke(_conn, [(byte[])[0, .. bytes], DateTime.UtcNow]);
        }
        var parsed = (ICollection)sdk.GetField("_applyQueue", hidden)!.GetValue(_conn)!;
        Assert.True(SpinWait.SpinUntil(() => parsed.Count == transactions.Length, TimeSpan.FromSeconds(10)));
        _conn.FrameTick();
    }

    private static TableUpdate Rows(string table, IStructuralReadWrite[] inserts, IStructuralReadWrite[]? deletes = null) =>
        new(table, [new TableUpdateRows.PersistentTable(new(RowList(inserts), RowList(deletes ?? [])))]);

    private static TableUpdate Events(string table, params IStructuralReadWrite[] rows) =>
        new(table, [new TableUpdateRows.EventTable(new(RowList(rows)))]);

    private static BsatnRowList RowList(IStructuralReadWrite[] rows) =>
        new(new RowSizeHint.RowOffsets([.. rows.Select(_ => 0UL)]), [.. rows.SelectMany(r => Bytes(r.WriteFields))]);

    private static byte[] Bytes(Action<BinaryWriter> write)
    {
        using var stream = new MemoryStream();
        write(new BinaryWriter(stream));
        return stream.ToArray();
    }

    private static InventoryState Inventory(ulong id, ulong owner, params (int Item, int Quantity, bool Cargo)[] stacks) => new()
    {
        EntityId = id,
        OwnerEntityId = owner,
        Pockets = [.. stacks.Select(s => new Pocket(100, new(s.Item, s.Quantity, s.Cargo ? ItemType.Cargo : ItemType.Item, null), false))],
    };
}
