using System.Threading.Channels;
using System.Diagnostics;
using Rpg.Application.Channels;
using Rpg.Application.Contracts;
using Rpg.Application.Session;
using Rpg.Application.Party;
using Rpg.Core.Common;

namespace Rpg.Application.Runtime;

/// <summary>
/// Single-writer actor owning one `GameSessionController` instance.
/// Serializes all REST commands, SignalR input intents, and the 60Hz fixed-tick loop
/// through a single `Channel` consumer so `GameSessionController` is never accessed concurrently.
/// </summary>
public sealed class GameInstanceActor : IAsyncDisposable
{
    public sealed record CooperativeKillEvent(string MonsterTemplateId, bool IsBoss, long XpReward, int MonsterLevel, System.Numerics.Vector2 Position);
    public sealed record CooperativeSkillHitResult(int HitCount, IReadOnlyList<CooperativeKillEvent> Kills);
    public Func<Guid, string, IReadOnlyList<MonsterTickDto>?>? PartyMonstersProvider { get; set; }
    private object? _activeFieldZoneId;
    public Guid? ActiveFieldZoneId { get => Volatile.Read(ref _activeFieldZoneId) is Guid id ? id : null; set => Volatile.Write(ref _activeFieldZoneId, value); }
    public Func<Guid, SharedZoneStateSnapshot?>? FieldZoneSnapshotProvider { get; set; }
    public Action<Guid, System.Numerics.Vector2>? OnOccupantMoved { get; set; }
    public Action<Guid, System.Numerics.Vector2, bool, bool>? OnOccupantStateUpdated { get; set; }
    public Func<Guid?, Guid, IReadOnlyList<ActiveFieldInstanceDto>>? FieldInstancesProvider { get; set; }
    public Action<Guid, string, float, float, bool, int>? OnVitalsUpdated { get; set; }
    public Func<string, Task>? OnMilestoneReached { get; set; }
    private readonly GameSessionController _session;
    private readonly Channel<Func<GameSessionController, Task>> _channel;
    private readonly Channel<MapTerrainSnapshot> _mapBroadcastChannel = Channel.CreateBounded<MapTerrainSnapshot>(new BoundedChannelOptions(16) { SingleReader = true, SingleWriter = false, FullMode = BoundedChannelFullMode.DropOldest });
    private readonly Channel<string> _milestoneChannel = Channel.CreateBounded<string>(new BoundedChannelOptions(8) { SingleReader = true, SingleWriter = false, FullMode = BoundedChannelFullMode.DropOldest });
    private readonly SemaphoreSlim _broadcastSignal = new(0, 1);
    private WorldTickSnapshot? _pendingTick;
    private readonly CancellationTokenSource _cts = new();
    private Task? _consumerTask;
    private Task? _tickTask;
    private Task? _broadcastTask;
    private Task? _milestoneTask;
    private long _droppedBroadcasts;
    private double _lastTickDurationMs;
    private double _maxTickDurationMs;
    private int _connectedClients;
    private int _isDirty;
    private long _mutationVersion;
    private int _persistedRowVersion = 1;
    private long _tickCounter;
    private ulong _lastBroadcastAreaSeed;
    private int _lastObservedLevel;
    private int _lastObservedBossKills;
    private int _lastObservedBagCount;
    private int _lastExploredRevision = -1;
    private long _lastActivityTicks = DateTimeOffset.UtcNow.UtcTicks;

    private readonly ChannelDirectory? _channels;
    private readonly Action<string, Exception>? _onError;
    private string _channelId = string.Empty;
    private string _channelName = string.Empty;

    public Guid InstanceId { get; }
    public Guid OwnerUserId { get; }
    public Guid CharacterId { get; }
    public string Archetype { get; }
    public string ChannelId => Volatile.Read(ref _channelId);
    public string ChannelName => Volatile.Read(ref _channelName);
    public int ConnectedClients => Volatile.Read(ref _connectedClients);
    public bool IsDirty => Volatile.Read(ref _isDirty) == 1;
    public long MutationVersion => Volatile.Read(ref _mutationVersion);
    public int PersistedRowVersion
    {
        get => Volatile.Read(ref _persistedRowVersion);
        set => Volatile.Write(ref _persistedRowVersion, value);
    }
    public DateTimeOffset LastActivityUtc => new(Interlocked.Read(ref _lastActivityTicks), TimeSpan.Zero);
    public double LastTickDurationMs => Volatile.Read(ref _lastTickDurationMs);
    public double MaxTickDurationMs => Volatile.Read(ref _maxTickDurationMs);
    public long DroppedBroadcasts => Interlocked.Read(ref _droppedBroadcasts);
    public long CompletedTicks => Interlocked.Read(ref _tickCounter);

