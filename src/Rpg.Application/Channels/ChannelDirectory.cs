using System.Collections.Concurrent;
using System.Numerics;
using Rpg.Application.Contracts;

namespace Rpg.Application.Channels;

/// <summary>
/// Thread-safe registry of online Realm Channels, live player presence, deterministic
/// shared channel map seeds, and bounded in-memory channel/area chat logs.
/// </summary>
public sealed class ChannelDirectory
{
    private const int MaxChatHistoryPerChannel = 60;
    private const int MaxChatMessageLength = 240;

    private sealed class PlayerPresenceEntry
    {
        public required Guid CharacterId { get; init; }
        public required Guid UserId { get; init; }
        public required string ChannelId { get; set; }
        public required string Name { get; set; }
        public required string Archetype { get; set; }
        public int Level { get; set; }
        public string AreaId { get; set; } = "AR01";
        public bool IsPrivateInstance { get; set; }
        public bool IsTown { get; set; }
        public Guid? FieldZoneId { get; set; }
        public Vector2 Position { get; set; }
        public float Health { get; set; }
        public float MaxHealth { get; set; }
        public bool IsAlive { get; set; } = true;
        public bool InCombat { get; set; }
    }

    private readonly object _gate = new();
    private readonly Dictionary<string, ChannelDefinition> _channels = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<ChannelDefinition> _orderedChannels = [];
    private readonly Dictionary<Guid, PlayerPresenceEntry> _presence = new();
    private readonly ConcurrentDictionary<string, LinkedList<ChannelChatMessageDto>> _chatLogs = new(StringComparer.OrdinalIgnoreCase);

    public ChannelDirectory(IEnumerable<ChannelDefinition>? definitions = null)
    {
        var list = (definitions ?? CreateDefaultChannels()).ToList();
        if (list.Count == 0) list = CreateDefaultChannels().ToList();

        foreach (var def in list)
        {
            if (string.IsNullOrWhiteSpace(def.Id)) continue;
            string normalizedId = def.Id.Trim().ToLowerInvariant();
            var normalized = def with { Id = normalizedId };
            if (_channels.ContainsKey(normalizedId)) continue;
            _channels[normalizedId] = normalized;
            _orderedChannels.Add(normalized);
            _chatLogs[normalizedId] = new LinkedList<ChannelChatMessageDto>();
        }
    }

    public static IReadOnlyList<ChannelDefinition> CreateDefaultChannels() =>
    [
        new("ch-01", "CH-01", "Hearthfall", "SEA", 100, "Standard", "Primary sanctuary realm for campaigns and town trade."),
        new("ch-02", "CH-02", "Ashen Spire", "SEA", 100, "Standard", "Secondary realm balanced for party expeditions."),
        new("ch-03", "CH-03", "Iron Watch", "SEA", 100, "Standard", "High-tier farming and endgame mapping channel."),
        new("ch-04", "CH-04", "Ember Rift", "SEA", 60, "Hardcore", "Low-population realm tuned for boss practice.")
    ];

    public string GetDefaultChannelId() => _orderedChannels[0].Id;

    public ChannelDefinition? GetDefinition(string? channelId)
    {
        if (string.IsNullOrWhiteSpace(channelId)) return null;
        return _channels.TryGetValue(channelId.Trim().ToLowerInvariant(), out var def) ? def : null;
    }

    public IReadOnlyList<ChannelSummaryDto> ListChannels()
    {
        lock (_gate)
        {
            return _orderedChannels.Select(BuildSummaryUnsafe).ToList();
        }
    }

    public ChannelSummaryDto? GetChannelSummary(string? channelId)
    {
        var def = GetDefinition(channelId);
        if (def == null) return null;
        lock (_gate)
        {
            return BuildSummaryUnsafe(def);
        }
    }

