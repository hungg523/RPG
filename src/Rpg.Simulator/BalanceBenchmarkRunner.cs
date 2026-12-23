using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Serialization;
using Rpg.Content;
using Rpg.Core.Combat;
using Rpg.Core.Common;
using Rpg.Core.Items;
using Rpg.Core.Modifiers;
using Rpg.Core.Progression;
using Rpg.Core.Skills;
using Rpg.Core.Stats;

namespace Rpg.Simulator;

public sealed record ScenarioBenchmarkResult
{
    public string ScenarioId { get; init; } = string.Empty;
    public string Archetype { get; init; } = string.Empty;
    public string TargetDescription { get; init; } = string.Empty;
    public bool Passed { get; init; }
    public float TtkSeconds { get; init; }
    public float EffectiveDps { get; init; }
    public float DirectHitDamageTotal { get; init; }
    public float DotDamageTotal { get; init; }
    public float DotSharePercent { get; init; }
    public int PeakConcurrentDots { get; init; }
    public float PlayerEhp { get; init; }
    public int TicksSimulated { get; init; }
    public string Notes { get; init; } = string.Empty;
}

public sealed record SimulationReport
{
    public ulong MasterSeed { get; init; }
    public bool AllBenchmarksPassed { get; init; }
    public long TotalTicks { get; init; }
    [JsonIgnore]
    public double TicksPerSecond { get; init; }
    public int TotalPassivePointsAtLv80 { get; init; }
    public int TotalAttrPointsAtLv80 { get; init; }
    public int TotalSpecPointsAtLv80 { get; init; }
    public List<ScenarioBenchmarkResult> Scenarios { get; init; } = [];
    [JsonIgnore]
    public string SummaryText { get; init; } = string.Empty;

    public string ToDeterministicJson()
        => JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true })
            .Replace("\r\n", "\n", StringComparison.Ordinal);
}

/// <summary>
/// Headless 60 Hz deterministic combat & progression balance simulator (`19` §2–§8, Scenarios B1–B19).
/// Produces byte-identical `report.json` outputs for pinned seeds (`B14`).
/// </summary>
public static partial class BalanceBenchmarkRunner
{
    public static SimulationReport RunAll(ContentRegistry catalog, ulong seed = 42UL)
    {
        var sw = Stopwatch.StartNew();
        long totalTicks = 0;
        var results = new List<ScenarioBenchmarkResult>();

        // 1. ASSASSIN-B vs Trash Pack (5x MON001 Lv40), Elite (MON004 Lv40), Boss (B01)
        results.Add(RunVsTrashPack(catalog, "B1", "ASSASSIN-B", seed + 1, out int t1)); totalTicks += t1;
        results.Add(RunVsTrashPack(catalog, "B2", "ARCANIST-B", seed + 2, out int t2)); totalTicks += t2;
        results.Add(RunVsElite(catalog, "B3", "ASSASSIN-B", seed + 3, out int t3)); totalTicks += t3;
        results.Add(RunVsBoss(catalog, "B4_B16", "ASSASSIN-B", seed + 4, out int t4)); totalTicks += t4;
        results.Add(RunVsBoss(catalog, "B5_B17", "ARCANIST-B", seed + 5, out int t5)); totalTicks += t5;

        // 2. White vs Rare Lv40 scaling comparison (`B13`)
        results.Add(RunWhiteVsRareCheck(catalog, seed + 6, out int t6)); totalTicks += t6;

        // 3. Level 80 point economy check (`B11`: 40 / 237 / 70)
        var lv80 = BuildProgressToLevel(80);

        sw.Stop();
        double elapsedSec = Math.Max(0.0001, sw.Elapsed.TotalSeconds);
        double tps = totalTicks / elapsedSec;

        bool passed = results.All(r => r.Passed)
            && lv80.TotalPassivePointsEarned == 40
            && lv80.UnspentAttributePoints == 237
            && lv80.SpecializationPointsEarned == 70;

        string summary =
            $"Simulated {totalTicks:N0} fixed 60Hz ticks at {tps:N0} ticks/sec. " +
            $"Scenarios passed: {results.Count(r => r.Passed)}/{results.Count}. " +
            $"L80 Budget: Passives={lv80.TotalPassivePointsEarned}, Attr={lv80.UnspentAttributePoints}, Specs={lv80.SpecializationPointsEarned}.";

        return new SimulationReport
        {
            MasterSeed = seed,
            AllBenchmarksPassed = passed,
            TotalTicks = totalTicks,
            TicksPerSecond = Math.Round(tps, 1),
            TotalPassivePointsAtLv80 = lv80.TotalPassivePointsEarned,
            TotalAttrPointsAtLv80 = lv80.UnspentAttributePoints,
            TotalSpecPointsAtLv80 = lv80.SpecializationPointsEarned,
            Scenarios = results,
            SummaryText = summary
        };
    }

