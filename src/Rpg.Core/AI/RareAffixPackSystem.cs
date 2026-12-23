using Rpg.Core.Common;
using Rpg.Core.Modifiers;
using Rpg.Core.Stats;

namespace Rpg.Core.AI;

public sealed record RareAffixPackDef(string PackId, string NameKey, string TelegraphColorHex, string CounterplayHintKey, float MaxEhpMultiplierCap, IReadOnlyList<MonsterModScope> PreferredScopes, IReadOnlyList<Modifier> PackAuraModifiers);

public sealed record RareAffixRollResult(RareAffixPackDef Pack, IReadOnlyList<MonsterModData> SelectedMods, float EstimatedEhpMultiplier);

public static class RareAffixPackCatalog
{
    public static IReadOnlyList<RareAffixPackDef> DefaultPacks { get; } =
    [
        Pack("PACK_VAMPIRIC_VOLLEY", "rare.vampiric_volley", "#B53955", "rare.counterplay.break_line_of_sight", 1.8f, [MonsterModScope.OnHit, MonsterModScope.Offensive], ModifierType.DamageMultiplier, 0.08f),
        Pack("PACK_FROSTBOUND_BULWARK", "rare.frostbound_bulwark", "#55BFE8", "rare.counterplay.keep_moving", 2.0f, [MonsterModScope.Defensive, MonsterModScope.ControlImmune], ModifierType.ColdResistance, 0.12f),
        Pack("PACK_VOLTAIC_PURSUER", "rare.voltaic_pursuer", "#E9C747", "rare.counterplay.use_cover", 1.7f, [MonsterModScope.Offensive, MonsterModScope.OnHit], ModifierType.AttackSpeed, 0.08f),
        Pack("PACK_BLIGHTED_JUGGERNAUT", "rare.blighted_juggernaut", "#72A64A", "rare.counterplay.attack_from_range", 2.2f, [MonsterModScope.Defensive, MonsterModScope.Aura], ModifierType.Health, 0.10f),
        Pack("PACK_EMBER_VOLATILE", "rare.ember_volatile", "#ED713D", "rare.counterplay.retreat_before_death", 1.8f, [MonsterModScope.OnDeath, MonsterModScope.Offensive], ModifierType.FireResistance, 0.10f),
        Pack("PACK_NULLIFIER_VANGUARD", "rare.nullifier_vanguard", "#9E78C8", "rare.counterplay.save_control_skills", 1.9f, [MonsterModScope.ControlImmune, MonsterModScope.Defensive], ModifierType.AllElementalResistance, 0.10f),
        Pack("PACK_ASHWARD_BASTION", "rare.ashward_bastion", "#8AA3C7", "rare.counterplay.shatter_ward", 2.1f, [MonsterModScope.Defensive, MonsterModScope.Aura], ModifierType.EnergyShield, 0.18f),
        Pack("PACK_SERRATED_HUNTER", "rare.serrated_hunter", "#C94A4A", "rare.counterplay.kite_bleed", 1.8f, [MonsterModScope.OnHit, MonsterModScope.Offensive], ModifierType.DamageOverTime, 0.12f),
        Pack("PACK_WARBANNER_COHORT", "rare.warbanner_cohort", "#D49B38", "rare.counterplay.focus_banner", 2.0f, [MonsterModScope.Aura, MonsterModScope.Offensive], ModifierType.AttackSpeed, 0.10f),
        Pack("PACK_RIME_SHATTERER", "rare.rime_shatterer", "#66D4E8", "rare.counterplay.dodge_shatter", 1.9f, [MonsterModScope.OnDeath, MonsterModScope.OnHit], ModifierType.ColdResistance, 0.14f),
        Pack("PACK_SIPHON_COVEN", "rare.siphon_coven", "#A64D79", "rare.counterplay.burst_siphon", 2.0f, [MonsterModScope.OnHit, MonsterModScope.Defensive], ModifierType.Health, 0.12f),
        Pack("PACK_GILDED_RELIQUARY", "rare.gilded_reliquary", "#E6B84C", "rare.counterplay.hunt_reliquary", 2.1f, [MonsterModScope.Damage, MonsterModScope.Defensive], ModifierType.AllElementalResistance, 0.10f)
    ];

