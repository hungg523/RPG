namespace Rpg.Core.Items;

public enum DropPoolMode
{
    Independent,
    WeightedPickOne,
    GuaranteedAll
}

public enum DropEntryKind
{
    BaseItem,
    Unique,
    AshmarkedRelic,
    Currency,
    Component,
    Gem,
    TableRef
}

public sealed record DropCondition(
    int MinAreaLevel = 0,
    int MaxAreaLevel = 0,
    int MinEndgameTier = 0,
    bool FirstKillOnly = false,
    IReadOnlyList<string>? RequiredMonsterTags = null,
    IReadOnlyList<string>? RequiredMonsterIds = null);

public sealed record DropTableEntryV2(
    DropEntryKind Kind,
    string RefId,
    int Weight = 100,
    int MinCount = 1,
    int MaxCount = 1,
    int TierWeightBonus = 0,
    int MinAreaLevel = 0,
    bool RequiresMythicAccess = false);

public sealed record DropPoolDef(
    string Id,
    DropPoolMode Mode,
    float Chance = 1.0f,
    int MinRolls = 1,
    int MaxRolls = 1,
    DropCondition? Condition = null,
    IReadOnlyList<DropTableEntryV2>? Entries = null);

public sealed record DropTableV2(
    string Id,
    string Description,
    int CommonWeight = 450,
    int MagicWeight = 420,
    int RareWeight = 125,
    int UniqueWeight = 5,
    IReadOnlyList<DropPoolDef>? Pools = null);

public sealed record ResolvedDropContext(
    string MonsterId,
    string MonsterKind,
    int AreaLevel,
    int EndgameTier,
    bool IsFirstKill,
    bool AllowMythic,
    float LootMultiplier = 1f,
    float ComponentDropMultiplier = 1f,
    IReadOnlyList<string>? MonsterTags = null);

public sealed record ResolvedDropResult(
    IReadOnlyList<string> BaseItemOrRarityRolls,
    IReadOnlyList<string> UniqueIds,
    IReadOnlyList<string> AshmarkedRelicIds,
    IReadOnlyList<(CurrencyOrbType Orb, int Count)> Currencies,
    IReadOnlyList<(string ComponentId, int Count)> Components,
    IReadOnlyList<string> GemIds);
