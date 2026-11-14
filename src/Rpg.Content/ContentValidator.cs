using System.Text.RegularExpressions;
using Rpg.Core.Common;
using Rpg.Core.Items;
using Rpg.Core.Progression;
using Rpg.Core.Skills;
using Rpg.Core.Stats;
using Rpg.Core.Status;
using Rpg.Core.World;

namespace Rpg.Content;

public sealed record ContentValidationReport(
    bool Passed,
    bool L1SchemaPassed,
    bool L2CrossRefPassed,
    bool L3SemanticPassed,
    bool L4LintPassed,
    IReadOnlyList<string> Errors,
    IReadOnlyList<string> Warnings);

/// <summary>
/// Four-gate Content Validator implementing L1 (Schema/Patterns), L2 (Cross-Reference),
/// L3 (Business Semantics), and L4 (CI Counts, Telegraph & Lore Lint) from `18` §4 and `23` §8.
/// </summary>
public static partial class ContentValidator
{
    private static readonly Regex SkillIdRx = GeneratedSkillRegex();
    private static readonly Regex SupportIdRx = GeneratedSupportRegex();
    private static readonly Regex StatusIdRx = GeneratedStatusRegex();
    private static readonly Regex TriggerIdRx = GeneratedTriggerRegex();
    private static readonly Regex PassiveIdRx = GeneratedPassiveRegex();
    private static readonly Regex BaseItemIdRx = GeneratedBaseItemRegex();
    private static readonly Regex AffixIdRx = GeneratedAffixRegex();
    private static readonly Regex UniqueIdRx = GeneratedUniqueRegex();
    private static readonly Regex MonsterIdRx = GeneratedMonsterRegex();
    private static readonly Regex MonsterModIdRx = GeneratedMonsterModRegex();
    private static readonly Regex LootTableIdRx = GeneratedLootTableRegex();
    private static readonly Regex MapIdRx = GeneratedMapRegex();
    private static readonly Regex ActIdRx = GeneratedActRegex();
    private static readonly Regex MapModIdRx = GeneratedMapModRegex();
    private static readonly Regex HazardIdRx = GeneratedHazardRegex();
    private static readonly Regex AchIdRx = GeneratedAchRegex();
    private static readonly Regex LoreIdRx = GeneratedLoreRegex();

    public static ContentValidationReport Validate(ContentRegistry reg, bool strictSliceCounts = true)
    {
        var l1Errors = new List<string>();
        var l2Errors = new List<string>();
        var l3Errors = new List<string>();
        var l4Errors = new List<string>();
        var warnings = new List<string>();

        ValidateL1(reg, l1Errors);
        ValidateL2(reg, l2Errors);
        ValidateL3(reg, l3Errors);
        ValidateL4(reg, l4Errors, warnings, strictSliceCounts);

        var allErrors = new List<string>(l1Errors.Count + l2Errors.Count + l3Errors.Count + l4Errors.Count);
        allErrors.AddRange(l1Errors.Select(e => $"[L1] {e}"));
        allErrors.AddRange(l2Errors.Select(e => $"[L2] {e}"));
        allErrors.AddRange(l3Errors.Select(e => $"[L3] {e}"));
        allErrors.AddRange(l4Errors.Select(e => $"[L4] {e}"));

        return new ContentValidationReport(
            allErrors.Count == 0,
            l1Errors.Count == 0,
            l2Errors.Count == 0,
            l3Errors.Count == 0,
            l4Errors.Count == 0,
            allErrors,
            warnings);
    }