    private static RareAffixPackDef Pack(string id, string name, string color, string hint, float cap, IReadOnlyList<MonsterModScope> scopes, ModifierType auraType, float value)
        => new(id, name, color, hint, cap, scopes, [new Modifier { Id = $"{id}_AURA", Type = auraType, Mode = ModifierMode.Increased, Value = value }]);
}

public static class RareAffixPackRoller
{
    public static RareAffixRollResult RollPack(IReadOnlyList<MonsterModData> pool, SeededRng rng, int maxMods = 2, IReadOnlyList<string>? monsterTags = null, int areaLevel = 1)
    {
        var packs = RareAffixPackCatalog.DefaultPacks;
        var pack = packs[rng.NextInt(0, packs.Count)];
        var fullPool = pool.DistinctBy(m => m.Id).ToList();
        var eligible = fullPool.Where(m => m.MinAreaLevel <= areaLevel && (m.AllowedTags.Count == 0 || monsterTags == null || monsterTags.Count == 0 || m.AllowedTags.Any(t => monsterTags.Contains(t, StringComparer.OrdinalIgnoreCase)))).ToList();
        var available = eligible.Count > 0 ? eligible : fullPool;
        var selected = new List<MonsterModData>();
        var ehp = 1f;
        while (selected.Count < Math.Max(0, maxMods) && available.Count > 0)
        {
            var candidates = available
                .Where(m => (m.Scope != MonsterModScope.ControlImmune || selected.All(s => s.Scope != MonsterModScope.ControlImmune)) &&
                            selected.All(s =>
                                !s.ExcludedModIds.Contains(m.Id, StringComparer.OrdinalIgnoreCase) &&
                                !m.ExcludedModIds.Contains(s.Id, StringComparer.OrdinalIgnoreCase)))
                .ToList();
            if (candidates.Count == 0) break;
            var preferred = candidates.Where(m => pack.PreferredScopes.Contains(m.Scope)).ToList();
            if (preferred.Count > 0) candidates = preferred;
            int totalWeight = candidates.Sum(m => Math.Max(1, m.Weight));
            int roll = rng.NextInt(0, totalWeight);
            int cumulative = 0;
            var chosen = candidates[^1];
            foreach (var candidate in candidates)
            {
                cumulative += Math.Max(1, candidate.Weight);
                if (roll < cumulative) { chosen = candidate; break; }
            }
            available.Remove(chosen);
            float candidateEhp = EstimateContribution(chosen);
            if (candidateEhp > 1f && ehp * candidateEhp > pack.MaxEhpMultiplierCap) continue;
            selected.Add(chosen);
            if (candidateEhp > 1f) ehp *= candidateEhp;
        }
        return new RareAffixRollResult(pack, selected, MathF.Min(pack.MaxEhpMultiplierCap, ehp * EstimateAura(pack)));
    }

    public static float EstimateEhpMultiplier(RareAffixPackDef pack, IReadOnlyList<MonsterModData> mods)
    {
        float estimate = EstimateAura(pack);
        foreach (var mod in mods)
        {
            float contribution = EstimateContribution(mod);
            if (contribution > 1f && estimate * contribution > pack.MaxEhpMultiplierCap) continue;
            estimate *= contribution;
        }
        return Math.Clamp(estimate, 1f, pack.MaxEhpMultiplierCap);
    }

    private static float EstimateAura(RareAffixPackDef pack)
        => pack.PackAuraModifiers.Aggregate(1f, (value, modifier) => value * (modifier.Type == ModifierType.Health ? 1f + MathF.Max(0f, modifier.Value) : 1f + MathF.Max(0f, modifier.Value) * 0.25f));

    private static float EstimateContribution(MonsterModData mod)
    {
        float contribution = 1f;
        foreach (var modifier in mod.Modifiers)
        {
            if (modifier.Type is ModifierType.Health or ModifierType.EnergyShield or ModifierType.PhysicalResistance or ModifierType.FireResistance or ModifierType.ColdResistance or ModifierType.LightningResistance or ModifierType.AcidResistance or ModifierType.ChaosResistance or ModifierType.AllElementalResistance or ModifierType.BlockChance or ModifierType.BlockEffectiveness or ModifierType.Evasion)
                contribution *= 1f + MathF.Max(0f, modifier.Value) * (modifier.Type == ModifierType.Health ? 1f : 0.25f);
        }
        return contribution;
    }
}
