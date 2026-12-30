using System.Runtime.InteropServices;
using Microsoft.Extensions.Logging;
using SpacetimeDB;
using SpacetimeDB.Types;
using Vela.Contracts.Entities;

namespace Vela.Services.Impl;

// Gathers what each game transaction did to inventories into one event. One of these belongs to one connection.
//
// The SDK applies a transaction as a whole, however many queries its rows answer: all its row callbacks run,
// then OnTransactionApplied, on one thread. The lists are reused, so a transaction that isn't sent allocates nothing.
internal sealed class InventoryTransactions
{
  private const byte Inserted = 0, Updated = 1, Deleted = 2, Event = 3;
  private static readonly List<Pocket> NoPockets = [];

  private readonly string _module;
  private readonly Action<ConvergeInventoryTransaction> _emit;
  private readonly ILogger _logger;

  private readonly List<ConvergeTouchedInventory> _inventories = [];
  private readonly List<ConvergeItemChange> _items = [];
  private readonly List<ConvergeTouchedRow> _rows = [];
  private bool _signal;
  private bool _failed;

  // Set by Begin, on another thread. The run itself starts between two transactions, so its first is whole.
  private long _begunAtMicros;
  private long _runStartedAtMicros;
  private ulong _sequence;

  public InventoryTransactions(DbConnection conn, string module, Action<ConvergeInventoryTransaction> emit, ILogger logger)
  {
    _module = module;
    _emit = emit;
    _logger = logger;

    var db = conn.Db;
    db.InventoryState.OnInsert += (ctx, row) => AddInventory(ctx, Inserted, row, NoPockets, row.Pockets);
    db.InventoryState.OnUpdate += (ctx, before, row) => AddInventory(ctx, Updated, row, before.Pockets, row.Pockets);
    db.InventoryState.OnDelete += (ctx, row) => AddInventory(ctx, Deleted, row, row.Pockets, NoPockets);

    // What Id, OtherId and Number are for each table. ConvergeTouchedRow tells readers: keep the two alike.
    WatchEvents(db.ExtractEvent, r => (r.ActorEntityId, r.TargetEntityId, r.Damage));
    WatchEvents(db.EnemyDespawnEvent, r => (r.EntityId, 0, (int)r.EnemyType), signal: true);
    Watch(db.TerraformProgressState, r => (r.EntityId, 0, r.Progress));
    Watch(db.ProgressiveActionState, r => (r.EntityId, r.OwnerEntityId, r.RecipeId));
    Watch(db.PassiveCraftState, r => (r.EntityId, r.OwnerEntityId, r.RecipeId));
    Watch(db.DroppedInventoryState, r => (r.EntityId, r.OwnerEntityId, 0));
    WatchEvents(db.MarketTradeEvent, r => (r.ListingEntityId, r.BuyerEntityId, 0), signal: true);
    Watch(db.ClosedListingState, r => (r.EntityId, r.OwnerEntityId, r.ItemStack.ItemId));
    Watch(db.SellOrderState, r => (r.EntityId, r.OwnerEntityId, r.ItemId));
    WatchEvents(db.BarterStallInventoryEvent, r => (r.ShopEntityId, r.ActorEntityId, 0));
    Watch(db.EquipmentState, r => (r.EntityId, 0, 0));
    Watch(db.EquipmentPresetState, r => (r.EntityId, r.PlayerEntityId, 0));
    Watch(db.PlaceableState, r => (r.EntityId, r.OwnerEntityId, 0));
    Watch(db.BuildingState, r => (r.EntityId, 0, 0));
    Watch(db.ClaimLocalState, r => (r.EntityId, 0, 0));

    conn.OnTransactionApplied += End;
  }

  // Until then nothing is gathered: the first load isn't news, and a transaction may be seen in part while
  // queries are still being applied.
  public void Begin() => Volatile.Write(ref _begunAtMicros, Micros(DateTime.UtcNow));

  private void Watch<TRow>(RemoteTableHandle<EventContext, TRow> table, Func<TRow, (ulong Id, ulong OtherId, int Number)> ids)
    where TRow : class, SpacetimeDB.BSATN.IStructuralReadWrite, new()
  {
    var name = table.RemoteTableName;
    table.OnInsert += (ctx, row) => AddRow(ctx, name, Inserted, row, ids);
    table.OnUpdate += (ctx, _, row) => AddRow(ctx, name, Updated, row, ids);
    table.OnDelete += (ctx, row) => AddRow(ctx, name, Deleted, row, ids);
  }

