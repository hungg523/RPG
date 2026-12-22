using Rpg.Core.Common;

namespace Rpg.Core.Items;

/// <summary>
/// Deterministic nested drop-table resolver supporting Independent, WeightedPickOne, and GuaranteedAll pools,
/// cycle-guarded TableRef recursion, endgame tier weight scaling, and area/mythic/first-kill conditions.
/// </summary>
public static class DropTableResolver
{
    public static ResolvedDropResult ResolveTable(
        string tableId,
        IReadOnlyDictionary<string, DropTableV2> tables,
        ResolvedDropContext ctx,
        SeededRng rng,
        int maxDepth = 6)
    {
        var baseRolls = new List<string>();
        var uniques = new List<string>();
        var relics = new List<string>();
        var currencies = new List<(CurrencyOrbType Orb, int Count)>();
        var components = new List<(string ComponentId, int Count)>();
        var gems = new List<string>();
        var visited = new HashSet<string>(StringComparer.Ordinal);

        ResolveInternal(tableId, tables, ctx, rng, maxDepth, 0, visited, baseRolls, uniques, relics, currencies, components, gems);

        return new ResolvedDropResult(baseRolls, uniques, relics, currencies, components, gems);
    }

    public static CurrencyOrbType? RollCurrencyFromTable(
        DropTableV2 table,
        int endgameTier,
        SeededRng rng)
    {
        var pool = table.Pools?.FirstOrDefault(p => p.Entries is { Count: > 0 });
        if (pool?.Entries == null) return null;

        var candidates = pool.Entries
            .Where(e => e.Kind == DropEntryKind.Currency && ComputeEffectiveWeight(e, endgameTier) > 0)
            .ToList();
        if (candidates.Count == 0) return null;

        var picked = PickWeighted(candidates, endgameTier, rng);
        if (picked != null && CurrencyAliasResolver.TryResolveLegacyOrb(picked.RefId, out var orb))
            return orb;
        return null;
    }

    public static string? RollComponentFromTable(
        DropTableV2 table,
        int areaLevel,
        bool allowMythic,
        SeededRng rng)
    {
        var pool = table.Pools?.FirstOrDefault(p => p.Entries is { Count: > 0 });
        if (pool?.Entries == null) return null;

        var candidates = pool.Entries
            .Where(e => e.Kind == DropEntryKind.Component && IsEntryEligible(e, areaLevel, allowMythic, 0))
            .ToList();
        if (candidates.Count == 0) return null;

        return PickWeighted(candidates, 0, rng)?.RefId;
    }

    private static void ResolveInternal(
        string tableId,
        IReadOnlyDictionary<string, DropTableV2> tables,
        ResolvedDropContext ctx,
        SeededRng rng,
        int maxDepth,
        int depth,
        HashSet<string> visited,
        List<string> baseRolls,
        List<string> uniques,
        List<string> relics,
        List<(CurrencyOrbType Orb, int Count)> currencies,
        List<(string ComponentId, int Count)> components,
        List<string> gems)
    {
        if (depth > maxDepth || !tables.TryGetValue(tableId, out var table) || table.Pools == null)
            return;
        if (!visited.Add(tableId))
            return;

        try
        {
            foreach (var pool in table.Pools)
            {
                if (pool.Entries == null || pool.Entries.Count == 0) continue;
                if (!MatchesCondition(pool.Condition, ctx)) continue;

                float effectiveChance = pool.Chance >= 1f
                    ? 1f
                    : Math.Clamp(pool.Chance * (IsPureLootPool(pool) ? MathF.Max(1f, ctx.LootMultiplier) : 1f), 0f, 1f);

                if (effectiveChance < 1f && rng.NextFloat() > effectiveChance)
                    continue;

                int minR = Math.Max(0, pool.MinRolls);
                int maxR = Math.Max(minR, pool.MaxRolls);
                int rolls = maxR > minR ? rng.NextInt(minR, maxR + 1) : minR;

                if (IsComponentOnlyPool(pool) && ctx.ComponentDropMultiplier > 1f && rolls > 0)
                {
                    float scaled = rolls * Math.Clamp(ctx.ComponentDropMultiplier, 1f, 5f);
                    int whole = (int)MathF.Floor(scaled);
                    if (rng.NextFloat() < scaled - whole) whole++;
                    rolls = Math.Max(rolls, whole);
                }

                for (int r = 0; r < rolls; r++)
                {
                    switch (pool.Mode)
                    {
                        case DropPoolMode.GuaranteedAll:
                            foreach (var entry in pool.Entries)
                            {
                                if (IsEntryEligible(entry, ctx.AreaLevel, ctx.AllowMythic, ctx.EndgameTier))
                                    EmitEntry(entry, tables, ctx, rng, maxDepth, depth, visited, baseRolls, uniques, relics, currencies, components, gems);
                            }
                            break;

                        case DropPoolMode.Independent:
                            foreach (var entry in pool.Entries)
                            {
                                if (!IsEntryEligible(entry, ctx.AreaLevel, ctx.AllowMythic, ctx.EndgameTier)) continue;
                                int effW = ComputeEffectiveWeight(entry, ctx.EndgameTier);
                                if (effW >= 100 || rng.NextInt(0, 100) < effW)
                                    EmitEntry(entry, tables, ctx, rng, maxDepth, depth, visited, baseRolls, uniques, relics, currencies, components, gems);
                            }
                            break;

                        case DropPoolMode.WeightedPickOne:
                        default:
                            var eligible = pool.Entries
                                .Where(e => IsEntryEligible(e, ctx.AreaLevel, ctx.AllowMythic, ctx.EndgameTier))
                                .ToList();
                            var picked = PickWeighted(eligible, ctx.EndgameTier, rng);
                            if (picked != null)
                                EmitEntry(picked, tables, ctx, rng, maxDepth, depth, visited, baseRolls, uniques, relics, currencies, components, gems);
                            break;
                    }
                }
            }
        }
        finally
        {
            visited.Remove(tableId);
        }
    }

