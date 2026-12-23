using System.Collections.Concurrent;
using System.Numerics;
using System.Threading.Channels;
using Rpg.Application.Contracts;
using Rpg.Application.Session;
using Rpg.Content;
using Rpg.Core.Common;

namespace Rpg.Application.Runtime;

public sealed record SharedZoneStateSnapshot(Guid ZoneId, string AreaId, ulong AreaSeed, bool IsBossDoorLocked, bool IsExitUnlocked, IReadOnlyList<MonsterTickDto> Monsters, IReadOnlyList<MapBreakableDto>? Breakables, IReadOnlyList<MapInteractiveDto> Interactives, IReadOnlyList<GroundLootDto> GroundLoot, IReadOnlyList<ActiveHazardDto>? ActiveHazards, string? ExploredBase64, long Revision);

public sealed class SharedFieldZoneActor : IAsyncDisposable
{
    private readonly GameSessionController _session;
    private readonly Channel<Func<GameSessionController, Task>> _channel = Channel.CreateBounded<Func<GameSessionController, Task>>(new BoundedChannelOptions(256) { SingleReader = true, FullMode = BoundedChannelFullMode.Wait });
    private readonly ConcurrentDictionary<Guid, Vector2> _occupants = new();
    private readonly CancellationTokenSource _cts = new();
    private Task? _consumer;
    private Task? _ticker;
    private long _lastEmptyTicks;
    private long _ticks;
    private long _revision;
    private int _started;
    public Guid ZoneId { get; } = Guid.NewGuid();
    public string OwnerKey { get; internal set; }
    public Guid? PartyId { get; internal set; }
    public Guid OwnerCharacterId { get; }
    public string ChannelId { get; }
    public string AreaId { get; }
    public int Tier { get; }
    public ulong AreaSeed { get; }
    public int OccupantCount => _occupants.Count;
    public bool IsDormant => OccupantCount == 0;
    public DateTimeOffset? LastEmptyUtc { get { long v = Interlocked.Read(ref _lastEmptyTicks); return v == 0 ? null : new DateTimeOffset(v, TimeSpan.Zero); } }
    public DateTimeOffset CreatedUtc { get; } = DateTimeOffset.UtcNow;
    public long CompletedTicks => Interlocked.Read(ref _ticks);
    public SharedZoneStateSnapshot? LatestSnapshot { get; private set; }

    public SharedFieldZoneActor(string ownerKey, Guid? partyId, Guid ownerCharacterId, string channelId, string areaId, int tier, ulong areaSeed, ContentRegistry? catalog = null)
    {
        OwnerKey = ownerKey; PartyId = partyId; OwnerCharacterId = ownerCharacterId; ChannelId = channelId; AreaId = areaId; Tier = tier; AreaSeed = areaSeed;
        _session = new GameSessionController(areaSeed, initializeStarterLoadout: false, catalog) { IsRealTimeMode = true, ChannelAreaSeedResolver = _ => areaSeed };
        _session.EnterArea(areaId, tier, forcePrivateInstance: false);
        _session.Player.Position = Vector2.Zero;
        _lastEmptyTicks = DateTimeOffset.UtcNow.UtcTicks;
    }

    public void JoinOccupant(Guid characterId, Vector2 pos, DateTimeOffset? nowUtc = null) { _occupants[characterId] = pos; Interlocked.Exchange(ref _lastEmptyTicks, 0); }
    public void LeaveOccupant(Guid characterId, DateTimeOffset? nowUtc = null) { _occupants.TryRemove(characterId, out _); if (IsDormant) Interlocked.Exchange(ref _lastEmptyTicks, (nowUtc ?? DateTimeOffset.UtcNow).UtcTicks); }
    public void UpdateOccupantPosition(Guid characterId, Vector2 pos) { if (_occupants.ContainsKey(characterId)) _occupants[characterId] = pos; }

    public Task<T> ExecuteAsync<T>(Func<GameSessionController, T> work, CancellationToken ct = default)
    {
        var tcs = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        async Task Run(GameSessionController session) { try { tcs.TrySetResult(work(session)); } catch (Exception ex) { tcs.TrySetException(ex); } await Task.CompletedTask; }
        return Enqueue(Run, tcs, ct);
    }
    private async Task<T> Enqueue<T>(Func<GameSessionController, Task> action, TaskCompletionSource<T> tcs, CancellationToken ct)
    {
        await _channel.Writer.WriteAsync(action, ct).ConfigureAwait(false);
        return ct.CanBeCanceled ? await tcs.Task.WaitAsync(ct).ConfigureAwait(false) : await tcs.Task.ConfigureAwait(false);
    }
    public void StartLoop() { if (Interlocked.Exchange(ref _started, 1) != 0) return; _consumer = Task.Run(ConsumeAsync); _ticker = Task.Run(TickAsync); }
    private async Task ConsumeAsync() { try { await foreach (var work in _channel.Reader.ReadAllAsync(_cts.Token).ConfigureAwait(false)) await work(_session).ConfigureAwait(false); } catch (OperationCanceledException) { } }
    private async Task TickAsync()
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(RuntimeConfig.FixedTickDelta));
        try
        {
            while (await timer.WaitForNextTickAsync(_cts.Token).ConfigureAwait(false))
            {
                if (IsDormant)
                {
                    await Task.Delay(250, _cts.Token).ConfigureAwait(false);
                    continue;
                }
                await ExecuteAsync(session =>
                {
                    var positions = _occupants.Values.ToArray();
                    if (positions.Length > 0)
                        session.Player.Position = positions.OrderBy(p => Vector2.DistanceSquared(p, session.Player.Position)).First();
                    session.TickRealTime((float)RuntimeConfig.FixedTickDelta);
                    long tick = Interlocked.Increment(ref _ticks);
                    if (tick % 3 == 0) CaptureUnsafe(session);
                    return true;
                }, _cts.Token).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException) { }
    }
    private void CaptureUnsafe(GameSessionController session) { var s = GameSnapshotMapper.BuildWorldTick(session, ZoneId, OwnerCharacterId, true, ChannelId); LatestSnapshot = new(ZoneId, s.AreaId, s.AreaSeed, s.IsBossDoorLocked, s.IsExitUnlocked, s.Monsters, s.Breakables, s.Interactives, s.GroundLoot, s.ActiveHazards, s.ExploredBase64, Interlocked.Increment(ref _revision)); }
    public Task<SharedZoneStateSnapshot> CaptureSnapshotNow(CancellationToken ct = default) => ExecuteAsync(session => { CaptureUnsafe(session); return LatestSnapshot!; }, ct);
    public static int RemainingTtlSeconds(TimeSpan ttl, DateTimeOffset nowUtc, bool isDormant = true, DateTimeOffset? lastEmptyUtc = null) => !isDormant ? (int)ttl.TotalSeconds : lastEmptyUtc.HasValue ? (int)Math.Max(0, (ttl - (nowUtc - lastEmptyUtc.Value)).TotalSeconds) : 0;
    public async ValueTask DisposeAsync() { _cts.Cancel(); _channel.Writer.TryComplete(); try { if (_ticker != null) await _ticker.ConfigureAwait(false); if (_consumer != null) await _consumer.ConfigureAwait(false); } catch (OperationCanceledException) { } _cts.Dispose(); }
}
