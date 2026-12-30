using System.Diagnostics;
using System.Diagnostics.Metrics;
using System.Reflection;
using Convergence.Client;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SpacetimeDB;
using SpacetimeDB.Types;
using Vela.Contracts.Entities;
using Vela.Entities;
using Vela.Events;
using Vela.Mappers;
using Vela.Services.Contracts;
using Vela.Services.Impl;

public class EventSubscriberService : IEventSubscriber
{
  private readonly Counter<long> _eventCounter;
  private readonly Counter<long> _snapshotEntityCounter;
  private readonly Histogram<double> _snapshotDuration;
  private readonly Counter<long> _transactionItemCounter;
  private readonly Counter<long> _transactionTruncatedCounter;
  private readonly Histogram<double> _transactionDelay;
  private readonly ILogger<EventGatewayService> _logger;
  private readonly IConvergeDbWriter _convergeWriter;
  private readonly IDescriptorDbWriter _descriptorWriter;
  private readonly List<object> _eventMappings;
  private readonly IOptions<BitcraftServiceOptions> _options;
  private readonly Dictionary<Type, Func<BitcraftEventBase, string, Task>> _assertDispatchers;
  private readonly Dictionary<Type, Func<BitcraftEventBase, string, Task>> _retractDispatchers;
  private readonly Dictionary<Type, Func<ConvergenceBatch, BitcraftEventBase, string, Task>> _batchAssertDispatchers;
  private readonly Dictionary<Type, Func<BitcraftEventBase, string, Task>> _emitDispatchers;

  // Streaming snapshot state.
  // Dynamic (ConvergeDB) rows are written directly into a rolled-over ConvergenceBatch under
  // a single open epoch. Descriptor (Postgres) rows are still buffered per-type because
  // DescriptorDbWriter.PopulateAsync needs the full set in one transaction (advisory lock +
  // bulk upsert + prune-not-in-set). Descriptor volume is small so the buffer cost is trivial.
  private readonly object _streamLock = new();
  private bool _streamingActive;
  private ConvergenceBatch? _streamBatch;
  private int _streamBufferedRows;
  private long _streamTotalRows;
  // By the name vela_event_published has the type under.
  private Dictionary<string, long> _streamTypeCounts = new();
  private Dictionary<Type, Dictionary<string, BitcraftEventBase>> _descriptorBuffer = new();
  private Stopwatch? _streamStopwatch;
  private const int FlushThresholdRows = 10_000;

  // The current connection's. Null when they aren't sent.
  private InventoryTransactions? _inventoryTransactions;

  public EventSubscriberService(
    ILogger<EventGatewayService> logger,
    IOptions<BitcraftServiceOptions> options,
    IMeterFactory metricsFactory,
    IMetricHelpers metricHelpers,
    IConvergeDbWriter convergeWriter,
    IDescriptorDbWriter descriptorWriter)
  {
    _logger = logger;
    _options = options;
    _convergeWriter = convergeWriter;
    _descriptorWriter = descriptorWriter;

    _eventMappings = LoadMappings();
    var metrics = metricsFactory.Create("Vela", null, [
      new("service", metricHelpers.ServiceName)
    ]);

    _eventCounter = metrics.CreateCounter<long>("vela_event_published");
    _snapshotEntityCounter = metrics.CreateCounter<long>("vela_snapshot_entities",
      description: "Entities loaded during snapshot operations, by type");
    _snapshotDuration = metrics.CreateHistogram<double>("vela_snapshot_duration_seconds",
      unit: "s", description: "Time taken to snapshot and populate base caches");
    _transactionItemCounter = metrics.CreateCounter<long>("vela_inventory_transaction_items",
      description: "Item changes sent in inventory transactions");
    _transactionTruncatedCounter = metrics.CreateCounter<long>("vela_inventory_transaction_truncated",
      description: "Inventory transactions sent incomplete");
    _transactionDelay = metrics.CreateHistogram<double>("vela_inventory_transaction_delay_seconds",
      unit: "s", description: "Time from receiving a transaction to buffering its event, which the same tick flushes",
      advice: new InstrumentAdvice<double>
      {
        HistogramBucketBoundaries = [0.001, 0.0025, 0.005, 0.01, 0.025, 0.05, 0.1, 0.25, 0.5, 1, 5],
      });

    _assertDispatchers = BuildAssertDispatchers();
    _retractDispatchers = BuildRetractDispatchers();
    _batchAssertDispatchers = BuildBatchAssertDispatchers();
    _emitDispatchers = BuildEmitDispatchers();

    ValidateConvergeDbDispatcherCoverage();
  }

  private void ValidateConvergeDbDispatcherCoverage()
  {
    var missing = new List<string>();
    foreach (var type in BitcraftEventBase.ConvergeDbTypes)
    {
      var gaps = new List<string>();
      if (!_assertDispatchers.ContainsKey(type)) gaps.Add("assert");
      if (!_retractDispatchers.ContainsKey(type)) gaps.Add("retract");
      if (!_batchAssertDispatchers.ContainsKey(type)) gaps.Add("batch-assert");
      if (gaps.Count > 0)
        missing.Add($"{type.Name} missing: {string.Join(", ", gaps)}");
    }

    foreach (var type in BitcraftEventBase.ConvergeDbEventTypes)
    {
      if (!_emitDispatchers.ContainsKey(type))
        missing.Add($"{type.Name} missing: emit");
      if (_assertDispatchers.ContainsKey(type) || _retractDispatchers.ContainsKey(type) || _batchAssertDispatchers.ContainsKey(type))
        missing.Add($"{type.Name} is [ConvergeDbEvent] but wired into the state dispatcher maps");
    }

    if (missing.Count > 0)
      throw new InvalidOperationException(
        "EventSubscriberService dispatcher coverage gap - every [ConvergeDb] type must be wired into the assert, retract and batch-assert maps, "
        + "and every [ConvergeDbEvent] type into the emit map only:\n  "
        + string.Join("\n  ", missing));
  }