    public GameInstanceActor(
        Guid instanceId,
        Guid ownerUserId,
        Guid characterId,
        GameSessionController session,
        string archetype,
        ChannelDirectory? channels = null,
        string channelId = "",
        string channelName = "",
        Action<string, Exception>? onError = null)
    {
        InstanceId = instanceId;
        OwnerUserId = ownerUserId;
        CharacterId = characterId;
        Archetype = archetype;
        _channels = channels;
        _onError = onError;
        _channelId = channelId;
        _channelName = channelName;
        _session = session;
        _session.IsRealTimeMode = true;
        _lastBroadcastAreaSeed = session.WorldMap.CurrentAreaSeed;
        _lastObservedLevel = session.Progression.Level;
        _lastObservedBossKills = session.WorldMap.KilledBossIds.Count;
        _lastObservedBagCount = session.Inventory.Items.Count;
        _channel = Channel.CreateBounded<Func<GameSessionController, Task>>(
            new BoundedChannelOptions(256) { SingleReader = true, SingleWriter = false, FullMode = BoundedChannelFullMode.Wait });
    }

    public void UpdateChannelBinding(string channelId, string channelName)
    {
        Volatile.Write(ref _channelId, channelId);
        Volatile.Write(ref _channelName, channelName);
    }

    public (MapTerrainSnapshot Map, WorldTickSnapshot Tick) BuildCurrentSnapshots(GameSessionController session, bool includeExplored = true)
    {
        string chId = ChannelId;
        string chName = ChannelName;
        var tick = BuildTickSnapshotOnly(session, includeExplored);
        string areaId = session.WorldMap.CurrentArea?.Id ?? "AR01";
        bool isTown = session.IsTownArea(areaId);
        Guid? zoneId = isTown ? null : (ActiveFieldZoneId ?? session.ActiveFieldZoneId);
        return (GameSnapshotMapper.BuildMapTerrain(session, chId, chName), tick);
    }

    public WorldTickSnapshot BuildTickSnapshotOnly(GameSessionController session, bool includeExplored = true)
    {
        string chId = ChannelId;
        string chName = ChannelName;
        string areaId = session.WorldMap.CurrentArea?.Id ?? "AR01";
        bool isTown = session.IsTownArea(areaId);
        Guid? zoneId = isTown ? null : (ActiveFieldZoneId ?? session.ActiveFieldZoneId);
        _channels?.UpdatePresence(
            CharacterId, chId, session.Player.Name, session.ActiveBuildArchetype,
            session.Progression.Level, areaId, session.IsPrivateMapInstance,
            session.Player.Position, session.Player.Health, session.Player.MaxHealth,
            session.Player.IsAlive, session.Player.InCombat(session.Clock.ElapsedSeconds),
            OwnerUserId, isTown, zoneId);
        if (zoneId.HasValue)
        {
            OnOccupantStateUpdated?.Invoke(zoneId.Value, session.Player.Position, session.Player.IsAlive, session.Player.IsImmuneToDamage);
            OnOccupantMoved?.Invoke(zoneId.Value, session.Player.Position);
        }
        OnVitalsUpdated?.Invoke(CharacterId, areaId, session.Player.Health, session.Player.MaxHealth, session.Player.IsAlive, session.Progression.Level);

        IReadOnlyList<OtherPlayerDto> others = (_channels != null && !string.IsNullOrEmpty(chId))
            ? _channels.GetOtherPlayersInArea(chId, areaId, CharacterId, isTown, zoneId)
            : [];

        var tick = GameSnapshotMapper.BuildWorldTick(session, InstanceId, CharacterId, includeExplored, chId, chName, others);
        var fieldState = !isTown && zoneId.HasValue ? FieldZoneSnapshotProvider?.Invoke(zoneId.Value) : null;
        if (fieldState != null)
        {
            var mergedFloating = fieldState.FloatingNumbers is { Count: > 0 }
                ? fieldState.FloatingNumbers.Concat(tick.FloatingNumbers).TakeLast(30).ToList()
                : tick.FloatingNumbers;
            var mergedPings = fieldState.VisualPings is { Count: > 0 }
                ? fieldState.VisualPings.Concat(tick.VisualPings).ToList()
                : tick.VisualPings;
            tick = tick with
            {
                Monsters = fieldState.Monsters,
                Breakables = fieldState.Breakables ?? tick.Breakables,
                Interactives = fieldState.Interactives,
                GroundLoot = fieldState.GroundLoot,
                ActiveHazards = fieldState.ActiveHazards ?? tick.ActiveHazards,
                IsBossDoorLocked = fieldState.IsBossDoorLocked,
                IsExitUnlocked = fieldState.IsExitUnlocked,
                ExploredBase64 = fieldState.ExploredBase64 ?? tick.ExploredBase64,
                FloatingNumbers = mergedFloating,
                VisualPings = mergedPings
            };
        }
        else if (PartyMonstersProvider != null)
        {
            var sharedMonsters = PartyMonstersProvider(CharacterId, areaId);
            if (sharedMonsters != null) tick = tick with { Monsters = sharedMonsters };
        }
        return tick;
    }

