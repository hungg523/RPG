using Rpg.Core.World;

namespace Rpg.Application.Contracts;

public sealed record CatalogSkillDto(
    string Id,
    string Name,
    string Description,
    string DamageType,
    float ResourceCost,
    float Cooldown,
    float AreaOfEffect,
    float RangeMeters,
    IReadOnlyList<string> Tags,
    int RequiredLevel);

public sealed record CatalogSupportDto(
    string Id,
    string Name,
    IReadOnlyList<string> RequiredTags,
    IReadOnlyList<string> ExcludedTags);

public sealed record CatalogPassiveNodeDto(
    string Id,
    string Name,
    string Description,
    string Branch,
    string Prerequisite,
    string PrerequisiteNodeId,
    IReadOnlyList<string> AlternativeNodes,
    bool IsKeystone,
    float UiX,
    float UiY);

public sealed record CatalogFishboneNodeDto(
    string Id,
    string CoreSkillId,
    string Name,
    string Description,
    string Lane,
    int ColumnIndex,
    string ParentNodeId,
    string ExclusiveWithNodeId,
    int MaxRank,
    int AddedProjectilesPerRank,
    int AddedPiercePerRank,
    float AreaRadiusBonusPerRank,
    float CooldownReductionPerRank,
    string? ConvertedDamageType);

public sealed record CatalogMapDto(
    string Id,
    string Name,
    string NameKey,
    string Kind,
    int RecommendedLevel,
    string Tileset,
    string Layout,
    string? BossId,
    IReadOnlyList<string> Exits,
    bool IsHub,
    bool IsPinnacle,
    float AtlasX,
    float AtlasY);

public sealed record CatalogComponentDto(
    string Id,
    string Name,
    IReadOnlyList<string> ApplicableSlots,
    string Description,
    IReadOnlyList<string>? TargetCoreSkillIds);

public sealed record CatalogCanonicalCurrencyDto(
    string Id,
    string DisplayName,
    string IconId,
    string? LegacyOrb,
    bool IsCraftingOrb,
    int BurnFeePercent,
    long SubunitValue,
    bool IsPrimaryTradeUnit);

public sealed record CatalogQuestDto(
    string Id,
    string ActId,
    string Category,
    string Title,
    string? GiverNpcId,
    string? TurnInNpcId);

public sealed record CatalogLoreEntryDto(
    string Id,
    string Kind,
    string Name,
    string NameKey,
    string BodyKey,
    string IntroKey,
    string UnlockEvent,
    string UnlockRefId,
    bool Hidden);

public sealed record CatalogAchievementDto(
    string Id,
    string Name,
    string NameKey,
    string Description,
    string DescriptionKey,
    string Category,
    bool Hidden,
    string RewardText);

public sealed record CatalogMonsterDto(
    string Id,
    string Name,
    string NameKey,
    string Kind,
    float MaxHealth,
    float BaseDamage,
    IReadOnlyDictionary<string, float> Resistances);

public sealed record CatalogCrucibleRecipeDto(
    string BlueprintId,
    string ResultComponentId,
    IReadOnlyList<string> RequiredMaterials,
    int RequiredMasteryRank,
    string PrimaryFamily);

public sealed record CatalogResponseDto(
    string SchemaVersion,
    string ContentVersion,
    IReadOnlyList<CatalogSkillDto> Skills,
    IReadOnlyList<CatalogSupportDto> Supports,
    IReadOnlyList<CatalogPassiveNodeDto> PassiveNodes,
    IReadOnlyList<CatalogFishboneNodeDto> FishboneNodes,
    IReadOnlyList<CatalogMapDto> Maps,
    IReadOnlyList<CatalogComponentDto> Components,
    IReadOnlyList<string> Currencies,
    IReadOnlyList<CatalogCanonicalCurrencyDto> CanonicalCurrencies,
    IReadOnlyList<NpcDefinition> Npcs,
    IReadOnlyList<CatalogQuestDto> Quests,
    IReadOnlyList<CatalogLoreEntryDto>? LoreEntries = null,
    IReadOnlyList<CatalogAchievementDto>? Achievements = null,
    IReadOnlyList<CatalogMonsterDto>? Monsters = null,
    IReadOnlyList<CatalogCrucibleRecipeDto>? CrucibleRecipes = null);

public sealed record LocaleResponseDto(string Locale, IReadOnlyDictionary<string, string> Entries);

public sealed record HealthStatusDto(string Status, int ActiveInstances, IReadOnlyList<string> Modules);

public sealed record StatusMessageDto(string Status);

public sealed record DevPromoteSelfResponseDto(Guid UserId, string Role, string Message);

public sealed record AdminHubMetricsDto(long ActiveConnections, long RateLimitedCalls, long RejectedInvalidPayloads);

public sealed record AdminInstanceSummaryDto(
    int ActiveInstances,
    int TotalConnectedClients,
    double AvgTickMs,
    double MaxTickMs,
    long TotalDroppedBroadcasts);

public sealed record DeepHealthResponseDto(
    bool CanConnect,
    bool DbConnected,
    string? QuickCheck,
    long DatabaseBytes,
    long WalBytes,
    int Users,
    int Characters,
    int ActiveMarketListings,
    int PendingPayouts,
    int LiveEvents,
    int EconomyAuditLogs,
    AdminHubMetricsDto Hub,
    AdminInstanceSummaryDto Instances,
    IReadOnlyList<string> Modules,
    double WorkingSetMb,
    double UptimeSeconds);

public sealed record ServerStatusDto(
    bool IsAcceptingPlayers,
    string Status,
    string? Reason,
    DateTimeOffset? UpdatedAtUtc,
    string? UpdatedBy,
    int ActiveInstances);

public sealed record ServerStopRequestDto(
    string? Reason = null,
    bool DrainInstances = true);

public sealed record ServerControlActionResponseDto(
    ServerStatusDto Server,
    int DrainedInstances,
    string Message);