  private Dictionary<Type, Func<BitcraftEventBase, string, Task>> BuildAssertDispatchers()
  {
    return new Dictionary<Type, Func<BitcraftEventBase, string, Task>>
    {
      [typeof(BitcraftBuildingState)] = async (e, m) =>
        await _convergeWriter.AssertAsync(ConvergeDbConverters.ToConverge((BitcraftBuildingState)e, m)),
      [typeof(BitcraftBuildingNicknameState)] = async (e, m) =>
        await _convergeWriter.AssertAsync(ConvergeDbConverters.ToConverge((BitcraftBuildingNicknameState)e, m)),
      [typeof(BitcraftClaimState)] = async (e, m) =>
        await _convergeWriter.AssertAsync(ConvergeDbConverters.ToConverge((BitcraftClaimState)e, m)),
      [typeof(BitcraftClaimLocalState)] = async (e, m) =>
        await _convergeWriter.AssertAsync(ConvergeDbConverters.ToConverge((BitcraftClaimLocalState)e, m)),
      [typeof(BitcraftClaimTechState)] = async (e, m) =>
        await _convergeWriter.AssertAsync(ConvergeDbConverters.ToConverge((BitcraftClaimTechState)e, m)),
      [typeof(BitcraftEmpireState)] = async (e, m) =>
        await _convergeWriter.AssertAsync(ConvergeDbConverters.ToConverge((BitcraftEmpireState)e, m)),
      [typeof(BitcraftEmpireNodeState)] = async (e, m) =>
        await _convergeWriter.AssertAsync(ConvergeDbConverters.ToConverge((BitcraftEmpireNodeState)e, m)),
      [typeof(BitcraftEmpireNodeSiegeState)] = async (e, m) =>
        await _convergeWriter.AssertAsync(ConvergeDbConverters.ToConverge((BitcraftEmpireNodeSiegeState)e, m)),
      [typeof(BitcraftUserState)] = async (e, m) =>
        await _convergeWriter.AssertAsync(ConvergeDbConverters.ToConverge((BitcraftUserState)e, m)),
      [typeof(BitcraftUsernameState)] = async (e, m) =>
        await _convergeWriter.AssertAsync(ConvergeDbConverters.ToConverge((BitcraftUsernameState)e, m)),
      [typeof(BitcraftLocationState)] = async (e, m) =>
        await _convergeWriter.AssertAsync(ConvergeDbConverters.ToConverge((BitcraftLocationState)e, m)),
      [typeof(BitcraftProgressiveAction)] = async (e, m) =>
        await _convergeWriter.AssertAsync(ConvergeDbConverters.ToConverge((BitcraftProgressiveAction)e, m)),
      [typeof(BitcraftPublicProgressiveAction)] = async (e, m) =>
        await _convergeWriter.AssertAsync(ConvergeDbConverters.ToConverge((BitcraftPublicProgressiveAction)e, m)),
      [typeof(BitcraftChatMessage)] = async (e, m) =>
        await _convergeWriter.AssertAsync(ConvergeDbConverters.ToConverge((BitcraftChatMessage)e, m)),
      [typeof(BitcraftActionLogState)] = async (e, m) =>
        await _convergeWriter.AssertAsync(ConvergeDbConverters.ToConverge((BitcraftActionLogState)e, m)),
      [typeof(BitcraftAuctionListingState)] = async (e, m) =>
        await _convergeWriter.AssertAsync(ConvergeDbConverters.ToConverge((BitcraftAuctionListingState)e, m)),
      [typeof(BitcraftClosedListingState)] = async (e, m) =>
        await _convergeWriter.AssertAsync(ConvergeDbConverters.ToConverge((BitcraftClosedListingState)e, m)),
      [typeof(BitcraftInventoryState)] = async (e, m) =>
        await _convergeWriter.AssertAsync(ConvergeDbConverters.ToConverge((BitcraftInventoryState)e, m)),
      [typeof(BitcraftBarterStallState)] = async (e, m) =>
        await _convergeWriter.AssertAsync(ConvergeDbConverters.ToConverge((BitcraftBarterStallState)e, m)),
      [typeof(BitcraftTradeOrderState)] = async (e, m) =>
        await _convergeWriter.AssertAsync(ConvergeDbConverters.ToConverge((BitcraftTradeOrderState)e, m)),
      [typeof(BitcraftDimensionDescriptionState)] = async (e, m) =>
        await _convergeWriter.AssertAsync(ConvergeDbConverters.ToConverge((BitcraftDimensionDescriptionState)e, m)),
      [typeof(BitcraftDimensionNetworkState)] = async (e, m) =>
        await _convergeWriter.AssertAsync(ConvergeDbConverters.ToConverge((BitcraftDimensionNetworkState)e, m)),
      [typeof(BitcraftPlayerHousingState)] = async (e, m) =>
        await _convergeWriter.AssertAsync(ConvergeDbConverters.ToConverge((BitcraftPlayerHousingState)e, m)),
      [typeof(BitcraftEquipmentState)] = async (e, m) =>
        await _convergeWriter.AssertAsync(ConvergeDbConverters.ToConverge((BitcraftEquipmentState)e, m)),
      [typeof(BitcraftEquipmentPresetState)] = async (e, m) =>
        await _convergeWriter.AssertAsync(ConvergeDbConverters.ToConverge((BitcraftEquipmentPresetState)e, m)),
      [typeof(BitcraftCharacterStatsState)] = async (e, m) =>
        await _convergeWriter.AssertAsync(ConvergeDbConverters.ToConverge((BitcraftCharacterStatsState)e, m)),
      [typeof(BitcraftDeployableState)] = async (e, m) =>
        await _convergeWriter.AssertAsync(ConvergeDbConverters.ToConverge((BitcraftDeployableState)e, m)),
      [typeof(BitcraftClaimMemberState)] = async (e, m) =>
        await _convergeWriter.AssertAsync(ConvergeDbConverters.ToConverge((BitcraftClaimMemberState)e, m)),
      [typeof(BitcraftEmpireSettlementState)] = async (e, m) =>
        await _convergeWriter.AssertAsync(ConvergeDbConverters.ToConverge((BitcraftEmpireSettlementState)e, m)),
      [typeof(BitcraftSignedInPlayerState)] = async (e, m) =>
        await _convergeWriter.AssertAsync(ConvergeDbConverters.ToConverge((BitcraftSignedInPlayerState)e, m)),
      [typeof(BitcraftPassiveCraft)] = async (e, m) =>
        await _convergeWriter.AssertAsync(ConvergeDbConverters.ToConverge((BitcraftPassiveCraft)e, m)),
      [typeof(BitcraftDroppedInventoryState)] = async (e, m) =>
        await _convergeWriter.AssertAsync(ConvergeDbConverters.ToConverge((BitcraftDroppedInventoryState)e, m)),
      [typeof(BitcraftStaminaState)] = async (e, m) =>
        await _convergeWriter.AssertAsync(ConvergeDbConverters.ToConverge((BitcraftStaminaState)e, m)),
    };
  }