  // A signal is sent even when no inventory changed.
  private void WatchEvents<TRow>(
    RemoteEventTableHandle<EventContext, TRow> table, Func<TRow, (ulong Id, ulong OtherId, int Number)> ids, bool signal = false)
    where TRow : class, SpacetimeDB.BSATN.IStructuralReadWrite, new()
  {
    var name = table.RemoteTableName;
    table.OnInsert += (ctx, row) => AddRow(ctx, name, Event, row, ids, signal);
  }

  private bool Gathers(EventContext ctx) => _runStartedAtMicros != 0 && ctx.Event is Event<Reducer>.Transaction;

  private void AddRow<TRow>(
    EventContext ctx, string table, byte op, TRow row, Func<TRow, (ulong Id, ulong OtherId, int Number)> ids, bool signal = false)
  {
    if (!Gathers(ctx)) return;
    try
    {
      _signal |= signal;
      var (id, otherId, number) = ids(row);
      _rows.Add(new() { Table = table, Op = op, Id = id, OtherId = otherId, Number = number });
    }
    catch (Exception ex)
    {
      Failed(ex);
    }
  }

  private void AddInventory(EventContext ctx, byte op, InventoryState row, List<Pocket> before, List<Pocket> after)
  {
    if (!Gathers(ctx)) return;
    try
    {
      var first = _items.Count;
      for (var i = 0; i < Math.Max(before.Count, after.Count); i++)
      {
        var was = i < before.Count ? before[i].Contents : null;
        var now = i < after.Count ? after[i].Contents : null;
        if (was is not null && now is not null
            && was.ItemId == now.ItemId && was.ItemType == now.ItemType && was.Quantity == now.Quantity) continue;
        if (was is not null) AddItem(first, was, -(long)was.Quantity);
        if (now is not null) AddItem(first, now, now.Quantity);
      }

      // What was only sorted, split or worn is no change.
      for (var i = _items.Count - 1; i >= first; i--)
        if (_items[i].Change == 0) _items.RemoveAt(i);
      if (_items.Count == first) return;

      _inventories.Add(new()
      {
        Id = row.EntityId,
        OwnerId = row.OwnerEntityId,
        PlayerOwnerId = row.PlayerOwnerEntityId,
        Index = row.InventoryIndex,
        Op = op,
      });
    }
    catch (Exception ex)
    {
      Failed(ex);
    }
  }

  // Adds to the line that this inventory, whose lines begin at first, has for the item.
  private void AddItem(int first, ItemStack stack, long change)
  {
    var isCargo = stack.ItemType == ItemType.Cargo;
    foreach (ref var line in CollectionsMarshal.AsSpan(_items)[first..])
    {
      if (line.ItemId != stack.ItemId || line.IsCargo != isCargo) continue;
      line.Change += change;
      return;
    }
    _items.Add(new() { Inventory = _inventories.Count, ItemId = stack.ItemId, IsCargo = isCargo, Change = change });
  }

  // The SDK skips a table's remaining handlers when one throws, so nothing may leave these.
  private void Failed(Exception ex)
  {
    _failed = true;
    _logger.LogError(ex, "Error gathering an inventory transaction");
  }

  private void End(DateTime receivedAt)
  {
    try
    {
      if (_inventories.Count > 0 || _signal || _failed)
        _emit(Build(receivedAt));
    }
    catch (Exception ex)
    {
      _logger.LogError(ex, "Error sending an inventory transaction");
    }
    finally
    {
      _inventories.Clear();
      _items.Clear();
      _rows.Clear();
      _signal = _failed = false;
      _runStartedAtMicros = Volatile.Read(ref _begunAtMicros);
    }
  }

  private ConvergeInventoryTransaction Build(DateTime receivedAt)
  {
    var sequence = ++_sequence;
    var truncated = _failed
      | Cap(_inventories, ConvergeInventoryTransaction.MaxInventories)
      | Cap(_items, ConvergeInventoryTransaction.MaxItems)
      | Cap(_rows, ConvergeInventoryTransaction.MaxRows);
    // No item of an inventory that was left out.
    if (truncated) _items.RemoveAll(i => i.Inventory >= _inventories.Count);

    return new()
    {
      Module = _module,
      RunStartedAtMicros = _runStartedAtMicros,
      Sequence = sequence,
      ReceivedAtMicros = Micros(receivedAt),
      Truncated = truncated,
      Inventories = [.. _inventories],
      Items = [.. _items],
      Rows = [.. _rows],
    };
  }

  private static bool Cap<T>(List<T> list, int max)
  {
    if (list.Count <= max) return false;
    list.RemoveRange(max, list.Count - max);
    return true;
  }

  private static long Micros(DateTime utc) => (utc - DateTime.UnixEpoch).Ticks / TimeSpan.TicksPerMicrosecond;
}