    public bool TryJoinOrMoveChannel(
        string channelId,
        Guid characterId,
        Guid userId,
        string name,
        string archetype,
        int level,
        string areaId,
        bool isPrivateInstance,
        out ChannelDefinition? resolved,
        out string error,
        bool isTown = false,
        Guid? fieldZoneId = null)
    {
        var def = GetDefinition(channelId);
        resolved = def;
        if (def == null)
        {
            error = $"Channel '{channelId}' does not exist.";
            return false;
        }

        lock (_gate)
        {
            _presence.TryGetValue(characterId, out var existing);
            bool alreadyInTarget = existing != null &&
                existing.ChannelId.Equals(def.Id, StringComparison.OrdinalIgnoreCase);

            if (!alreadyInTarget)
            {
                int count = _presence.Values.Count(p => p.ChannelId.Equals(def.Id, StringComparison.OrdinalIgnoreCase));
                if (count >= def.MaxPlayers)
                {
                    error = $"CHANNEL_FULL: {def.Code} ({def.Name}) is currently at capacity ({count}/{def.MaxPlayers}).";
                    return false;
                }
            }

            if (existing == null)
            {
                _presence[characterId] = new PlayerPresenceEntry
                {
                    CharacterId = characterId,
                    UserId = userId,
                    ChannelId = def.Id,
                    Name = name,
                    Archetype = archetype,
                    Level = level,
                    AreaId = areaId,
                    IsPrivateInstance = isPrivateInstance,
                    IsTown = isTown,
                    FieldZoneId = fieldZoneId
                };
            }
            else
            {
                existing.ChannelId = def.Id;
                existing.Name = name;
                existing.Archetype = archetype;
                existing.Level = level;
                existing.AreaId = areaId;
                existing.IsPrivateInstance = isPrivateInstance;
                existing.IsTown = isTown;
                existing.FieldZoneId = fieldZoneId;
            }
        }

        error = string.Empty;
        return true;
    }

    public void UpdatePresence(
        Guid characterId,
        string channelId,
        string name,
        string archetype,
        int level,
        string areaId,
        bool isPrivateInstance,
        Vector2 position,
        float health,
        float maxHealth,
        bool isAlive,
        bool inCombat,
        Guid? userId = null,
        bool isTown = false,
        Guid? fieldZoneId = null)
    {
        lock (_gate)
        {
            if (!_presence.TryGetValue(characterId, out var entry))
            {
                if (!userId.HasValue || string.IsNullOrWhiteSpace(channelId) ||
                    !_channels.TryGetValue(channelId.Trim().ToLowerInvariant(), out var def))
                {
                    return;
                }

                entry = new PlayerPresenceEntry
                {
                    CharacterId = characterId,
                    UserId = userId.Value,
                    ChannelId = def.Id,
                    Name = name,
                    Archetype = archetype
                };
                _presence[characterId] = entry;
            }
            entry.ChannelId = channelId.ToLowerInvariant();
            entry.Name = name;
            entry.Archetype = archetype;
            entry.Level = level;
            entry.AreaId = areaId;
            entry.IsPrivateInstance = isPrivateInstance;
            entry.IsTown = isTown;
            entry.FieldZoneId = fieldZoneId;
            entry.Position = position;
            entry.Health = health;
            entry.MaxHealth = maxHealth;
            entry.IsAlive = isAlive;
            entry.InCombat = inCombat;
        }
    }

    public void LeaveChannel(Guid characterId)
    {
        lock (_gate)
        {
            _presence.Remove(characterId);
        }
    }

    public IReadOnlyList<OtherPlayerDto> GetOtherPlayersInArea(
        string channelId,
        string areaId,
        Guid excludeCharacterId,
        bool isTown = false,
        Guid? fieldZoneId = null)
    {
        if (string.IsNullOrWhiteSpace(channelId) || string.IsNullOrWhiteSpace(areaId))
            return [];
        if (!isTown && !fieldZoneId.HasValue) return [];

        lock (_gate)
        {
            var result = new List<OtherPlayerDto>();
            foreach (var p in _presence.Values)
            {
                if (p.CharacterId == excludeCharacterId) continue;
                if (isTown)
                {
                    if (!p.IsTown || p.IsPrivateInstance || !p.ChannelId.Equals(channelId, StringComparison.OrdinalIgnoreCase) || !p.AreaId.Equals(areaId, StringComparison.OrdinalIgnoreCase)) continue;
                }
                else if (p.IsTown || p.FieldZoneId != fieldZoneId) continue;

                result.Add(new OtherPlayerDto(
                    p.CharacterId,
                    p.Name,
                    p.Archetype,
                    p.Level,
                    new Vec2Dto(p.Position.X, p.Position.Y),
                    p.Health,
                    p.MaxHealth,
                    p.IsAlive,
                    p.InCombat,
                    p.AreaId));
            }
            return result;
        }
    }