  private Dictionary<Type, Func<BitcraftEventBase, string, Task>> BuildRetractDispatchers()
  {
    // Build retract dispatchers using the same ID construction logic as the converters
    return new Dictionary<Type, Func<BitcraftEventBase, string, Task>>
    {
      [typeof(BitcraftBuildingState)] = async (e, m) =>
        await _convergeWriter.RetractAsync<ConvergeBuildingState>(Convergence.Client.EntityId.FromULong(ulong.Parse(e.Id))),
      [typeof(BitcraftBuildingNicknameState)] = async (e, m) =>
        await _convergeWriter.RetractAsync<ConvergeBuildingNicknameState>(Convergence.Client.EntityId.FromULong(ulong.Parse(e.Id))),
      [typeof(BitcraftClaimState)] = async (e, m) =>
        await _convergeWriter.RetractAsync<ConvergeClaimState>(Convergence.Client.EntityId.FromULong(ulong.Parse(e.Id))),
      [typeof(BitcraftClaimLocalState)] = async (e, m) =>
        await _convergeWriter.RetractAsync<ConvergeClaimLocalState>(Convergence.Client.EntityId.FromULong(ulong.Parse(e.Id))),
      [typeof(BitcraftClaimTechState)] = async (e, m) =>
        await _convergeWriter.RetractAsync<ConvergeClaimTechState>(Convergence.Client.EntityId.FromULong(ulong.Parse(e.Id))),
      [typeof(BitcraftEmpireState)] = async (e, m) =>
        await _convergeWriter.RetractAsync<ConvergeEmpireState>(Convergence.Client.EntityId.FromULong(ulong.Parse(e.Id))),
      [typeof(BitcraftEmpireNodeState)] = async (e, m) =>
        await _convergeWriter.RetractAsync<ConvergeEmpireNodeState>(Convergence.Client.EntityId.FromULong(ulong.Parse(e.Id))),
      [typeof(BitcraftEmpireNodeSiegeState)] = async (e, m) =>
        await _convergeWriter.RetractAsync<ConvergeEmpireNodeSiegeState>(Convergence.Client.EntityId.FromULong(ulong.Parse(e.Id))),
      [typeof(BitcraftUserState)] = async (e, m) =>
        await _convergeWriter.RetractAsync<ConvergeUserState>((ReadOnlyMemory<byte>)Convert.FromHexString(e.Id)),
      [typeof(BitcraftUsernameState)] = async (e, m) =>
        await _convergeWriter.RetractAsync<ConvergeUsernameState>(Convergence.Client.EntityId.FromULong(ulong.Parse(e.Id))),
      [typeof(BitcraftLocationState)] = async (e, m) =>
        await _convergeWriter.RetractAsync<ConvergeLocationState>(Convergence.Client.EntityId.FromULong(ulong.Parse(e.Id))),
      [typeof(BitcraftProgressiveAction)] = async (e, m) =>
        await _convergeWriter.RetractAsync<ConvergeProgressiveAction>(Convergence.Client.EntityId.FromULong(ulong.Parse(e.Id))),
      [typeof(BitcraftPublicProgressiveAction)] = async (e, m) =>
        await _convergeWriter.RetractAsync<ConvergePublicProgressiveAction>(Convergence.Client.EntityId.FromULong(ulong.Parse(e.Id))),
      [typeof(BitcraftChatMessage)] = async (e, m) =>
        await _convergeWriter.RetractAsync<ConvergeChatMessage>(Convergence.Client.EntityId.FromULong(ulong.Parse(e.Id))),
      [typeof(BitcraftActionLogState)] = async (e, m) =>
        await _convergeWriter.RetractAsync<ConvergeActionLogState>(Convergence.Client.EntityId.FromULong(ulong.Parse(e.Id))),
      [typeof(BitcraftAuctionListingState)] = async (e, m) =>
        await _convergeWriter.RetractAsync<ConvergeAuctionListingState>(Convergence.Client.EntityId.FromULong(ulong.Parse(e.Id))),
      [typeof(BitcraftClosedListingState)] = async (e, m) =>
        await _convergeWriter.RetractAsync<ConvergeClosedListingState>(Convergence.Client.EntityId.FromULong(ulong.Parse(e.Id))),
      [typeof(BitcraftInventoryState)] = async (e, m) =>
        await _convergeWriter.RetractAsync<ConvergeInventoryState>(Convergence.Client.EntityId.FromULong(ulong.Parse(e.Id))),
      [typeof(BitcraftBarterStallState)] = async (e, m) =>
        await _convergeWriter.RetractAsync<ConvergeBarterStallState>(Convergence.Client.EntityId.FromULong(ulong.Parse(e.Id))),
      [typeof(BitcraftTradeOrderState)] = async (e, m) =>
        await _convergeWriter.RetractAsync<ConvergeTradeOrderState>(Convergence.Client.EntityId.FromULong(ulong.Parse(e.Id))),
      [typeof(BitcraftDimensionDescriptionState)] = async (e, m) =>
        await _convergeWriter.RetractAsync<ConvergeDimensionDescriptionState>(Convergence.Client.EntityId.FromULong(ulong.Parse(e.Id))),
      [typeof(BitcraftDimensionNetworkState)] = async (e, m) =>
        await _convergeWriter.RetractAsync<ConvergeDimensionNetworkState>(Convergence.Client.EntityId.FromULong(ulong.Parse(e.Id))),
      [typeof(BitcraftPlayerHousingState)] = async (e, m) =>
        await _convergeWriter.RetractAsync<ConvergePlayerHousingState>(Convergence.Client.EntityId.FromULong(ulong.Parse(e.Id))),
      [typeof(BitcraftEquipmentState)] = async (e, m) =>
        await _convergeWriter.RetractAsync<ConvergeEquipmentState>(Convergence.Client.EntityId.FromULong(ulong.Parse(e.Id))),
      [typeof(BitcraftEquipmentPresetState)] = async (e, m) =>
        await _convergeWriter.RetractAsync<ConvergeEquipmentPresetState>(Convergence.Client.EntityId.FromULong(ulong.Parse(e.Id))),
      [typeof(BitcraftCharacterStatsState)] = async (e, m) =>
        await _convergeWriter.RetractAsync<ConvergeCharacterStatsState>(Convergence.Client.EntityId.FromULong(ulong.Parse(e.Id))),
      [typeof(BitcraftDeployableState)] = async (e, m) =>
        await _convergeWriter.RetractAsync<ConvergeDeployableState>(Convergence.Client.EntityId.FromULong(ulong.Parse(e.Id))),
      [typeof(BitcraftClaimMemberState)] = async (e, m) =>
        await _convergeWriter.RetractAsync<ConvergeClaimMemberState>(Convergence.Client.EntityId.FromULong(ulong.Parse(e.Id))),
      [typeof(BitcraftEmpireSettlementState)] = async (e, m) =>
        await _convergeWriter.RetractAsync<ConvergeEmpireSettlementState>(Convergence.Client.EntityId.FromULong(ulong.Parse(e.Id))),
      [typeof(BitcraftSignedInPlayerState)] = async (e, m) =>
        await _convergeWriter.RetractAsync<ConvergeSignedInPlayerState>(Convergence.Client.EntityId.FromULong(ulong.Parse(e.Id))),
      [typeof(BitcraftPassiveCraft)] = async (e, m) =>
        await _convergeWriter.RetractAsync<ConvergePassiveCraft>(Convergence.Client.EntityId.FromULong(ulong.Parse(e.Id))),
      [typeof(BitcraftDroppedInventoryState)] = async (e, m) =>
        await _convergeWriter.RetractAsync<ConvergeDroppedInventoryState>(Convergence.Client.EntityId.FromULong(ulong.Parse(e.Id))),
      [typeof(BitcraftStaminaState)] = async (e, m) =>
        await _convergeWriter.RetractAsync<ConvergeStaminaState>(Convergence.Client.EntityId.FromULong(ulong.Parse(e.Id))),
    };
  }

