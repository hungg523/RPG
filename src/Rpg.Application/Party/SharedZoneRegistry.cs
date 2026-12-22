using System.Numerics;
using Rpg.Application.Contracts;

namespace Rpg.Application.Party;

public sealed record SharedZoneKey(string ChannelId, string AreaId, Guid LeaderCharacterId)
{
    public bool Equals(SharedZoneKey? other) => other is not null
        && LeaderCharacterId == other.LeaderCharacterId
        && StringComparer.OrdinalIgnoreCase.Equals(ChannelId, other.ChannelId)
        && StringComparer.OrdinalIgnoreCase.Equals(AreaId, other.AreaId);

    public override int GetHashCode() => HashCode.Combine(
        StringComparer.OrdinalIgnoreCase.GetHashCode(ChannelId),
        StringComparer.OrdinalIgnoreCase.GetHashCode(AreaId),
        LeaderCharacterId);
}

public sealed record SharedMonsterSnapshot(long Revision, DateTimeOffset UpdatedAtUtc, string AreaId, IReadOnlyList<MonsterTickDto> Monsters);

public sealed record SharedLootDrop(Guid LootId, Guid PartyId, string AreaId, string DisplayName, string Rarity, float WorldX, float WorldY, DateTimeOffset DroppedAtUtc, Guid? ClaimedByCharacterId = null);

public sealed class SharedZoneRegistry
{
    public const float DefaultShareRadiusMeters = 40.0f;

    private readonly object _gate = new();
    private readonly TimeSpan _snapshotTtl;
    private readonly Dictionary<(Guid PartyId, SharedZoneKey Key), SharedMonsterSnapshot> _snapshots = new();
    private readonly Dictionary<Guid, SharedLootDrop> _loot = new();
    private readonly Dictionary<Guid, string> _lootChannels = new();

    public SharedZoneRegistry(TimeSpan? snapshotTtl = null) => _snapshotTtl = snapshotTtl ?? TimeSpan.FromSeconds(10);

    public int ActiveZoneCount
    {
        get { lock (_gate) return _snapshots.Count; }
    }

    public bool TryPublishMonsters(Guid partyId, string channelId, string areaId, Guid leaderCharacterId, IReadOnlyList<MonsterTickDto> monsters, out long acceptedRevision)
    {
        lock (_gate)
        {
            var key = (partyId, new SharedZoneKey(channelId, areaId, leaderCharacterId));
            acceptedRevision = _snapshots.TryGetValue(key, out var current) ? current.Revision + 1 : 1;
            _snapshots[key] = new SharedMonsterSnapshot(acceptedRevision, DateTimeOffset.UtcNow, areaId, monsters);
            return true;
        }
    }

    public bool TryPublishMonstersAtRevision(Guid partyId, string channelId, string areaId, Guid leaderCharacterId, long revision, IReadOnlyList<MonsterTickDto> monsters)
    {
        lock (_gate)
        {
            var key = (partyId, new SharedZoneKey(channelId, areaId, leaderCharacterId));
            if (_snapshots.TryGetValue(key, out var current) && revision <= current.Revision) return false;
            _snapshots[key] = new SharedMonsterSnapshot(revision, DateTimeOffset.UtcNow, areaId, monsters);
            return true;
        }
    }

    public SharedMonsterSnapshot? GetMonsters(Guid partyId, string channelId, string areaId, Guid leaderCharacterId)
    {
        lock (_gate)
        {
            var key = (partyId, new SharedZoneKey(channelId, areaId, leaderCharacterId));
            if (!_snapshots.TryGetValue(key, out var snapshot)) return null;
            if (DateTimeOffset.UtcNow - snapshot.UpdatedAtUtc > _snapshotTtl)
            {
                _snapshots.Remove(key);
                return null;
            }
            return snapshot;
        }
    }

    public SharedLootDrop RegisterSharedLoot(Guid partyId, string channelId, string areaId, string displayName, string rarity, float worldX, float worldY)
    {
        var loot = new SharedLootDrop(Guid.NewGuid(), partyId, areaId, displayName, rarity, worldX, worldY, DateTimeOffset.UtcNow);
        lock (_gate)
        {
            _loot.Add(loot.LootId, loot);
            _lootChannels.Add(loot.LootId, channelId);
        }
        return loot;
    }

    public IReadOnlyList<SharedLootDrop> GetUnclaimedLoot(Guid partyId, string channelId, string areaId)
    {
        lock (_gate)
            return _loot.Values.Where(drop => drop.PartyId == partyId && drop.ClaimedByCharacterId is null
                && StringComparer.OrdinalIgnoreCase.Equals(drop.AreaId, areaId)
                && StringComparer.OrdinalIgnoreCase.Equals(_lootChannels[drop.LootId], channelId)).ToArray();
    }

    public bool TryClaimLoot(Guid partyId, Guid lootId, Guid claimantCharacterId, out SharedLootDrop? claimed)
    {
        lock (_gate)
        {
            if (!_loot.TryGetValue(lootId, out var drop) || drop.PartyId != partyId || drop.ClaimedByCharacterId is not null)
            {
                claimed = null;
                return false;
            }
            claimed = drop with { ClaimedByCharacterId = claimantCharacterId };
            _loot[lootId] = claimed;
            return true;
        }
    }

    public static bool IsWithinShareRadius(Vector2 deathPosition, Vector2 memberPosition, float radiusMeters = DefaultShareRadiusMeters)
        => Vector2.DistanceSquared(deathPosition, memberPosition) <= radiusMeters * radiusMeters;

    public void ClearParty(Guid partyId)
    {
        lock (_gate)
        {
            foreach (var key in _snapshots.Keys.Where(key => key.PartyId == partyId).ToArray()) _snapshots.Remove(key);
            foreach (var id in _loot.Where(pair => pair.Value.PartyId == partyId).Select(pair => pair.Key).ToArray())
            {
                _loot.Remove(id);
                _lootChannels.Remove(id);
            }
        }
    }
}