    /// <summary>
    /// Computes a deterministic non-zero 64-bit FNV-1a seed for a shared `(channelId, areaId)` map
    /// so every player in the same channel and area sees identical terrain walls, bridges, and portals.
    /// </summary>
    public static ulong GetSharedAreaSeed(string channelId, string areaId)
    {
        string key = $"ashwalker::{channelId.Trim().ToLowerInvariant()}::{areaId.Trim().ToUpperInvariant()}";
        ulong hash = 14695981039346656037UL;
        foreach (char c in key)
        {
            hash ^= c;
            hash *= 1099511628211UL;
        }
        return hash == 0 ? 1UL : hash;
    }

    public ChannelChatMessageDto? RecordChat(
        string channelId,
        string scope,
        string areaId,
        Guid senderCharacterId,
        string senderName,
        string senderArchetype,
        string rawMessage)
    {
        var def = GetDefinition(channelId);
        if (def == null) return null;

        string clean = (rawMessage ?? string.Empty).Trim();
        if (clean.Length == 0) return null;
        if (clean.Length > MaxChatMessageLength) clean = clean[..MaxChatMessageLength];

        string normalizedScope = scope.Equals("Area", StringComparison.OrdinalIgnoreCase) ? "Area" : "Channel";
        var msg = new ChannelChatMessageDto(
            Guid.NewGuid(),
            def.Id,
            normalizedScope,
            areaId,
            senderCharacterId,
            senderName,
            senderArchetype,
            clean,
            DateTimeOffset.UtcNow);

        var log = _chatLogs.GetOrAdd(def.Id, _ => new LinkedList<ChannelChatMessageDto>());
        lock (log)
        {
            log.AddLast(msg);
            while (log.Count > MaxChatHistoryPerChannel)
                log.RemoveFirst();
        }
        return msg;
    }

    public IReadOnlyList<ChannelChatMessageDto> GetRecentChat(string channelId, string? areaId = null, int limit = 30)
    {
        var def = GetDefinition(channelId);
        if (def == null) return [];
        if (!_chatLogs.TryGetValue(def.Id, out var log)) return [];

        lock (log)
        {
            IEnumerable<ChannelChatMessageDto> query = log;
            if (!string.IsNullOrWhiteSpace(areaId))
            {
                query = query.Where(m => m.Scope != "Area" || m.AreaId.Equals(areaId, StringComparison.OrdinalIgnoreCase));
            }
            return query.TakeLast(Math.Clamp(limit, 1, MaxChatHistoryPerChannel)).ToList();
        }
    }

    private ChannelSummaryDto BuildSummaryUnsafe(ChannelDefinition def)
    {
        int online = 0;
        var areaPop = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var p in _presence.Values)
        {
            if (!p.ChannelId.Equals(def.Id, StringComparison.OrdinalIgnoreCase)) continue;
            online++;
            areaPop[p.AreaId] = areaPop.GetValueOrDefault(p.AreaId, 0) + 1;
        }

        float ratio = def.MaxPlayers > 0 ? (float)online / def.MaxPlayers : 1f;
        string load = online >= def.MaxPlayers
            ? "Full"
            : ratio >= 0.75f
                ? "Crowded"
                : ratio >= 0.40f
                    ? "Busy"
                    : "Smooth";

        return new ChannelSummaryDto(
            def.Id,
            def.Code,
            def.Name,
            def.Region,
            def.Kind,
            def.Description,
            online,
            def.MaxPlayers,
            load,
            areaPop);
    }
}