  private Dictionary<Type, Func<ConvergenceBatch, BitcraftEventBase, string, Task>> BuildBatchAssertDispatchers()
  {
    return new Dictionary<Type, Func<ConvergenceBatch, BitcraftEventBase, string, Task>>
    {
      [typeof(BitcraftBuildingState)] = async (batch, e, m) =>
        await batch.AssertAsync(_convergeWriter.GetKind<ConvergeBuildingState>(), ConvergeDbConverters.ToConverge((BitcraftBuildingState)e, m)),
      [typeof(BitcraftBuildingNicknameState)] = async (batch, e, m) =>
        await batch.AssertAsync(_convergeWriter.GetKind<ConvergeBuildingNicknameState>(), ConvergeDbConverters.ToConverge((BitcraftBuildingNicknameState)e, m)),
      [typeof(BitcraftClaimState)] = async (batch, e, m) =>
        await batch.AssertAsync(_convergeWriter.GetKind<ConvergeClaimState>(), ConvergeDbConverters.ToConverge((BitcraftClaimState)e, m)),
      [typeof(BitcraftClaimLocalState)] = async (batch, e, m) =>
        await batch.AssertAsync(_convergeWriter.GetKind<ConvergeClaimLocalState>(), ConvergeDbConverters.ToConverge((BitcraftClaimLocalState)e, m)),
      [typeof(BitcraftClaimTechState)] = async (batch, e, m) =>
        await batch.AssertAsync(_convergeWriter.GetKind<ConvergeClaimTechState>(), ConvergeDbConverters.ToConverge((BitcraftClaimTechState)e, m)),
      [typeof(BitcraftEmpireState)] = async (batch, e, m) =>
        await batch.AssertAsync(_convergeWriter.GetKind<ConvergeEmpireState>(), ConvergeDbConverters.ToConverge((BitcraftEmpireState)e, m)),
      [typeof(BitcraftEmpireNodeState)] = async (batch, e, m) =>
        await batch.AssertAsync(_convergeWriter.GetKind<ConvergeEmpireNodeState>(), ConvergeDbConverters.ToConverge((BitcraftEmpireNodeState)e, m)),
      [typeof(BitcraftEmpireNodeSiegeState)] = async (batch, e, m) =>
        await batch.AssertAsync(_convergeWriter.GetKind<ConvergeEmpireNodeSiegeState>(), ConvergeDbConverters.ToConverge((BitcraftEmpireNodeSiegeState)e, m)),
      [typeof(BitcraftUserState)] = async (batch, e, m) =>
        await batch.AssertAsync(_convergeWriter.GetKind<ConvergeUserState>(), ConvergeDbConverters.ToConverge((BitcraftUserState)e, m)),
      [typeof(BitcraftUsernameState)] = async (batch, e, m) =>
        await batch.AssertAsync(_convergeWriter.GetKind<ConvergeUsernameState>(), ConvergeDbConverters.ToConverge((BitcraftUsernameState)e, m)),
      [typeof(BitcraftLocationState)] = async (batch, e, m) =>
        await batch.AssertAsync(_convergeWriter.GetKind<ConvergeLocationState>(), ConvergeDbConverters.ToConverge((BitcraftLocationState)e, m)),
      [typeof(BitcraftProgressiveAction)] = async (batch, e, m) =>
        await batch.AssertAsync(_convergeWriter.GetKind<ConvergeProgressiveAction>(), ConvergeDbConverters.ToConverge((BitcraftProgressiveAction)e, m)),
      [typeof(BitcraftPublicProgressiveAction)] = async (batch, e, m) =>
        await batch.AssertAsync(_convergeWriter.GetKind<ConvergePublicProgressiveAction>(), ConvergeDbConverters.ToConverge((BitcraftPublicProgressiveAction)e, m)),
      [typeof(BitcraftChatMessage)] = async (batch, e, m) =>
        await batch.AssertAsync(_convergeWriter.GetKind<ConvergeChatMessage>(), ConvergeDbConverters.ToConverge((BitcraftChatMessage)e, m)),
      [typeof(BitcraftActionLogState)] = async (batch, e, m) =>
        await batch.AssertAsync(_convergeWriter.GetKind<ConvergeActionLogState>(), ConvergeDbConverters.ToConverge((BitcraftActionLogState)e, m)),
      [typeof(BitcraftAuctionListingState)] = async (batch, e, m) =>
        await batch.AssertAsync(_convergeWriter.GetKind<ConvergeAuctionListingState>(), ConvergeDbConverters.ToConverge((BitcraftAuctionListingState)e, m)),
      [typeof(BitcraftClosedListingState)] = async (batch, e, m) =>
        await batch.AssertAsync(_convergeWriter.GetKind<ConvergeClosedListingState>(), ConvergeDbConverters.ToConverge((BitcraftClosedListingState)e, m)),
      [typeof(BitcraftInventoryState)] = async (batch, e, m) =>
        await batch.AssertAsync(_convergeWriter.GetKind<ConvergeInventoryState>(), ConvergeDbConverters.ToConverge((BitcraftInventoryState)e, m)),
      [typeof(BitcraftBarterStallState)] = async (batch, e, m) =>
        await batch.AssertAsync(_convergeWriter.GetKind<ConvergeBarterStallState>(), ConvergeDbConverters.ToConverge((BitcraftBarterStallState)e, m)),
      [typeof(BitcraftTradeOrderState)] = async (batch, e, m) =>
        await batch.AssertAsync(_convergeWriter.GetKind<ConvergeTradeOrderState>(), ConvergeDbConverters.ToConverge((BitcraftTradeOrderState)e, m)),
      [typeof(BitcraftDimensionDescriptionState)] = async (batch, e, m) =>
        await batch.AssertAsync(_convergeWriter.GetKind<ConvergeDimensionDescriptionState>(), ConvergeDbConverters.ToConverge((BitcraftDimensionDescriptionState)e, m)),
      [typeof(BitcraftDimensionNetworkState)] = async (batch, e, m) =>
        await batch.AssertAsync(_convergeWriter.GetKind<ConvergeDimensionNetworkState>(), ConvergeDbConverters.ToConverge((BitcraftDimensionNetworkState)e, m)),
      [typeof(BitcraftPlayerHousingState)] = async (batch, e, m) =>
        await batch.AssertAsync(_convergeWriter.GetKind<ConvergePlayerHousingState>(), ConvergeDbConverters.ToConverge((BitcraftPlayerHousingState)e, m)),
      [typeof(BitcraftEquipmentState)] = async (batch, e, m) =>
        await batch.AssertAsync(_convergeWriter.GetKind<ConvergeEquipmentState>(), ConvergeDbConverters.ToConverge((BitcraftEquipmentState)e, m)),
      [typeof(BitcraftEquipmentPresetState)] = async (batch, e, m) =>
        await batch.AssertAsync(_convergeWriter.GetKind<ConvergeEquipmentPresetState>(), ConvergeDbConverters.ToConverge((BitcraftEquipmentPresetState)e, m)),
      [typeof(BitcraftCharacterStatsState)] = async (batch, e, m) =>
        await batch.AssertAsync(_convergeWriter.GetKind<ConvergeCharacterStatsState>(), ConvergeDbConverters.ToConverge((BitcraftCharacterStatsState)e, m)),
      [typeof(BitcraftDeployableState)] = async (batch, e, m) =>
        await batch.AssertAsync(_convergeWriter.GetKind<ConvergeDeployableState>(), ConvergeDbConverters.ToConverge((BitcraftDeployableState)e, m)),
      [typeof(BitcraftClaimMemberState)] = async (batch, e, m) =>
        await batch.AssertAsync(_convergeWriter.GetKind<ConvergeClaimMemberState>(), ConvergeDbConverters.ToConverge((BitcraftClaimMemberState)e, m)),
      [typeof(BitcraftEmpireSettlementState)] = async (batch, e, m) =>
        await batch.AssertAsync(_convergeWriter.GetKind<ConvergeEmpireSettlementState>(), ConvergeDbConverters.ToConverge((BitcraftEmpireSettlementState)e, m)),
      [typeof(BitcraftSignedInPlayerState)] = async (batch, e, m) =>
        await batch.AssertAsync(_convergeWriter.GetKind<ConvergeSignedInPlayerState>(), ConvergeDbConverters.ToConverge((BitcraftSignedInPlayerState)e, m)),
      [typeof(BitcraftPassiveCraft)] = async (batch, e, m) =>
        await batch.AssertAsync(_convergeWriter.GetKind<ConvergePassiveCraft>(), ConvergeDbConverters.ToConverge((BitcraftPassiveCraft)e, m)),
      [typeof(BitcraftDroppedInventoryState)] = async (batch, e, m) =>
        await batch.AssertAsync(_convergeWriter.GetKind<ConvergeDroppedInventoryState>(), ConvergeDbConverters.ToConverge((BitcraftDroppedInventoryState)e, m)),
      [typeof(BitcraftStaminaState)] = async (batch, e, m) =>
        await batch.AssertAsync(_convergeWriter.GetKind<ConvergeStaminaState>(), ConvergeDbConverters.ToConverge((BitcraftStaminaState)e, m)),
    };
  }

