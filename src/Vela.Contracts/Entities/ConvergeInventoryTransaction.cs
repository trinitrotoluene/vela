using Convergence.Client;

namespace Vela.Contracts.Entities;

// One game transaction that changed what inventories hold, with the other rows it changed that say why.
// A signal (see ConvergeTouchedRow) is sent even when no inventory changed.
//
// Event-only kind: every write targets a single per-module entity, so consume it via
// SubscribeEventsAsync (assert events only) rather than the converged state.
[ConvergenceEntity("InventoryTransaction", EventStream = true)]
public partial struct ConvergeInventoryTransaction : IConvergeEvent<ConvergeInventoryTransaction>
{
    public const int MaxInventories = 256;
    public const int MaxItems = 512;
    public const int MaxRows = 256;

    [Field(0, MaxLength = 128)] public string Module { get; set; }
    // When Vela began to send these: a new value means it restarted or reconnected, and what happened in
    // between was not sent.
    [Field(1)] public long RunStartedAtMicros { get; set; }
    // From 1 in each run, one more with each event, so a gap is a lost event.
    [Field(2)] public ulong Sequence { get; set; }
    [Field(3)] public long ReceivedAtMicros { get; set; }
    // The transaction was too large, or part of it couldn't be read: the arrays aren't whole.
    [Field(4)] public bool Truncated { get; set; }
    // Only those whose items changed.
    [Field(5, MaxCount = MaxInventories)] public ConvergeTouchedInventory[] Inventories { get; set; }
    [Field(6, MaxCount = MaxItems)] public ConvergeItemChange[] Items { get; set; }
    [Field(7, MaxCount = MaxRows)] public ConvergeTouchedRow[] Rows { get; set; }

    public ReadOnlyMemory<byte> EntityId { get; init; }

    public ConvergeInventoryTransaction WithEntityId(ReadOnlyMemory<byte> entityId) => this with { EntityId = entityId };
}

// Op, here and in ConvergeTouchedRow: 0 inserted, 1 updated, 2 deleted, 3 a row of an event table.
[ConvergenceStruct]
public partial struct ConvergeTouchedInventory
{
    // As in ConvergeInventoryState: the inventory's own id, and what locates it.
    [Field(0)] public ulong Id { get; set; }
    [Field(1)] public ulong OwnerId { get; set; }
    [Field(2)] public ulong PlayerOwnerId { get; set; }
    [Field(3)] public int Index { get; set; }
    [Field(4)] public byte Op { get; set; }
}

// What one inventory gained or lost of one item, all its stacks together.
[ConvergenceStruct]
public partial struct ConvergeItemChange
{
    // The inventory's place in Inventories.
    [Field(0)] public int Inventory { get; set; }
    [Field(1)] public int ItemId { get; set; }
    [Field(2)] public bool IsCargo { get; set; }
    [Field(3)] public long Change { get; set; }
}

// Another row the transaction changed, as ids. What they are for each table, 0 where nothing is named:
//
// Table                         Id         OtherId  Number
// extract_event                 player     target   damage
// enemy_despawn_event (signal)  enemy               enemy type
// terraform_progress_state      building            progress
// progressive_action_state      craft      owner    recipe
// passive_craft_state           craft      owner    recipe
// dropped_inventory_state       pile       owner
// market_trade_event (signal)   listing    buyer
// closed_listing_state          listing    owner    item (see IsCargo)
// sell_order_state              listing    owner    item (see IsCargo)
// barter_stall_inventory_event  stall      player
// equipment_state               player
// equipment_preset_state        preset     player
// placeable_state               placeable  player
// building_state                building
// claim_local_state             claim
[ConvergenceStruct]
public partial struct ConvergeTouchedRow
{
    // The game's name for it.
    [Field(0, MaxLength = 48)] public string Table { get; set; }
    [Field(1)] public byte Op { get; set; }
    [Field(2)] public ulong Id { get; set; }
    [Field(3)] public ulong OtherId { get; set; }
    [Field(4)] public int Number { get; set; }
    // Whether Number is a cargo's id, not an item's: the two overlap. False for tables whose Number is no item.
    [Field(5)] public bool IsCargo { get; set; }
}
