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

    // What the fields are for each table. ConvergeTouchedRow tells readers: keep the two alike.
    WatchEvents(db.ExtractEvent, r => new() { Id = r.ActorEntityId, OtherId = r.TargetEntityId, Number = r.Damage });
    WatchEvents(db.EnemyDespawnEvent, r => new() { Id = r.EntityId, Number = (int)r.EnemyType }, signal: true);
    Watch(db.TerraformProgressState, r => new() { Id = r.EntityId, Number = r.Progress });
    Watch(db.ProgressiveActionState, r => new() { Id = r.EntityId, OtherId = r.OwnerEntityId, Number = r.RecipeId });
    Watch(db.PassiveCraftState, r => new() { Id = r.EntityId, OtherId = r.OwnerEntityId, Number = r.RecipeId });
    Watch(db.DroppedInventoryState, r => new() { Id = r.EntityId, OtherId = r.OwnerEntityId });
    WatchEvents(db.MarketTradeEvent, r => new() { Id = r.ListingEntityId, OtherId = r.BuyerEntityId }, signal: true);
    Watch(db.ClosedListingState, r => new() { Id = r.EntityId, OtherId = r.OwnerEntityId, Number = r.ItemStack.ItemId, IsCargo = r.ItemStack.ItemType == ItemType.Cargo });
    Watch(db.SellOrderState, r => new() { Id = r.EntityId, OtherId = r.OwnerEntityId, Number = r.ItemId, IsCargo = r.ItemType == (int)ItemType.Cargo });
    WatchEvents(db.BarterStallInventoryEvent, r => new() { Id = r.ShopEntityId, OtherId = r.ActorEntityId });
    Watch(db.EquipmentState, r => new() { Id = r.EntityId });
    Watch(db.EquipmentPresetState, r => new() { Id = r.EntityId, OtherId = r.PlayerEntityId });
    Watch(db.PlaceableState, r => new() { Id = r.EntityId, OtherId = r.OwnerEntityId });
    Watch(db.BuildingState, r => new() { Id = r.EntityId });
    Watch(db.ClaimLocalState, r => new() { Id = r.EntityId });

    conn.OnTransactionApplied += End;
  }

  // Until then nothing is gathered: the first load isn't news, and a transaction may be seen in part while
  // queries are still being applied.
  public void Begin() => Volatile.Write(ref _begunAtMicros, Micros(DateTime.UtcNow));

  private void Watch<TRow>(RemoteTableHandle<EventContext, TRow> table, Func<TRow, ConvergeTouchedRow> convert)
    where TRow : class, SpacetimeDB.BSATN.IStructuralReadWrite, new()
  {
    var name = table.RemoteTableName;
    table.OnInsert += (ctx, row) => AddRow(ctx, name, Inserted, row, convert);
    table.OnUpdate += (ctx, _, row) => AddRow(ctx, name, Updated, row, convert);
    table.OnDelete += (ctx, row) => AddRow(ctx, name, Deleted, row, convert);
  }

  // A signal is sent even when no inventory changed.
  private void WatchEvents<TRow>(
    RemoteEventTableHandle<EventContext, TRow> table, Func<TRow, ConvergeTouchedRow> convert, bool signal = false)
    where TRow : class, SpacetimeDB.BSATN.IStructuralReadWrite, new()
  {
    var name = table.RemoteTableName;
    table.OnInsert += (ctx, row) => AddRow(ctx, name, Event, row, convert, signal);
  }

  private bool Gathers(EventContext ctx) => _runStartedAtMicros != 0 && ctx.Event is Event<Reducer>.Transaction;

  private void AddRow<TRow>(
    EventContext ctx, string table, byte op, TRow row, Func<TRow, ConvergeTouchedRow> convert, bool signal = false)
  {
    if (!Gathers(ctx)) return;
    try
    {
      _signal |= signal;
      var touched = convert(row) with { Table = table, Op = op };
      // Signals go first, so that a cap doesn't leave them out.
      if (signal) _rows.Insert(0, touched);
      else _rows.Add(touched);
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