    private static void EmitEntry(
        DropTableEntryV2 entry,
        IReadOnlyDictionary<string, DropTableV2> tables,
        ResolvedDropContext ctx,
        SeededRng rng,
        int maxDepth,
        int depth,
        HashSet<string> visited,
        List<string> baseRolls,
        List<string> uniques,
        List<string> relics,
        List<(CurrencyOrbType Orb, int Count)> currencies,
        List<(string ComponentId, int Count)> components,
        List<string> gems)
    {
        int minC = Math.Max(1, entry.MinCount);
        int maxC = Math.Max(minC, entry.MaxCount);
        int count = maxC > minC ? rng.NextInt(minC, maxC + 1) : minC;

        switch (entry.Kind)
        {
            case DropEntryKind.TableRef:
                for (int i = 0; i < count; i++)
                    ResolveInternal(entry.RefId, tables, ctx, rng, maxDepth, depth + 1, visited, baseRolls, uniques, relics, currencies, components, gems);
                break;

            case DropEntryKind.BaseItem:
                for (int i = 0; i < count; i++) baseRolls.Add(entry.RefId);
                break;

            case DropEntryKind.Unique:
                for (int i = 0; i < count; i++) uniques.Add(entry.RefId);
                break;

            case DropEntryKind.AshmarkedRelic:
                for (int i = 0; i < count; i++) relics.Add(entry.RefId);
                break;

            case DropEntryKind.Currency:
                if (CurrencyAliasResolver.TryResolveLegacyOrb(entry.RefId, out var orb))
                    currencies.Add((orb, count));
                break;

            case DropEntryKind.Component:
                components.Add((entry.RefId, count));
                break;

            case DropEntryKind.Gem:
                for (int i = 0; i < count; i++) gems.Add(entry.RefId);
                break;
        }
    }

    private static bool MatchesCondition(DropCondition? cond, ResolvedDropContext ctx)
    {
        if (cond == null) return true;
        if (cond.MinAreaLevel > 0 && ctx.AreaLevel < cond.MinAreaLevel) return false;
        if (cond.MaxAreaLevel > 0 && ctx.AreaLevel > cond.MaxAreaLevel) return false;
        if (cond.MinEndgameTier > 0 && ctx.EndgameTier < cond.MinEndgameTier) return false;
        if (cond.FirstKillOnly && !ctx.IsFirstKill) return false;
        if (cond.RequiredMonsterIds is { Count: > 0 } &&
            !cond.RequiredMonsterIds.Contains(ctx.MonsterId, StringComparer.OrdinalIgnoreCase))
            return false;
        if (cond.RequiredMonsterTags is { Count: > 0 })
        {
            if (ctx.MonsterTags == null || ctx.MonsterTags.Count == 0) return false;
            bool anyTag = cond.RequiredMonsterTags.Any(t => ctx.MonsterTags.Contains(t, StringComparer.OrdinalIgnoreCase));
            if (!anyTag) return false;
        }
        return true;
    }

    private static bool IsEntryEligible(DropTableEntryV2 entry, int areaLevel, bool allowMythic, int endgameTier)
    {
        if (entry.RequiresMythicAccess && !allowMythic && areaLevel < entry.MinAreaLevel) return false;
        if (!entry.RequiresMythicAccess && entry.MinAreaLevel > 0 && areaLevel < entry.MinAreaLevel) return false;
        return ComputeEffectiveWeight(entry, endgameTier) > 0;
    }

    private static int ComputeEffectiveWeight(DropTableEntryV2 entry, int endgameTier)
        => Math.Max(0, entry.Weight + Math.Max(0, endgameTier) * entry.TierWeightBonus);

    private static DropTableEntryV2? PickWeighted(IReadOnlyList<DropTableEntryV2> entries, int endgameTier, SeededRng rng)
    {
        if (entries.Count == 0) return null;
        int total = 0;
        foreach (var e in entries) total += ComputeEffectiveWeight(e, endgameTier);
        if (total <= 0) return null;

        int roll = rng.NextInt(0, total);
        foreach (var e in entries)
        {
            int w = ComputeEffectiveWeight(e, endgameTier);
            if (roll < w) return e;
            roll -= w;
        }
        return entries[^1];
    }

    private static bool IsComponentOnlyPool(DropPoolDef pool)
        => pool.Entries != null && pool.Entries.All(e =>
            e.Kind == DropEntryKind.Component ||
            (e.Kind == DropEntryKind.TableRef && e.RefId.Contains("COMPONENT", StringComparison.OrdinalIgnoreCase)));

    private static bool IsPureLootPool(DropPoolDef pool)
        => pool.Entries != null && pool.Entries.All(e => e.Kind is DropEntryKind.Unique or DropEntryKind.BaseItem);
}