  private Dictionary<Type, Func<BitcraftEventBase, string, Task>> BuildEmitDispatchers()
  {
    return new Dictionary<Type, Func<BitcraftEventBase, string, Task>>
    {
      [typeof(BitcraftMarketTradeEvent)] = async (e, m) =>
        await _convergeWriter.EmitAsync(ConvergeDbConverters.ToConverge((BitcraftMarketTradeEvent)e, m)),
      [typeof(BitcraftBarterStallInventoryEvent)] = async (e, m) =>
        await _convergeWriter.EmitAsync(ConvergeDbConverters.ToConverge((BitcraftBarterStallInventoryEvent)e, m)),
    };
  }

  private List<object> LoadMappings()
  {
    var mappings = new List<object>();
    var baseType = typeof(MappedDbEntityBase<,>);

    var assembly = Assembly.GetExecutingAssembly();
    var implementations = assembly.GetTypes()
        .Where(t => !t.IsAbstract
          && t.BaseType != null
          && t.BaseType.IsGenericType
          && t.BaseType.GetGenericTypeDefinition() == baseType
        )
        .ToArray();

    _logger.LogInformation("Found {count} mapping implementations", implementations.Length);

    foreach (var implementation in implementations)
    {
      var instance = Activator.CreateInstance(implementation);
      if (instance != null)
      {
        mappings.Add(instance);
        _logger.LogInformation("Loaded mapping: {type}", implementation.Name);
      }
    }

    return mappings;
  }