    private static void ValidateL1(ContentRegistry reg, List<string> errors)
    {
        // Global uniqueness check across all IDs (`18` §2.2)
        var seenIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (string id in reg.EnumerateAllIds())
        {
            if (!seenIds.Add(id))
            {
                errors.Add($"Duplicate content ID across catalog: {id}");
            }
        }

        foreach (var s in reg.Skills.Values)
        {
            if (!SkillIdRx.IsMatch(s.Id)) errors.Add($"Invalid Skill ID: {s.Id}");
            if (s.BaseDamage < 0 || s.Cooldown < 0 || s.ResourceCost < 0) errors.Add($"Skill {s.Id} has negative base numbers.");
            if (s.Tags.Count == 0) errors.Add($"Skill {s.Id} must have >= 1 tag.");
        }
        foreach (var sup in reg.Supports.Values)
        {
            if (!SupportIdRx.IsMatch(sup.Id)) errors.Add($"Invalid Support ID: {sup.Id}");
            if (sup.Modifiers.Count == 0) errors.Add($"Support {sup.Id} must have >= 1 modifier.");
        }
        foreach (var ste in reg.StatusEffects.Values)
        {
            if (!StatusIdRx.IsMatch(ste.Id)) errors.Add($"Invalid Status ID: {ste.Id}");
            if (ste.DurationSeconds < 0 || ste.MaxStacks is < 1 or > 20) errors.Add($"Status {ste.Id} out of bounds.");
        }
        foreach (var trg in reg.Triggers.Values)
        {
            if (!TriggerIdRx.IsMatch(trg.Id)) errors.Add($"Invalid Trigger ID: {trg.Id}");
            if (trg.Effects.Count == 0) errors.Add($"Trigger {trg.Id} requires >= 1 effect.");
        }
        foreach (var pns in reg.PassiveNodes.Values)
        {
            if (!PassiveIdRx.IsMatch(pns.Id)) errors.Add($"Invalid Passive ID: {pns.Id}");
        }
        foreach (var b in reg.BaseItems.Values)
        {
            if (!BaseItemIdRx.IsMatch(b.Id)) errors.Add($"Invalid BaseItem ID: {b.Id}");
            if (b.Width is < 1 or > 4 || b.Height is < 1 or > 4) errors.Add($"BaseItem {b.Id} has invalid grid dimensions.");
        }
        foreach (var afx in reg.Affixes.Values)
        {
            if (!AffixIdRx.IsMatch(afx.Id)) errors.Add($"Invalid Affix ID: {afx.Id}");
            if (afx.Tiers.Count == 0) errors.Add($"Affix {afx.Id} requires >= 1 tier.");
        }
        foreach (var u in reg.UniqueItems.Values)
        {
            if (!UniqueIdRx.IsMatch(u.Id)) errors.Add($"Invalid Unique ID: {u.Id}");
            if (u.RequiredItemLevel is < 1 or > 80 || u.UniqueEffects.Count == 0) errors.Add($"Unique {u.Id} invalid.");
        }
        foreach (var m in reg.Monsters.Values)
        {
            if (!MonsterIdRx.IsMatch(m.Id)) errors.Add($"Invalid Monster ID: {m.Id}");
            if (m.MaxHealth <= 0) errors.Add($"Monster {m.Id} health <= 0.");
        }
        foreach (var mm in reg.MonsterMods.Values)
        {
            if (!MonsterModIdRx.IsMatch(mm.Id)) errors.Add($"Invalid MonsterMod ID: {mm.Id}");
        }
        foreach (var lt in reg.LootTables.Values)
        {
            if (!LootTableIdRx.IsMatch(lt.Id)) errors.Add($"Invalid LootTable ID: {lt.Id}");
            if (lt.Entries.Count == 0) errors.Add($"LootTable {lt.Id} empty.");
        }
        foreach (var map in reg.Maps.Values)
        {
            if (!MapIdRx.IsMatch(map.Id)) errors.Add($"Invalid Map ID: {map.Id}");
            if (map.SpawnBudget < 1 || map.RecommendedLevel is < 1 or > 80) errors.Add($"Map {map.Id} invalid budget/level.");
        }
        foreach (var act in reg.Acts.Values)
        {
            if (!ActIdRx.IsMatch(act.Id)) errors.Add($"Invalid Act ID: {act.Id}");
        }
        foreach (var mpd in reg.MapModifiers.Values)
        {
            if (!MapModIdRx.IsMatch(mpd.Id)) errors.Add($"Invalid MapModifier ID: {mpd.Id}");
        }
        foreach (var hz in reg.Hazards.Values)
        {
            if (!HazardIdRx.IsMatch(hz.Id)) errors.Add($"Invalid Hazard ID: {hz.Id}");
        }
        foreach (var ach in reg.Achievements.Values)
        {
            if (!AchIdRx.IsMatch(ach.Id)) errors.Add($"Invalid Achievement ID: {ach.Id}");
        }
        foreach (var lre in reg.LoreEntries.Values)
        {
            if (!LoreIdRx.IsMatch(lre.Id)) errors.Add($"Invalid Lore ID: {lre.Id}");
        }
    }

