using Rpg.Application.Contracts;

namespace Rpg.Application.Channels;

public sealed record ChannelDefinition(
    string Id,
    string Code,
    string Name,
    string Region,
    int MaxPlayers,
    string Kind,
    string Description);

public sealed record ChannelSummaryDto(
    string Id,
    string Code,
    string Name,
    string Region,
    string Kind,
    string Description,
    int OnlinePlayers,
    int MaxPlayers,
    string LoadStatus,
    IReadOnlyDictionary<string, int> AreaPopulation);

public sealed record OtherPlayerDto(
    Guid CharacterId,
    string Name,
    string Archetype,
    int Level,
    Vec2Dto Position,
    float Health,
    float MaxHealth,
    bool IsAlive,
    bool InCombat,
    string AreaId);

public sealed record ChannelChatMessageDto(
    Guid Id,
    string ChannelId,
    string Scope,
    string AreaId,
    Guid SenderCharacterId,
    string SenderName,
    string SenderArchetype,
    string Message,
    DateTimeOffset SentAtUtc);