  public void RegisterAllEventHandlers(DbConnection conn)
  {
    _logger.LogInformation("Registering OnInsert/OnUpdate/OnDelete handlers for all mapped tables");

    var fields = conn.Db.GetType().GetFields();

    foreach (var mapping in _eventMappings)
    {
      _logger.LogInformation("Configuring subscribers for mapping {mapping}", mapping.GetType().Name);

      var mappingType = mapping.GetType();
      var baseType = mappingType.BaseType;

      if (baseType == null || !baseType.IsGenericType || baseType.GetGenericTypeDefinition() != typeof(MappedDbEntityBase<,>))
      {
        _logger.LogWarning("Mapping {type} does not inherit from MappedDbEntityBase", mappingType.Name);
        continue;
      }

      var mapperGenericArguments = baseType.GetGenericArguments();
      var entityType = mapperGenericArguments[0];
      // Persistent tables derive from RemoteTableHandle<,>, event tables from RemoteEventTableHandle<,>.
      var tableProperties = fields
          .Where(x => (x.FieldType.BaseType?.IsGenericType ?? false)
              && x.FieldType.BaseType.GetGenericTypeDefinition() is var handleType
              && (handleType == typeof(RemoteTableHandle<,>) || handleType == typeof(RemoteEventTableHandle<,>))
              && x.FieldType.BaseType.GenericTypeArguments[1] == entityType);

      var mappedType = mapperGenericArguments[1];

      foreach (var tableProperty in tableProperties)
      {
        _logger.LogInformation("Mapping {tableName}", tableProperty.Name);

        var table = tableProperty.GetValue(conn.Db) ?? throw new Exception("Unable to retrieve Db instance");

        var registerHandlersMethod = typeof(EventSubscriberService)
              .GetMethod(nameof(RegisterEventHandlers), BindingFlags.NonPublic | BindingFlags.Instance)
              !.MakeGenericMethod(entityType, mappedType);

        registerHandlersMethod?.Invoke(this, [table, mapping]);
      }
    }

    // Tables that go only to ConvergeDB, converted straight from the game's row (see CLAUDE.md).
    RegisterEventTable(conn.Db.CraftEvent, ConvergeDbConverters.ToConverge);
    RegisterEventTable(conn.Db.CraftCompletedEvent, ConvergeDbConverters.ToConverge);
    RegisterStateTable(conn.Db.ExperienceState, ConvergeDbConverters.ToConverge);
    RegisterExperienceGains(conn.Db.ExperienceState);
    RegisterStateTable(conn.Db.PlaceableState, ConvergeDbConverters.ToConverge);
    RegisterStateTable(conn.Db.PlaceableGrowthTimer, ConvergeDbConverters.ToConverge);
    RegisterStateTable(conn.Db.SatiationState, ConvergeDbConverters.ToConverge);
    if (_options.Value.InventoryTransactions)
      _inventoryTransactions = new(conn, _options.Value.Module, EmitInventoryTransaction, _logger);

    _logger.LogInformation("Done registering event handlers");
  }

  // Emits each row of an event table as one ConvergeDB event.
  private void RegisterEventTable<TRow, TEvent>(
    RemoteEventTableHandle<EventContext, TRow> table, Func<TRow, string, TEvent> convert)
    where TRow : class, SpacetimeDB.BSATN.IStructuralReadWrite, new()
    where TEvent : struct, IConvergenceEntity<TEvent>, IConvergeEvent<TEvent>
  {
    // Fails here, and so stops the gateway, when the kind is missing from RegisterAllKindsAsync.
    _convergeWriter.GetKind<TEvent>();
    var module = _options.Value.Module;

    table.OnInsert += (ctx, row) =>
    {
      // Anything delivered while a subscription is applied isn't a live event.
      if (ctx.Event is Event<Reducer>.SubscribeApplied) return;
      Emit(row, convert, module);
    };
  }

  // Mirrors a table: one ConvergeDB entity for each row.
  private void RegisterStateTable<TRow, TState>(
    RemoteTableHandle<EventContext, TRow> table, Func<TRow, string, TState> convert)
    where TRow : class, SpacetimeDB.BSATN.IStructuralReadWrite, new()
    where TState : struct, IConvergenceEntity<TState>
  {
    var kind = _convergeWriter.GetKind<TState>();
    var module = _options.Value.Module;

    void Assert(EventContext ctx, TRow row)
    {
      try
      {
        if (ctx.Event is Event<Reducer>.SubscribeApplied)
        {
          if (StreamingBatch() is not { } batch) return;
          batch.AssertAsync(kind, convert(row, module)).AsTask().GetAwaiter().GetResult();
          CountStreamedRow(TState.KindName);
          return;
        }
        CountEvent(TState.KindName, delete: false);
        _convergeWriter.AssertAsync(convert(row, module)).GetAwaiter().GetResult();
      }
      catch (Exception ex)
      {
        _logger.LogError(ex, "Error publishing {Type}", TState.KindName);
      }
    }

    table.OnInsert += (ctx, row) => Assert(ctx, row);
    table.OnUpdate += (ctx, _, row) => Assert(ctx, row);
    table.OnDelete += (ctx, row) =>
    {
      try
      {
        // As in RegisterEventHandlers: the snapshot already leaves out what is gone.
        if (ctx.Event is Event<Reducer>.SubscribeApplied) return;
        CountEvent(TState.KindName, delete: true);
        _convergeWriter.RetractAsync<TState>(convert(row, module).EntityId).GetAwaiter().GetResult();
      }
      catch (Exception ex)
      {
        _logger.LogError(ex, "Error retracting {Type}", TState.KindName);
      }
    };
  }

  private void CountEvent(string type, bool delete) =>
    _eventCounter.Add(1, new TagList { { "type", type }, { "delete", delete } });