    private static void ValidateL2(ContentRegistry reg, List<string> errors)
    {
        foreach (var sk in reg.Skills.Values)
        {
            foreach (var ef in sk.Effects)
            {
                if (!string.IsNullOrEmpty(ef.StatusId) && !reg.StatusEffects.ContainsKey(ef.StatusId))
                    errors.Add($"Skill {sk.Id} references unknown status {ef.StatusId}.");
                if (!string.IsNullOrEmpty(ef.MonsterId) && !reg.Monsters.ContainsKey(ef.MonsterId))
                    errors.Add($"Skill {sk.Id} references unknown summon monster {ef.MonsterId}.");
            }
        }

        foreach (var trg in reg.Triggers.Values)
        {
            foreach (var ef in trg.Effects)
            {
                if (!string.IsNullOrEmpty(ef.StatusId) && !reg.StatusEffects.ContainsKey(ef.StatusId))
                    errors.Add($"Trigger {trg.Id} references unknown status {ef.StatusId}.");
            }
        }

        foreach (var p in reg.PassiveNodes.Values)
        {
            if (p.Prerequisite != PassivePrerequisiteKind.None && !reg.PassiveNodes.ContainsKey(p.PrerequisiteNodeId))
                errors.Add($"Passive {p.Id} prerequisite {p.PrerequisiteNodeId} missing.");
            foreach (var alt in p.AlternativeNodes)
            {
                if (!reg.PassiveNodes.ContainsKey(alt))
                    errors.Add($"Passive {p.Id} alternative node {alt} missing.");
            }
        }

        foreach (var u in reg.UniqueItems.Values)
        {
            if (!reg.BaseItems.ContainsKey(u.BaseItemId))
                errors.Add($"Unique {u.Id} base item {u.BaseItemId} missing.");
        }

        foreach (var m in reg.Monsters.Values)
        {
            foreach (var skId in m.SkillIds)
            {
                if (skId.StartsWith("SKL", StringComparison.Ordinal) && !reg.Skills.ContainsKey(skId))
                    errors.Add($"Monster {m.Id} skill {skId} missing.");
            }
        }

        var areasInActs = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var act in reg.Acts.Values)
        {
            foreach (var ar in act.AreaIds)
            {
                if (!reg.Maps.ContainsKey(ar))
                    errors.Add($"Act {act.Id} area {ar} missing.");
                if (areasInActs.TryGetValue(ar, out var otherAct))
                    errors.Add($"Area {ar} assigned to multiple acts: {otherAct} & {act.Id} (T-ACT1).");
                else
                    areasInActs[ar] = act.Id;
            }
        }

        foreach (var map in reg.Maps.Values)
        {
            if (!reg.LootTables.ContainsKey(map.SpawnTableId))
                errors.Add($"Map {map.Id} spawn table {map.SpawnTableId} missing.");
            if (!reg.LootTables.ContainsKey(map.LootTableId))
                errors.Add($"Map {map.Id} loot table {map.LootTableId} missing.");
            if (!string.IsNullOrEmpty(map.BossId) && !reg.Monsters.ContainsKey(map.BossId))
                errors.Add($"Map {map.Id} boss {map.BossId} missing.");
            foreach (var ex in map.Exits)
            {
                if (!reg.Maps.ContainsKey(ex.ToAreaId))
                    errors.Add($"Map {map.Id} exit {ex.ToAreaId} missing.");
            }
        }

        foreach (var hz in reg.Hazards.Values)
        {
            if (!string.IsNullOrEmpty(hz.StatusId) && !reg.StatusEffects.ContainsKey(hz.StatusId))
                errors.Add($"Hazard {hz.Id} status {hz.StatusId} missing.");
        }

