using System.Numerics;
using Rpg.Application.Contracts;
using Rpg.Content;

namespace Rpg.Application.Runtime;

public sealed class FieldZoneRegistry
{
    public static readonly TimeSpan DefaultEmptyRetentionTtl = TimeSpan.FromMinutes(15);
    public const int DefaultMaxDormantPerOwner = 4;
    public static readonly TimeSpan DefaultNewInstanceCooldown = TimeSpan.FromSeconds(3);
    private readonly object _gate = new();
    private readonly Dictionary<Guid, SharedFieldZoneActor> _zones = [];
    private readonly Dictionary<Guid, Guid> _characters = [];
    private readonly Dictionary<string, DateTimeOffset> _lastForced = new(StringComparer.Ordinal);
    private readonly TimeSpan _ttl;
    private readonly int _maxDormant;
    private readonly TimeSpan _cooldown;
    public FieldZoneRegistry(TimeSpan? emptyRetentionTtl = null, int maxDormantPerOwner = 4, TimeSpan? newInstanceCooldown = null) { _ttl = emptyRetentionTtl ?? DefaultEmptyRetentionTtl; _maxDormant = Math.Max(0, maxDormantPerOwner); _cooldown = newInstanceCooldown ?? DefaultNewInstanceCooldown; }
    public static string BuildOwnerKey(Guid? partyId, Guid characterId) => partyId.HasValue ? $"party:{partyId.Value:N}" : $"char:{characterId:N}";

    public (SharedFieldZoneActor? Zone, bool RejoinedExisting, bool PreviousExpired, bool CooldownRejected) GetOrCreateZone(string ownerKey, Guid? partyId, Guid ownerCharacterId, string channelId, string areaId, int tier, ContentRegistry? catalog = null, bool forceNew = false, bool startLoop = true, bool ignoreCooldown = false, DateTimeOffset? nowUtc = null)
    {
        var now = nowUtc ?? DateTimeOffset.UtcNow;
        lock (_gate)
        {
            bool expired = false;
            var existing = _zones.Values.Where(z => z.OwnerKey == ownerKey && z.AreaId.Equals(areaId, StringComparison.OrdinalIgnoreCase) && z.Tier == tier).OrderByDescending(z => z.OccupantCount > 0).ThenByDescending(z => z.CreatedUtc).FirstOrDefault();
            if (existing?.IsDormant == true && existing.LastEmptyUtc is { } empty && now - empty >= _ttl) { _zones.Remove(existing.ZoneId); _ = existing.DisposeAsync(); existing = null; expired = true; }
            if (forceNew && !ignoreCooldown && _lastForced.TryGetValue(ownerKey, out var last) && now - last < _cooldown) return (existing, false, expired, true);
            if (!forceNew && existing != null) return (existing, true, false, false);
            if (forceNew) _lastForced[ownerKey] = now;
            ulong seed; do { seed = BitConverter.ToUInt64(Guid.NewGuid().ToByteArray()); } while (seed == 0);
            var zone = new SharedFieldZoneActor(ownerKey, partyId, ownerCharacterId, channelId, areaId, tier, seed, catalog);
            _zones[zone.ZoneId] = zone;
            if (startLoop) zone.StartLoop();
            var dormant = _zones.Values.Where(z => z.OwnerKey == ownerKey && z.IsDormant && z.ZoneId != zone.ZoneId).OrderBy(z => z.LastEmptyUtc ?? z.CreatedUtc).ToList();
            while (dormant.Count >= _maxDormant && dormant.Count > 0) { var old = dormant[0]; dormant.RemoveAt(0); _zones.Remove(old.ZoneId); _ = old.DisposeAsync(); }
            return (zone, false, expired, false);
        }
    }
    public SharedFieldZoneActor? GetZoneById(Guid zoneId) { lock (_gate) return _zones.GetValueOrDefault(zoneId); }
    public SharedFieldZoneActor? GetZoneForCharacter(Guid characterId) { lock (_gate) return _characters.TryGetValue(characterId, out var id) ? _zones.GetValueOrDefault(id) : null; }
    public bool BindCharacterToZone(Guid characterId, Guid zoneId, Vector2 pos, DateTimeOffset? nowUtc = null) { lock (_gate) { if (!_zones.TryGetValue(zoneId, out var zone)) return false; if (_characters.TryGetValue(characterId, out var old) && _zones.TryGetValue(old, out var prev)) prev.LeaveOccupant(characterId, nowUtc); _characters[characterId] = zoneId; zone.JoinOccupant(characterId, pos, nowUtc); return true; } }
    public void DetachCharacter(Guid characterId, DateTimeOffset? nowUtc = null) { lock (_gate) { if (!_characters.Remove(characterId, out var id)) return; if (_zones.TryGetValue(id, out var zone)) zone.LeaveOccupant(characterId, nowUtc); } }
    public IReadOnlyList<ActiveFieldInstanceDto> ListZonesForOwner(string ownerKey, DateTimeOffset? nowUtc = null) { lock (_gate) { var now = nowUtc ?? DateTimeOffset.UtcNow; return _zones.Values.Where(z => z.OwnerKey == ownerKey).Select(z => new ActiveFieldInstanceDto(z.ZoneId, z.AreaId, z.Tier, z.OccupantCount, z.IsDormant, SharedFieldZoneActor.RemainingTtlSeconds(_ttl, now, z.IsDormant, z.LastEmptyUtc), z.PartyId.HasValue)).ToList(); } }
    public void TransferOwnerToParty(Guid soloZoneId, Guid partyId) { lock (_gate) if (_zones.TryGetValue(soloZoneId, out var zone)) { zone.PartyId = partyId; zone.OwnerKey = BuildOwnerKey(partyId, zone.OwnerCharacterId); } }
    public async Task SweepExpiredZonesAsync(DateTimeOffset? nowUtc = null) { List<SharedFieldZoneActor> remove; lock (_gate) { var now = nowUtc ?? DateTimeOffset.UtcNow; remove = _zones.Values.Where(z => z.IsDormant && z.LastEmptyUtc is { } empty && now - empty >= _ttl).ToList(); foreach (var zone in remove) _zones.Remove(zone.ZoneId); } foreach (var zone in remove) await zone.DisposeAsync().ConfigureAwait(false); }
    public async Task DisposeAllAsync() { List<SharedFieldZoneActor> all; lock (_gate) { all = _zones.Values.ToList(); _zones.Clear(); _characters.Clear(); } foreach (var zone in all) await zone.DisposeAsync().ConfigureAwait(false); }
}