    public Task<CooperativeSkillHitResult> ApplyCooperativeSkillDamageAsync(float baseDamage, string damageTypeStr, float targetX, float targetY, float radiusMeters, Guid attackerCharacterId, string attackerName, CancellationToken ct = default)
        => ExecuteAsync(session => {
            var aim = new System.Numerics.Vector2(targetX, targetY);
            var alive = session.ActiveMonsters.Where(m => m.Combatant.IsAlive).ToList();
            var hits = alive.Where(m => System.Numerics.Vector2.Distance(m.Combatant.Position, aim) <= MathF.Max(2.2f, radiusMeters)).ToList();
            if (hits.Count == 0 && alive.Count > 0) hits.Add(alive.OrderBy(m => System.Numerics.Vector2.DistanceSquared(m.Combatant.Position, aim)).First());
            var kills = new List<CooperativeKillEvent>();
            foreach (var m in hits) {
                float dmg = m.Combatant.IsImmuneToDamage ? 0 : MathF.Max(0, baseDamage);
                if (!m.Combatant.IsImmuneToDamage) m.Combatant.Health = MathF.Max(0, m.Combatant.Health - dmg);
                session.FloatingNumbers.Add(new FloatingDamageTextEntry { Text = $"{attackerName}: {dmg:F0}", WorldPosition = m.Combatant.Position, IsImmune = m.Combatant.IsImmuneToDamage, RemainingSeconds = 0.8f, TotalSeconds = 0.8f });
                if (!m.Combatant.IsAlive) kills.Add(new(m.Template.Id, m.Template.Kind == Rpg.Core.Stats.CombatantKind.Boss, m.Template.ExperienceReward, m.Combatant.Level, m.Combatant.Position));
            }
            MarkDirty(); return new CooperativeSkillHitResult(hits.Count, kills);
        }, ct);

    public Task GrantPartyShareAsync(CooperativeKillEvent kill, CancellationToken ct = default)
        => ExecuteAsync(session => { session.GrantXpWithEventBonus((long)Math.Max(1, Math.Round(kill.XpReward * 1.15))); if (kill.IsBoss) session.WorldMap.KilledBossIds.Add(kill.MonsterTemplateId); session.RecordPartyKillQuestCredit(kill.MonsterTemplateId, kill.IsBoss); MarkDirty(); return true; }, ct);

    public void StartLoop(
        Func<WorldTickSnapshot, Task> onTickSnapshot,
        Func<MapTerrainSnapshot, Task> onMapChanged)
    {
        if (_consumerTask != null) return;
        _consumerTask = Task.Run(RunConsumerAsync);
        _broadcastTask = Task.Run(() => RunBroadcastAsync(onTickSnapshot, onMapChanged));
        _milestoneTask = Task.Run(RunMilestonesAsync);
        _tickTask = Task.Run(() => RunTickerAsync(onTickSnapshot, onMapChanged));
    }

    public void OnClientConnected()
    {
        Interlocked.Increment(ref _connectedClients);
        TouchActivity();
    }

    public void OnClientDisconnected()
    {
        int next = Interlocked.Decrement(ref _connectedClients);
        if (next < 0) Interlocked.Exchange(ref _connectedClients, 0);
        TouchActivity();
    }