        foreach (var lore in reg.LoreEntries.Values)
        {
            bool exists = lore.UnlockRefId switch
            {
                _ when lore.UnlockRefId.StartsWith("AR", StringComparison.Ordinal) => reg.Maps.ContainsKey(lore.UnlockRefId),
                _ when lore.UnlockRefId.StartsWith("MON", StringComparison.Ordinal) || lore.UnlockRefId.StartsWith("B", StringComparison.Ordinal) => reg.Monsters.ContainsKey(lore.UnlockRefId),
                _ when lore.UnlockRefId.StartsWith("SKL", StringComparison.Ordinal) => reg.Skills.ContainsKey(lore.UnlockRefId),
                _ when lore.UnlockRefId.StartsWith("ACT", StringComparison.Ordinal) => reg.Acts.ContainsKey(lore.UnlockRefId),
                _ when lore.UnlockRefId.StartsWith("UNI", StringComparison.Ordinal) => reg.UniqueItems.ContainsKey(lore.UnlockRefId),
                _ => false
            };
            if (!exists) errors.Add($"Lore {lore.Id} refId {lore.UnlockRefId} missing (T-LORE3).");
        }
    }

    private static void ValidateL3(ContentRegistry reg, List<string> errors)
    {
        // Rule 1 & 5: Status stacking rules (`18` §4.2, C6)
        CheckStacking(reg, "STE001", StatusStackingRule.HighestOnly, errors);
        CheckStacking(reg, "STE002", StatusStackingRule.Independent, errors);
        CheckStacking(reg, "STE003", StatusStackingRule.Independent, errors);
        CheckStacking(reg, "STE004", StatusStackingRule.Independent, errors);
        CheckStacking(reg, "STE005", StatusStackingRule.SingleRefresh, errors);
        CheckStacking(reg, "STE006", StatusStackingRule.SingleRefresh, errors);
        CheckStacking(reg, "STE007", StatusStackingRule.SingleRefresh, errors);
        CheckStacking(reg, "STE008", StatusStackingRule.SingleRefresh, errors);

        // Rule: Self-trigger guard >= 0.1s (`D-C18`)
        foreach (var trg in reg.Triggers.Values)
        {
            if (trg.MinIntervalSeconds < 0.1f)
                errors.Add($"Trigger {trg.Id} violates 0.1s self-trigger guard.");
        }

        // Rule: Monster resistance enemy envelope [-50, +75] (`D-C07`)
        foreach (var m in reg.Monsters.Values)
        {
            foreach (var kv in m.BaseResistances)
            {
                if (kv.Value < RuntimeConfig.EnemyResistanceMin || kv.Value > RuntimeConfig.EnemyResistanceMax)
                    errors.Add($"Monster {m.Id} resistance {kv.Key}={kv.Value} outside [{RuntimeConfig.EnemyResistanceMin}, {RuntimeConfig.EnemyResistanceMax}].");
            }
        }

        // Rule: SpawnBudget >= cheapest monster cost in map's spawn table (`C8`)
        foreach (var map in reg.Maps.Values)
        {
            if (reg.LootTables.TryGetValue(map.SpawnTableId, out var st) && st.Entries.Count > 0)
            {
                int cheapest = st.Entries
                    .Select(e => reg.Monsters.TryGetValue(e.RefId, out var m) ? m.SpawnCost : int.MaxValue)
                    .Min();
                if (map.SpawnBudget < cheapest)
                    errors.Add($"Map {map.Id} spawnBudget ({map.SpawnBudget}) < cheapest monster ({cheapest}).");
            }
            if (map.MaxMapModifiers > RuntimeConfig.MaxMapModifiers)
                errors.Add($"Map {map.Id} maxMapModifiers > {RuntimeConfig.MaxMapModifiers}.");
        }

        // Rule: Passive tree BFS reachability from root gateways (`None`), zero orphans, >=5 Alt pairs (`12` §4.3, `C9`)
        var roots = reg.PassiveNodes.Values.Where(n => n.Prerequisite == PassivePrerequisiteKind.None).ToList();
        var visited = new HashSet<string>(StringComparer.Ordinal);
        var q = new Queue<string>();
        foreach (var r in roots)
        {
            visited.Add(r.Id);
            q.Enqueue(r.Id);
        }
        while (q.Count > 0)
        {
            string curr = q.Dequeue();
            foreach (var n in reg.PassiveNodes.Values)
            {
                if (!visited.Contains(n.Id) && n.Prerequisite != PassivePrerequisiteKind.None && n.PrerequisiteNodeId == curr)
                {
                    visited.Add(n.Id);
                    q.Enqueue(n.Id);
                }
            }
        }
        if (visited.Count != reg.PassiveNodes.Count)
        {
            var orphans = reg.PassiveNodes.Keys.Except(visited);
            errors.Add($"PassiveTree unreachable/orphan nodes detected: {string.Join(", ", orphans)} (C9).");
        }

        var altPairs = new HashSet<string>(StringComparer.Ordinal);
        foreach (var n in reg.PassiveNodes.Values)
        {
            foreach (var alt in n.AlternativeNodes)
            {
                string pairKey = string.CompareOrdinal(n.Id, alt) < 0 ? $"{n.Id}:{alt}" : $"{alt}:{n.Id}";
                altPairs.Add(pairKey);
                if (!reg.PassiveNodes.TryGetValue(alt, out var other) || !other.AlternativeNodes.Contains(n.Id))
                    errors.Add($"Passive Alternative pair asymmetric between {n.Id} and {alt}.");
            }
        }
        if (altPairs.Count < 5) errors.Add($"PassiveTree has {altPairs.Count} Alternative pairs (< 5 required).");

        // Affix checks (`18` §4.2 #6)
        foreach (var afx in reg.Affixes.Values)
        {
            if (string.IsNullOrWhiteSpace(afx.StatGroup))
                errors.Add($"Affix {afx.Id} missing statGroup.");
            foreach (var t in afx.Tiers)
            {
                if (t.Min > t.Max) errors.Add($"Affix {afx.Id} tier {t.TierNumber} min > max.");
            }
        }
    }

    private static void ValidateL4(ContentRegistry reg, List<string> errors, List<string> warnings, bool strictSliceCounts)
    {
        // Telegraph checklist (`15` §5.3): >=400 ms windup on non-basic monster skills
        foreach (var m in reg.Monsters.Values)
        {
            int minWindup = m.Kind == CombatantKind.Boss ? 600 : 400;
            foreach (var se in m.SkillEntries)
            {
                if (se.WindupMs < minWindup)
                    errors.Add($"Monster {m.Id} skill {se.SkillId} windup {se.WindupMs}ms < {minWindup}ms telegraph minimum (15 §5.3).");
            }
        }

        // Bestiary & Area Lore presence (`T-LORE1`) + Key-only display strings (`T-LORE6`) + word budget (`T-LORE2`)
        foreach (var ar in reg.Maps.Keys)
        {
            if (!reg.LoreEntries.Values.Any(l => l.UnlockEvent == "AreaEntered" && l.UnlockRefId == ar))
                errors.Add($"Area {ar} lacks an AreaEntered LoreEntry (T-LORE1).");
        }
        foreach (var mon in reg.Monsters.Values)
        {
            string expectedEvent = mon.Kind == CombatantKind.Boss ? "BossAggro" : "MonsterKilled";
            if (!reg.LoreEntries.Values.Any(l => l.UnlockEvent == expectedEvent && l.UnlockRefId == mon.Id))
                errors.Add($"Monster/Boss {mon.Id} lacks a {expectedEvent} LoreEntry (T-LORE1).");
        }
        foreach (var lore in reg.LoreEntries.Values)
        {
            if (!lore.BodyKey.StartsWith("loc.", StringComparison.Ordinal))
                errors.Add($"Lore {lore.Id} BodyKey must use Loc.Key() format (T-LORE6).");
            string text = Loc.Key(lore.BodyKey);
            int words = text.Split([' ', '\t', '\r', '\n'], StringSplitOptions.RemoveEmptyEntries).Length;
            if (words > lore.MaxWords)
                errors.Add($"Lore {lore.Id} word count {words} exceeds MaxWords {lore.MaxWords} (T-LORE2).");
        }

        // Act order continuity + slice ExitReached contract (`23` §8/§10, T-ACT3)
        var orderedActs = reg.Acts.Values.OrderBy(a => a.Order).ToList();
        for (int i = 0; i < orderedActs.Count; i++)
        {
            if (orderedActs[i].Order != i + 1)
                errors.Add($"Act {orderedActs[i].Id} order {orderedActs[i].Order} breaks contiguous sequence.");
        }

        if (!strictSliceCounts) return;

        // Vertical Slice counts vs D-N01 & `26` §19 ledger
        CheckExactCount("ActiveSkills", reg.Skills.Count, 10, errors);
        CheckExactCount("Supports", reg.Supports.Count, 12, errors);
        CheckExactCount("PassiveNodes", reg.PassiveNodes.Count, 40, errors);
        CheckExactCount("BaseItems", reg.BaseItems.Count, 30, errors);
        CheckExactCount("NonBossMonsters", reg.Monsters.Values.Count(m => m.Kind != CombatantKind.Boss), 5, errors);
        CheckExactCount("BossMonsters", reg.Monsters.Values.Count(m => m.Kind == CombatantKind.Boss), 1, errors);
        CheckExactCount("Areas", reg.Maps.Count, 3, errors);
        CheckExactCount("Acts", reg.Acts.Count, 3, errors);

        if (reg.MapModifiers.Count < 5) errors.Add($"Slice MapModifiers count {reg.MapModifiers.Count} < 5.");
        if (reg.Achievements.Count < 10) errors.Add($"Slice Achievements count {reg.Achievements.Count} < 10.");

        foreach (var act in reg.Acts.Values)
        {
            if (act.CompletionType != ActCompletionType.ExitReached)
                errors.Add($"Slice Act {act.Id} must use CompletionType=ExitReached (T-ACT3).");
        }
    }

    private static void CheckExactCount(string label, int actual, int expected, List<string> errors)
    {
        if (actual != expected)
            errors.Add($"Slice ledger mismatch for {label}: expected {expected}, found {actual} (D-N01).");
    }

    private static void CheckStacking(ContentRegistry reg, string id, StatusStackingRule expected, List<string> errors)
    {
        if (reg.StatusEffects.TryGetValue(id, out var ste) && ste.Stacking != expected)
            errors.Add($"Status {id} stacking must be {expected}, got {ste.Stacking} (C6/D-C11).");
    }

    [GeneratedRegex(@"^(MOD_[A-Z0-9]+_)?SKL[0-9]{3}$")] private static partial Regex GeneratedSkillRegex();
    [GeneratedRegex(@"^(MOD_[A-Z0-9]+_)?SUP[0-9]{3}$")] private static partial Regex GeneratedSupportRegex();
    [GeneratedRegex(@"^(MOD_[A-Z0-9]+_)?STE[0-9]{3}$")] private static partial Regex GeneratedStatusRegex();
    [GeneratedRegex(@"^(MOD_[A-Z0-9]+_)?TRG[0-9]{3}$")] private static partial Regex GeneratedTriggerRegex();
    [GeneratedRegex(@"^(MOD_[A-Z0-9]+_)?PNS[0-9]{3}$")] private static partial Regex GeneratedPassiveRegex();
    [GeneratedRegex(@"^(MOD_[A-Z0-9]+_)?BASE[0-9]{3}$")] private static partial Regex GeneratedBaseItemRegex();
    [GeneratedRegex(@"^(MOD_[A-Z0-9]+_)?AFX_[A-Z0-9_]+$")] private static partial Regex GeneratedAffixRegex();
    [GeneratedRegex(@"^(MOD_[A-Z0-9]+_)?UNI[0-9]{3}$")] private static partial Regex GeneratedUniqueRegex();
    [GeneratedRegex(@"^(MOD_[A-Z0-9]+_)?(MON[0-9]{3}|(B|SB)[0-9]{2})$")] private static partial Regex GeneratedMonsterRegex();
    [GeneratedRegex(@"^(MOD_[A-Z0-9]+_)?MM[0-9]{2}$")] private static partial Regex GeneratedMonsterModRegex();
    [GeneratedRegex(@"^(MOD_[A-Z0-9]+_)?(LOT|LTT)_[A-Z0-9_]+$")] private static partial Regex GeneratedLootTableRegex();
    [GeneratedRegex(@"^(MOD_[A-Z0-9]+_)?AR[0-9]{2}$")] private static partial Regex GeneratedMapRegex();
    [GeneratedRegex(@"^(MOD_[A-Z0-9]+_)?ACT[0-9]{2}$")] private static partial Regex GeneratedActRegex();
    [GeneratedRegex(@"^(MOD_[A-Z0-9]+_)?MPD[0-9]{2}$")] private static partial Regex GeneratedMapModRegex();
    [GeneratedRegex(@"^(MOD_[A-Z0-9]+_)?HZ_[0-9]{2}$")] private static partial Regex GeneratedHazardRegex();
    [GeneratedRegex(@"^(MOD_[A-Z0-9]+_)?ACH[0-9]{3}$")] private static partial Regex GeneratedAchRegex();
    [GeneratedRegex(@"^(MOD_[A-Z0-9]+_)?LRE[0-9]{3}$")] private static partial Regex GeneratedLoreRegex();
}
