using System.Threading.Channels;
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
    public Action<Guid, string, float, float, bool, int>? OnVitalsUpdated { get; set; }
    public Func<string, Task>? OnMilestoneReached { get; set; }
    private readonly GameSessionController _session;
    private readonly Channel<Func<GameSessionController, Task>> _channel;
    private readonly CancellationTokenSource _cts = new();
    private Task? _consumerTask;
    private Task? _tickTask;
    private int _connectedClients;
    private int _isDirty;
    private long _tickCounter;
    private ulong _lastBroadcastAreaSeed;
    private int _lastObservedLevel;
    private int _lastObservedBossKills;
    private int _lastObservedBagCount;
    private long _lastExploredTick = -1;
    private long _lastActivityTicks = DateTimeOffset.UtcNow.UtcTicks;

    private readonly ChannelDirectory? _channels;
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
    public DateTimeOffset LastActivityUtc => new(Interlocked.Read(ref _lastActivityTicks), TimeSpan.Zero);

    public GameInstanceActor(
        Guid instanceId,
        Guid ownerUserId,
        Guid characterId,
        GameSessionController session,
        string archetype,
        ChannelDirectory? channels = null,
        string channelId = "",
        string channelName = "")
    {
        InstanceId = instanceId;
        OwnerUserId = ownerUserId;
        CharacterId = characterId;
        Archetype = archetype;
        _channels = channels;
        _channelId = channelId;
        _channelName = channelName;
        _session = session;
        _session.IsRealTimeMode = true;
        _lastBroadcastAreaSeed = session.WorldMap.CurrentAreaSeed;
        _lastObservedLevel = session.Progression.Level;
        _lastObservedBossKills = session.WorldMap.KilledBossIds.Count;
        _lastObservedBagCount = session.Inventory.Items.Count;
        _channel = Channel.CreateUnbounded<Func<GameSessionController, Task>>(
            new UnboundedChannelOptions { SingleReader = true, SingleWriter = false });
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
        string areaId = session.WorldMap.CurrentArea?.Id ?? "AR01";
        _channels?.UpdatePresence(
            CharacterId, chId, session.Player.Name, session.ActiveBuildArchetype,
            session.Progression.Level, areaId, session.IsPrivateMapInstance,
            session.Player.Position, session.Player.Health, session.Player.MaxHealth,
            session.Player.IsAlive, session.Player.InCombat(session.Clock.ElapsedSeconds),
            OwnerUserId);
        OnVitalsUpdated?.Invoke(CharacterId, areaId, session.Player.Health, session.Player.MaxHealth, session.Player.IsAlive, session.Progression.Level);

        IReadOnlyList<OtherPlayerDto> others = (!session.IsPrivateMapInstance && _channels != null && !string.IsNullOrEmpty(chId))
            ? _channels.GetOtherPlayersInArea(chId, areaId, CharacterId)
            : [];

        var tick = GameSnapshotMapper.BuildWorldTick(session, InstanceId, CharacterId, includeExplored, chId, chName, others);
        if (!session.IsPrivateMapInstance && PartyMonstersProvider != null)
        {
            var sharedMonsters = PartyMonstersProvider(CharacterId, areaId);
            if (sharedMonsters != null) tick = tick with { Monsters = sharedMonsters };
        }
        return (GameSnapshotMapper.BuildMapTerrain(session, chId, chName), tick);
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
        => ExecuteAsync(session => { session.Progression.GrantExperience((long)Math.Max(1, Math.Round(kill.XpReward * 1.15)), session.Player, session.Events); if (kill.IsBoss) session.WorldMap.KilledBossIds.Add(kill.MonsterTemplateId); MarkDirty(); return true; }, ct);

    public void StartLoop(
        Func<WorldTickSnapshot, Task> onTickSnapshot,
        Func<MapTerrainSnapshot, Task> onMapChanged)
    {
        if (_consumerTask != null) return;
        _consumerTask = Task.Run(RunConsumerAsync);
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

    public void MarkDirty() => Interlocked.Exchange(ref _isDirty, 1);
    public void MarkSaved() => Interlocked.Exchange(ref _isDirty, 0);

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
            tcs.TrySetCanceled(ct);

        return ct.CanBeCanceled ? tcs.Task.WaitAsync(ct) : tcs.Task;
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

                MapTerrainSnapshot? mapChanged = null;
                WorldTickSnapshot? tickSnap = null;
                string? milestoneReason = null;

                await ExecuteAsync(session =>
                {
                    session.StepSimulationTicks(1);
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
                        _lastExploredTick = tick;
                        var pair = BuildCurrentSnapshots(session, includeExplored: true);
                        mapChanged = pair.Map;
                        tickSnap = pair.Tick;
                        MarkDirty();
                        return true;
                    }

                    // Broadcast world state at ~20Hz (every 3 simulation ticks at 60Hz)
                    if ((tick % 3) == 0)
                    {
                        bool includeExplored = _lastExploredTick < 0 || (tick - _lastExploredTick) >= 15;
                        if (includeExplored) _lastExploredTick = tick;
                        tickSnap = BuildCurrentSnapshots(session, includeExplored).Tick;
                    }
                    return true;
                }, _cts.Token).ConfigureAwait(false);

                if (mapChanged != null)
                {
                    await onMapChanged(mapChanged).ConfigureAwait(false);
                }
                if (tickSnap != null)
                {
                    await onTickSnapshot(tickSnap).ConfigureAwait(false);
                }
                if (milestoneReason != null && OnMilestoneReached != null) { try { await OnMilestoneReached(milestoneReason).ConfigureAwait(false); } catch { } }
            }
        }
        catch (OperationCanceledException)
        {
            // Expected during instance shutdown/eviction.
        }
    }

    public async ValueTask DisposeAsync()
    {
        _cts.Cancel();
        _channel.Writer.TryComplete();
        try
        {
            if (_tickTask != null) await _tickTask.ConfigureAwait(false);
        }
        catch { /* ignore shutdown cancellation */ }

        try
        {
            if (_consumerTask != null) await _consumerTask.ConfigureAwait(false);
        }
        catch { /* ignore shutdown cancellation */ }

        _cts.Dispose();
    }
}