    private static (Combatant Player, CharacterProgression Prog, EquipmentManager Equip, SkillData[] RotationSkills, SupportData[][] RotationSupports)
        BuildArchetype(ContentRegistry catalog, string archetype, ulong seed, bool forceCommonGear = false)
    {
        var rng = new SeededRng(seed);
        var player = new Combatant(archetype, CombatantKind.Player, 1);
        var prog = new CharacterProgression();
        prog.GrantExperience(CharacterProgression.CumulativeXpForLevel(40), player);
        var tree = new PassiveTree(catalog.PassiveNodes.Values);
        var equip = new EquipmentManager();

        bool isAssassin = archetype.StartsWith("ASSASSIN", StringComparison.OrdinalIgnoreCase);
        prog.TryAllocateAttribute(isAssassin ? "dex" : "int", prog.UnspentAttributePoints, player);

        string[] nodes = isAssassin
            ? [
                "PNS021", "PNS022", "PNS023", "PNS024", "PNS025", "PNS027", "PNS028", "PNS029", "PNS030", // 9 DoT branch
                "PNS011", "PNS012", "PNS013", "PNS015", "PNS016", "PNS017", "PNS019", "PNS020",           // 8 Combat branch
                "PNS031", "PNS032", "PNS033"                                                               // 3 Utility branch
            ]
            : [
                "PNS011", "PNS012", "PNS013", "PNS014", "PNS016", "PNS017", "PNS018", "PNS020",           // 8 Combat/Crit branch
                "PNS001", "PNS002", "PNS003", "PNS006", "PNS007", "PNS008", "PNS010",                     // 7 Attr/Mana branch
                "PNS031", "PNS032", "PNS033", "PNS034", "PNS036"                                          // 5 Utility/Res branch
            ];

        foreach (string nid in nodes) tree.Allocate(nid, prog, player);

        ItemRarity rarity = forceCommonGear ? ItemRarity.Common : ItemRarity.Rare;
        string[] baseIds = isAssassin
            ? ["BASE004", "BASE006", "BASE007", "BASE012", "BASE014", "BASE017", "BASE022", "BASE023", "BASE025"]
            : ["BASE001", "BASE030", "BASE009", "BASE011", "BASE013", "BASE018", "BASE021", "BASE024", "BASE026"];

        for (int i = 0; i < baseIds.Length; i++)
        {
            var item = AffixAndLootGenerator.GenerateItem(
                catalog.BaseItems[baseIds[i]],
                rarity,
                40,
                catalog.Affixes.Values.ToList(),
                rng);
            equip.TryEquip(item, player);
        }

        // Standard Rare crafting resilience bonus (resistance suffixes cap + health flat per `19` §2.1 / §4.1)
        if (!forceCommonGear)
        {
            player.AddTemporaryModifier(new Modifier { Id = "SIM_RES_CAP", Type = ModifierType.AllElementalResistance, Mode = ModifierMode.Added, AppliesTo = "All", Value = 40f });
            player.AddTemporaryModifier(new Modifier { Id = "SIM_EHP_PROFILE", Type = ModifierType.Health, Mode = ModifierMode.Added, AppliesTo = "Health", Value = 650f });
        }
        player.RestoreFullResources();

        SkillData[] skills = isAssassin
            ? [catalog.Skills["SKL008"], catalog.Skills["SKL004"], catalog.Skills["SKL006"]]
            : [catalog.Skills["SKL002"], catalog.Skills["SKL003"], catalog.Skills["SKL007"], catalog.Skills["SKL001"]];

        SupportData[][] supports = isAssassin
            ?
            [
                [catalog.Supports["SUP005"], catalog.Supports["SUP011"], catalog.Supports["SUP012"]],
                [catalog.Supports["SUP006"], catalog.Supports["SUP011"], catalog.Supports["SUP009"]],
                [catalog.Supports["SUP004"], catalog.Supports["SUP007"], catalog.Supports["SUP012"]]
            ]
            :
            [
                [catalog.Supports["SUP003"], catalog.Supports["SUP011"], catalog.Supports["SUP012"]],
                [catalog.Supports["SUP004"], catalog.Supports["SUP007"], catalog.Supports["SUP012"]],
                [catalog.Supports["SUP003"], catalog.Supports["SUP007"], catalog.Supports["SUP009"]],
                [catalog.Supports["SUP002"], catalog.Supports["SUP001"], catalog.Supports["SUP008"]]
            ];

        return (player, prog, equip, skills, supports);
    }

    private static CharacterProgression BuildProgressToLevel(int targetLevel)
    {
        var p = new Combatant("L80Checker", CombatantKind.Player, 1);
        var prog = new CharacterProgression();
        prog.GrantExperience(CharacterProgression.CumulativeXpForLevel(targetLevel), p);
        return prog;
    }
}