    public void MarkDirty()
    {
        Interlocked.Increment(ref _mutationVersion);
        Interlocked.Exchange(ref _isDirty, 1);
    }

    public void MarkSaved(long? capturedVersion = null)
    {
        if (capturedVersion == null || Volatile.Read(ref _mutationVersion) == capturedVersion.Value)
        {
            Interlocked.Exchange(ref _isDirty, 0);
        }
    }

    public void EnqueueCommand(Action<GameSessionController> work)
    {
        TouchActivity();
        _channel.Writer.TryWrite(session =>
        {
            work(session);
            MarkDirty();
            return Task.CompletedTask;
        });
    }

    public Task<TResult> ExecuteAsync<TResult>(
        Func<GameSessionController, TResult> work,
        CancellationToken ct = default)
    {
        TouchActivity();
        var tcs = new TaskCompletionSource<TResult>(TaskCreationOptions.RunContinuationsAsynchronously);
        bool written = _channel.Writer.TryWrite(session =>
        {
            try
            {
                tcs.TrySetResult(work(session));
            }
            catch (Exception ex)
            {
                tcs.TrySetException(ex);
            }
            return Task.CompletedTask;
        });

        if (!written)
            return QueueExecuteAsync(work, tcs, ct);

        return ct.CanBeCanceled ? tcs.Task.WaitAsync(ct) : tcs.Task;
    }

    private async Task<TResult> QueueExecuteAsync<TResult>(Func<GameSessionController, TResult> work, TaskCompletionSource<TResult> tcs, CancellationToken ct)
    {
        try
        {
            await _channel.Writer.WriteAsync(session => { try { tcs.TrySetResult(work(session)); } catch (Exception ex) { tcs.TrySetException(ex); } return Task.CompletedTask; }, ct).ConfigureAwait(false);
            return ct.CanBeCanceled ? await tcs.Task.WaitAsync(ct).ConfigureAwait(false) : await tcs.Task.ConfigureAwait(false);
        }
        catch (OperationCanceledException) { tcs.TrySetCanceled(ct); throw; }
    }

    private void TouchActivity()
        => Interlocked.Exchange(ref _lastActivityTicks, DateTimeOffset.UtcNow.UtcTicks);

    private async Task RunConsumerAsync()
    {
        var reader = _channel.Reader;
        while (await reader.WaitToReadAsync(_cts.Token).ConfigureAwait(false))
        {
            while (reader.TryRead(out var work))
            {
                try
                {
                    await work(_session).ConfigureAwait(false);
                }
                catch
                {
                    // Keep actor loop alive on individual command errors.
                }
            }
        }
    }