  // Only an update is a gain. A snapshot and an arrival from another region insert the row with all
  // the experience the player has. What raised a skill isn't in the row, so a player restoring stored
  // skills (the game takes the higher of the two) is a gain like any other.
  private void RegisterExperienceGains(RemoteTableHandle<EventContext, ExperienceState> table)
  {
    _convergeWriter.GetKind<ConvergeExperienceGainEvent>();
    var module = _options.Value.Module;

    table.OnUpdate += (_, before, after) =>
    {
      foreach (var stack in after.ExperienceStacks)
      {
        // A skill the row didn't have can only come from a restore: every player starts with all of
        // them, at 0. With no earlier total there is nothing to tell a gain from, so none is sent.
        foreach (var old in before.ExperienceStacks)
        {
          if (old.SkillId != stack.SkillId) continue;
          if (stack.Quantity > old.Quantity)
            Emit((after.EntityId, old, stack), ConvergeDbConverters.ToConverge, module);
          break;
        }
      }
    };
  }

  public void BeginInventoryTransactions() => _inventoryTransactions?.Begin();

  private void EmitInventoryTransaction(ConvergeInventoryTransaction transaction)
  {
    Emit(transaction, (t, _) => t, transaction.Module);
    _transactionItemCounter.Add(transaction.Items.Length);
    if (transaction.Truncated) _transactionTruncatedCounter.Add(1);
    var receivedAt = DateTime.UnixEpoch.AddMicroseconds(transaction.ReceivedAtMicros);
    _transactionDelay.Record((DateTime.UtcNow - receivedAt).TotalSeconds);
  }

  private void Emit<TRow, TEvent>(TRow row, Func<TRow, string, TEvent> convert, string module)
    where TEvent : struct, IConvergenceEntity<TEvent>, IConvergeEvent<TEvent>
  {
    try
    {
      CountEvent(TEvent.KindName, delete: false);
      _convergeWriter.EmitAsync(convert(row, module)).GetAwaiter().GetResult();
    }
    catch (Exception ex)
    {
      // As in PublishEvent: log and skip the event.
      _logger.LogError(ex, "Error publishing event for {Type}", TEvent.KindName);
    }
  }

  public void BeginStreamingSnapshot()
  {
    lock (_streamLock)
    {
      if (_streamingActive)
        throw new InvalidOperationException("Streaming snapshot already active");
      _streamBatch = _convergeWriter.Batch();
      _streamBufferedRows = 0;
      _streamTotalRows = 0;
      _streamTypeCounts = new();
      _descriptorBuffer = new();
      _streamStopwatch = Stopwatch.StartNew();
      _streamingActive = true;
    }
    _logger.LogInformation("Streaming snapshot started (flush threshold: {Threshold} rows)", FlushThresholdRows);
  }

  public async Task EndStreamingSnapshotAsync()
  {
    ConvergenceBatch? finalBatch;
    Dictionary<Type, Dictionary<string, BitcraftEventBase>> descriptors;
    Dictionary<string, long> typeCounts;
    Stopwatch? sw;
    long totalRows;
    lock (_streamLock)
    {
      if (!_streamingActive)
        throw new InvalidOperationException("Streaming snapshot is not active");
      finalBatch = _streamBatch;
      descriptors = _descriptorBuffer;
      typeCounts = _streamTypeCounts;
      sw = _streamStopwatch;
      totalRows = _streamTotalRows;
      _streamBatch = null;
      _descriptorBuffer = new();
      _streamTypeCounts = new();
      _streamStopwatch = null;
      _streamingActive = false;
    }

    // Flush the final ConvergeDB batch (auto-flushes on dispose).
    if (finalBatch != null)
      await finalBatch.DisposeAsync();

    // Populate Postgres descriptors. PopulateAsync requires the full per-type set in one
    // transaction (advisory lock + bulk upsert + prune-not-in-set), so these stay buffered.
    foreach (var kvp in descriptors)
    {
      var outputType = kvp.Key;
      var entities = kvp.Value.Values.ToList();
      _logger.LogInformation("Populating PostgreSQL for {Type} with {Count} descriptors", outputType.Name, entities.Count);
      await _descriptorWriter.PopulateAsync(outputType, entities);
      totalRows += entities.Count;
    }

    foreach (var kvp in descriptors)
      typeCounts[kvp.Key.Name] = kvp.Value.Count;

    var perTypeSummary = string.Join(", ",
      typeCounts.OrderByDescending(kv => kv.Value).Select(kv => $"{kv.Key}={kv.Value}"));

    var elapsed = sw?.Elapsed ?? TimeSpan.Zero;
    foreach (var (type, count) in typeCounts)
      _snapshotEntityCounter.Add(count, new TagList { { "type", type } });
    _snapshotDuration.Record(elapsed.TotalSeconds);
    _logger.LogInformation("Snapshot complete: {Count} entities in {Elapsed:F2}s [{PerType}]",
      totalRows, elapsed.TotalSeconds, perTypeSummary);
  }

  // Called from OnInsert/OnUpdate during the SubscribeApplied window. Sync-over-async to match
  // PublishEvent's threading model (FrameTick thread). Postgres descriptors buffer; ConvergeDB
  // rows assert directly into the rolled-over streaming batch.
  private void WriteStreamingRow(Type bufferKey, BitcraftEventBase mapped, string module)
  {
    if (BitcraftEventBase.PostgresTypes.Contains(bufferKey))
    {
      lock (_streamLock)
      {
        if (!_streamingActive) return;
        if (!_descriptorBuffer.TryGetValue(bufferKey, out var byId))
        {
          byId = new Dictionary<string, BitcraftEventBase>();
          _descriptorBuffer[bufferKey] = byId;
        }
        byId[mapped.Id] = mapped;
      }
      return;
    }

    if (!_batchAssertDispatchers.TryGetValue(bufferKey, out var dispatch))
      return;

    if (StreamingBatch() is not { } batch) return;
    dispatch(batch, mapped, module).GetAwaiter().GetResult();
    CountStreamedRow(bufferKey.Name);
  }

  // The batch a snapshot's ConvergeDB rows go into, or null when no snapshot is being taken.
  private ConvergenceBatch? StreamingBatch()
  {
    lock (_streamLock)
      return _streamingActive ? _streamBatch : null;
  }