    private async Task RunTickerAsync(
        Func<WorldTickSnapshot, Task> onTickSnapshot,
        Func<MapTerrainSnapshot, Task> onMapChanged)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(RuntimeConfig.FixedTickDelta));
        try
        {
            while (await timer.WaitForNextTickAsync(_cts.Token).ConfigureAwait(false))
            {
                if (ConnectedClients <= 0) continue;

                string? milestoneReason = null;
                var snapshots = await ExecuteAsync(session =>
                {
                    var stepWatch = Stopwatch.StartNew();
                    session.StepSimulationTicks(1);
                    stepWatch.Stop();
                    Volatile.Write(ref _lastTickDurationMs, stepWatch.Elapsed.TotalMilliseconds);
                    double max; do { max = Volatile.Read(ref _maxTickDurationMs); if (stepWatch.Elapsed.TotalMilliseconds <= max) break; } while (Interlocked.CompareExchange(ref _maxTickDurationMs, stepWatch.Elapsed.TotalMilliseconds, max) != max);
                    if (session.Progression.Level > _lastObservedLevel)
                    {
                        _lastObservedLevel = session.Progression.Level;
                        milestoneReason = "level_up";
                        MarkDirty();
                    }
                    else if (session.WorldMap.KilledBossIds.Count > _lastObservedBossKills)
                    {
                        _lastObservedBossKills = session.WorldMap.KilledBossIds.Count;
                        milestoneReason = "boss_kill";
                        MarkDirty();
                    }
                    else if (session.Inventory.Items.Count != _lastObservedBagCount)
                    {
                        _lastObservedBagCount = session.Inventory.Items.Count;
                        milestoneReason ??= "loot";
                        MarkDirty();
                    }
                    long tick = Interlocked.Increment(ref _tickCounter);

                    if (session.WorldMap.CurrentAreaSeed != _lastBroadcastAreaSeed)
                    {
                        milestoneReason ??= "area_change";
                        _lastBroadcastAreaSeed = session.WorldMap.CurrentAreaSeed;
                        _lastExploredRevision = session.WorldMap.CurrentMapInstance?.ExploredRevision ?? 0;
                        var pair = BuildCurrentSnapshots(session, includeExplored: true);
                        TryWriteMap(pair.Map);
                        TryWriteTick(pair.Tick);
                        MarkDirty();
                        return milestoneReason;
                    }

                    // Broadcast world state at ~20Hz (every 3 simulation ticks at 60Hz) without re-encoding static terrain or unchanged fog
                    if ((tick % 3) == 0)
                    {
                        int curRev = session.WorldMap.CurrentMapInstance?.ExploredRevision ?? 0;
                        bool includeExplored = curRev != _lastExploredRevision;
                        if (includeExplored) _lastExploredRevision = curRev;
                        TryWriteTick(BuildTickSnapshotOnly(session, includeExplored));
                    }
                    return milestoneReason;
                }, _cts.Token).ConfigureAwait(false);
                if (snapshots != null) _milestoneChannel.Writer.TryWrite(snapshots);
            }
        }
        catch (OperationCanceledException)
        {
            // Expected during instance shutdown/eviction.
        }
    }

    private void TryWriteTick(WorldTickSnapshot snapshot)
    {
        if (Interlocked.Exchange(ref _pendingTick, snapshot) != null)
            Interlocked.Increment(ref _droppedBroadcasts);
        SignalBroadcast();
    }

    private void TryWriteMap(MapTerrainSnapshot snapshot)
    {
        _mapBroadcastChannel.Writer.TryWrite(snapshot);
        SignalBroadcast();
    }

    private void SignalBroadcast()
    {
        try
        {
            if (_broadcastSignal.CurrentCount == 0) _broadcastSignal.Release();
        }
        catch (SemaphoreFullException)
        {
            // Already signaled; coalesced wakeup is sufficient.
        }
    }

    private async Task RunBroadcastAsync(Func<WorldTickSnapshot, Task> onTickSnapshot, Func<MapTerrainSnapshot, Task> onMapChanged)
    {
        try
        {
            while (!_cts.IsCancellationRequested)
            {
                await _broadcastSignal.WaitAsync(_cts.Token).ConfigureAwait(false);
                while (_mapBroadcastChannel.Reader.TryRead(out var map))
                    await onMapChanged(map).ConfigureAwait(false);
                var tick = Interlocked.Exchange(ref _pendingTick, null);
                if (tick != null)
                    await onTickSnapshot(tick).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException) { }
    }
    private async Task RunMilestonesAsync()
    {
        try
        {
            await foreach (var reason in _milestoneChannel.Reader.ReadAllAsync(_cts.Token).ConfigureAwait(false))
            {
                if (OnMilestoneReached == null) continue;
                try
                {
                    await OnMilestoneReached(reason).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    try { _onError?.Invoke($"Milestone callback '{reason}' failed for instance {InstanceId}.", ex); }
                    catch (ObjectDisposedException) { }
                }
            }
        }
        catch (OperationCanceledException) { }
    }

    public async ValueTask DisposeAsync()
    {
        _cts.Cancel();
        _channel.Writer.TryComplete();
        _mapBroadcastChannel.Writer.TryComplete();
        _milestoneChannel.Writer.TryComplete();

        await AwaitShutdownTaskAsync(_tickTask).ConfigureAwait(false);
        await AwaitShutdownTaskAsync(_consumerTask).ConfigureAwait(false);
        await AwaitShutdownTaskAsync(_broadcastTask).ConfigureAwait(false);
        await AwaitShutdownTaskAsync(_milestoneTask).ConfigureAwait(false);

        _broadcastSignal.Dispose();
        _cts.Dispose();
    }

    private async Task AwaitShutdownTaskAsync(Task? task)
    {
        if (task == null) return;
        try { await task.ConfigureAwait(false); }
        catch (OperationCanceledException) { }
        catch (ObjectDisposedException) { }
        catch (Exception ex)
        {
            try { _onError?.Invoke($"Background task faulted during shutdown for instance {InstanceId}.", ex); }
            catch (ObjectDisposedException) { }
        }
    }
}