  // Counts a row just asserted into the streaming batch, and sends the batch once it is full.
  private void CountStreamedRow(string type)
  {
    ConvergenceBatch? batchToFlush = null;
    lock (_streamLock)
    {
      if (!_streamingActive) return;
      _streamBufferedRows++;
      _streamTotalRows++;
      _streamTypeCounts[type] = _streamTypeCounts.GetValueOrDefault(type) + 1;
      if (_streamBufferedRows >= FlushThresholdRows)
      {
        batchToFlush = _streamBatch;
        _streamBatch = _convergeWriter.Batch();
        _streamBufferedRows = 0;
      }
    }

    if (batchToFlush != null)
      batchToFlush.DisposeAsync().AsTask().GetAwaiter().GetResult();
  }

  private void RegisterEventHandlers<TEntity, TOutput>(
    object table,
    MappedDbEntityBase<TEntity, TOutput> mapper
  ) where TOutput : BitcraftEventBase
  {
    var tableType = table.GetType();
    var insertEvent = tableType.GetEvent("OnInsert");
    var updateEvent = tableType.GetEvent("OnUpdate");
    var deleteEvent = tableType.GetEvent("OnDelete");

    var bufferKey = typeof(TOutput);
    // Event tables only fire OnInsert. Anything delivered during SubscribeApplied is not a live
    // event, so it is dropped rather than replayed into the event stream.
    var isEventType = BitcraftEventBase.ConvergeDbEventTypes.Contains(bufferKey);

    if (insertEvent != null)
    {
      _logger.LogDebug("Subscribing to inserts on {table}", tableType.Name);
      var handlerDelegate = CreateCompatibleDelegate(insertEvent, (EventContext ctx, TEntity entity) =>
      {
        try
        {
          var module = _options.Value.Module;
          var mapped = mapper.Map(entity);
          mapped.Module = module;
          if (ctx.Event is Event<Reducer>.SubscribeApplied)
          {
            if (!isEventType)
              WriteStreamingRow(bufferKey, mapped, module);
            return;
          }
          PublishEvent(mapped, delete: false);
        }
        catch (Exception ex)
        {
          _logger.LogError(ex, "Error handling insert event");
        }
      });

      insertEvent.AddEventHandler(table, handlerDelegate);
    }

    if (updateEvent != null)
    {
      _logger.LogDebug("Subscribing to updates on {table}", tableType.Name);

      var handlerDelegate = CreateCompatibleDelegate(updateEvent, (EventContext ctx, TEntity oldEntity, TEntity newEntity) =>
      {
        try
        {
          var module = _options.Value.Module;
          var mapped = mapper.Map(newEntity);
          mapped.Module = module;
          if (ctx.Event is Event<Reducer>.SubscribeApplied)
          {
            WriteStreamingRow(bufferKey, mapped, module);
            return;
          }
          PublishEvent(mapped, delete: false);
        }
        catch (Exception ex)
        {
          _logger.LogError(ex, "Error handling update event");
        }
      });

      updateEvent.AddEventHandler(table, handlerDelegate);
    }

    if (deleteEvent != null)
    {
      _logger.LogDebug("Subscribing to deletes on {table}", tableType.Name);

      var handlerDelegate = CreateCompatibleDelegate(deleteEvent, (EventContext ctx, TEntity entity) =>
      {
        try
        {
          // Deletes during the SubscribeApplied window only happen via overlapping-subscription
          // multiplicity transitions; the post-batch snapshot already reflects the desired state.
          if (ctx.Event is Event<Reducer>.SubscribeApplied) return;
          PublishEvent(mapper.Map(entity), delete: true);
        }
        catch (Exception ex)
        {
          _logger.LogError(ex, "Error handling delete event");
        }
      });

      deleteEvent.AddEventHandler(table, handlerDelegate);
    }
  }

  private static Delegate CreateCompatibleDelegate(EventInfo eventInfo, Delegate handler)
  {
    var handlerType = eventInfo.EventHandlerType!;
    return Delegate.CreateDelegate(handlerType, handler.Target!, handler.Method);
  }

  public void PublishSystemEvent<TEvent>(TEvent payload) where TEvent : GenericEventBase
  {
    // System events (heartbeats) are no longer published to Redis.
    // They can be handled via ConvergeDB or a separate mechanism if needed.
    _logger.LogDebug("System event: {Type}", typeof(TEvent).Name);
  }

  private void PublishEvent<T>(
    T payload, bool delete
  ) where T : BitcraftEventBase
  {
    try
    {
      var module = _options.Value.Module;
      payload.Module = module;
      var entityType = typeof(T);

      CountEvent(entityType.Name, delete);

      if (BitcraftEventBase.PostgresTypes.Contains(entityType))
      {
        // Descriptor → PostgreSQL
        if (delete)
          _descriptorWriter.EnqueueDelete(payload);
        else
          _descriptorWriter.EnqueueUpsert(payload);
      }
      else if (_emitDispatchers.TryGetValue(entityType, out var emit))
      {
        // Event-only entity -> ConvergeDB event stream. Event tables never delete.
        if (!delete)
          emit(payload, module).GetAwaiter().GetResult();
      }
      else if (delete && _retractDispatchers.TryGetValue(entityType, out var retract))
      {
        // Dynamic entity delete → ConvergeDB RETRACT
        retract(payload, module).GetAwaiter().GetResult();
      }
      else if (!delete && _assertDispatchers.TryGetValue(entityType, out var assert))
      {
        // Dynamic entity insert/update → ConvergeDB ASSERT
        assert(payload, module).GetAwaiter().GetResult();
      }
      else
      {
        _logger.LogWarning("No dispatch handler for entity type {Type}", entityType.Name);
      }
    }
    catch (Exception ex)
    {
      // Conversion/serialization (and other per-event) failures: log and skip the event.
      // Steady-state ConvergeDB writes are now buffer-only here, so they no longer raise
      // transport errors - those surface on the per-tick flush and are handled (with the
      // host-shutdown-for-clean-restart logic) in ConvergeDbWriter.FlushPendingAsync.
      _logger.LogError(ex, "Error publishing event for {Type}", typeof(T).Name);
    }
  }
}
