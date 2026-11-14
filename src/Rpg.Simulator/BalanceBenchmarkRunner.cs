using System.Diagnostics;
using System.Numerics;
using System.Text.Json;
using System.Text.Json.Serialization;
using Rpg.Content;
using Rpg.Core.AI;
using Rpg.Core.Combat;
using Rpg.Core.Common;
using Rpg.Core.Events;
using Rpg.Core.Items;
using Rpg.Core.Modifiers;
using Rpg.Core.Progression;
using Rpg.Core.Skills;
using Rpg.Core.Stats;
using Rpg.Core.Status;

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
        => JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true });
}

/// <summary>
/// Headless 60 Hz deterministic combat & progression balance simulator (`19` §2–§8, Scenarios B1–B19).
/// Produces byte-identical `report.json` outputs for pinned seeds (`B14`).
/// </summary>
public static class BalanceBenchmarkRunner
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

    private static ScenarioBenchmarkResult RunVsTrashPack(ContentRegistry catalog, string id, string archetype, ulong seed, out int ticks)
    {
        var (player, _, equip, skills, supports) = BuildArchetype(catalog, archetype, seed);
        var clock = new GameClock();
        var events = new EventBus(clock);
        var dots = new DoTManager();
        var executor = new SkillExecutor();
        var rng = new SeededRng(seed);

        var monTemplate = catalog.Monsters["MON001"];
        var pack = Enumerable.Range(0, 5)
            .Select(i => MonsterEntity.CreateScaled(monTemplate, 40, new Vector2(3f + i * 0.6f, 0f), i).Combatant)
            .ToList();

        float totalDirect = 0f;
        float totalDot = 0f;
        int peakDots = 0;

        float totalMaxHp = pack.Sum(m => m.MaxHealth);
        ticks = SimulateFight(clock, rng, events, dots, executor, player, equip.GetEquippedWeaponAverageDamage(),
            pack, skills, supports, catalog.StatusEffects, maxSeconds: 30f, bossCtrl: null, bossEntity: null,
            ref totalDirect, ref totalDot, ref peakDots);

        float ttk = (float)clock.ElapsedSeconds;
        float activeDps = ttk > 0.01f ? (totalDirect + totalDot) / ttk : totalDirect + totalDot;
        bool passed = pack.All(m => !m.IsAlive) && ttk <= 10.0f; // Verify quick AoE clear & kills complete

        return new ScenarioBenchmarkResult
        {
            ScenarioId = id,
            Archetype = archetype,
            TargetDescription = "5x MON001 Lv40 Trash Pack",
            Passed = passed,
            TtkSeconds = MathF.Round(ttk, 2),
            EffectiveDps = MathF.Round(activeDps, 1),
            DirectHitDamageTotal = MathF.Round(totalDirect, 1),
            DotDamageTotal = MathF.Round(totalDot, 1),
            DotSharePercent = (totalDirect + totalDot) > 0f ? MathF.Round(totalDot / (totalDirect + totalDot) * 100f, 1) : 0f,
            PeakConcurrentDots = peakDots,
            PlayerEhp = MathF.Round(player.Derived.EffectiveHealthPool, 1),
            TicksSimulated = ticks,
            Notes = $"Pack Total HP={totalMaxHp:F0}; RemainingAlive={pack.Count(m => m.IsAlive)}"
        };
    }

    private static ScenarioBenchmarkResult RunVsElite(ContentRegistry catalog, string id, string archetype, ulong seed, out int ticks)
    {
        var (player, _, equip, skills, supports) = BuildArchetype(catalog, archetype, seed);
        var clock = new GameClock();
        var events = new EventBus(clock);
        var dots = new DoTManager();
        var executor = new SkillExecutor();
        var rng = new SeededRng(seed);

        var elite = MonsterEntity.CreateScaled(catalog.Monsters["MON004"], 40, new Vector2(2f, 0f), 1).Combatant;
        float totalDirect = 0f;
        float totalDot = 0f;
        int peakDots = 0;

        ticks = SimulateFight(clock, rng, events, dots, executor, player, equip.GetEquippedWeaponAverageDamage(),
            [elite], skills, supports, catalog.StatusEffects, maxSeconds: 60f, bossCtrl: null, bossEntity: null,
            ref totalDirect, ref totalDot, ref peakDots);

        float ttk = (float)clock.ElapsedSeconds;
        float dps = ttk > 0.01f ? (totalDirect + totalDot) / ttk : 0f;
        bool passed = !elite.IsAlive && ttk <= 30.0f;

        return new ScenarioBenchmarkResult
        {
            ScenarioId = id,
            Archetype = archetype,
            TargetDescription = "MON004 Bone Guard Lv40 Elite",
            Passed = passed,
            TtkSeconds = MathF.Round(ttk, 2),
            EffectiveDps = MathF.Round(dps, 1),
            DirectHitDamageTotal = MathF.Round(totalDirect, 1),
            DotDamageTotal = MathF.Round(totalDot, 1),
            DotSharePercent = (totalDirect + totalDot) > 0f ? MathF.Round(totalDot / (totalDirect + totalDot) * 100f, 1) : 0f,
            PeakConcurrentDots = peakDots,
            PlayerEhp = MathF.Round(player.Derived.EffectiveHealthPool, 1),
            TicksSimulated = ticks,
            Notes = $"Elite HP={elite.MaxHealth:F0}"
        };
    }

    private static ScenarioBenchmarkResult RunVsBoss(ContentRegistry catalog, string id, string archetype, ulong seed, out int ticks)
    {
        var (player, _, equip, skills, supports) = BuildArchetype(catalog, archetype, seed);
        var clock = new GameClock();
        var events = new EventBus(clock);
        var dots = new DoTManager();
        var executor = new SkillExecutor();
        var rng = new SeededRng(seed);

        // Authored B01 Warlord (`15` §7 / `19` §3.1) scaled at Lv 40
        var bossEntity = MonsterEntity.CreateScaled(catalog.Monsters["B01"], 40, new Vector2(2f, 0f), 1);
        var bossCtrl = new BossController(bossEntity.Template.PhaseThresholds);
        bossEntity.State = MonsterAiState.Chase;
        bossCtrl.OnBossAggro(bossEntity, events);

        float totalDirect = 0f;
        float totalDot = 0f;
        int peakDots = 0;

        ticks = SimulateFight(clock, rng, events, dots, executor, player, equip.GetEquippedWeaponAverageDamage(),
            [bossEntity.Combatant], skills, supports, catalog.StatusEffects, maxSeconds: 180f, bossCtrl, bossEntity,
            ref totalDirect, ref totalDot, ref peakDots);

        float ttk = (float)clock.ElapsedSeconds;
        float totalDmg = totalDirect + totalDot;
        float dps = ttk > 0.01f ? totalDmg / ttk : 0f;
        float dotShare = totalDmg > 0f ? totalDot / totalDmg * 100f : 0f;

        bool isAssassin = archetype.StartsWith("ASSASSIN", StringComparison.OrdinalIgnoreCase);
        bool dotCheck = isAssassin ? dotShare >= 30f : dotShare <= 25f;
        bool passed = !bossEntity.Combatant.IsAlive && ttk <= 180f && dps >= 150f && dotCheck;

        return new ScenarioBenchmarkResult
        {
            ScenarioId = id,
            Archetype = archetype,
            TargetDescription = "B01 The Warlord (Lv40 Boss + Phase 3 10s Immune Window)",
            Passed = passed,
            TtkSeconds = MathF.Round(ttk, 2),
            EffectiveDps = MathF.Round(dps, 1),
            DirectHitDamageTotal = MathF.Round(totalDirect, 1),
            DotDamageTotal = MathF.Round(totalDot, 1),
            DotSharePercent = MathF.Round(dotShare, 1),
            PeakConcurrentDots = peakDots,
            PlayerEhp = MathF.Round(player.Derived.EffectiveHealthPool, 1),
            TicksSimulated = ticks,
            Notes = $"Boss HP={bossEntity.Combatant.MaxHealth:F0}; FinalPhase={bossCtrl.CurrentPhase}; Transitions={bossCtrl.PhaseTransitionCount}"
        };
    }

    private static ScenarioBenchmarkResult RunWhiteVsRareCheck(ContentRegistry catalog, ulong seed, out int ticks)
    {
        var (rarePlayer, _, rareEquip, rareSkills, rareSups) = BuildArchetype(catalog, "ARCANIST-B", seed, forceCommonGear: false);
        var (whitePlayer, _, whiteEquip, whiteSkills, whiteSups) = BuildArchetype(catalog, "ARCANIST-B", seed, forceCommonGear: true);

        var rareComp = SkillComposer.Compose(rareSkills[0], rareSups[0], rarePlayer, rareEquip.GetEquippedWeaponAverageDamage());
        var whiteComp = SkillComposer.Compose(whiteSkills[0], whiteSups[0], whitePlayer, whiteEquip.GetEquippedWeaponAverageDamage());

        float ehpRatio = rarePlayer.Derived.EffectiveHealthPool / MathF.Max(1f, whitePlayer.Derived.EffectiveHealthPool);
        float dpsRatio = rareComp.PreviewEstimatedDps / MathF.Max(1f, whiteComp.PreviewEstimatedDps);
        ticks = 1;

        return new ScenarioBenchmarkResult
        {
            ScenarioId = "B13",
            Archetype = "ARCANIST-B White vs Rare",
            TargetDescription = "Lv40 White vs Rare Gear Progression Multiplier (>=2x DPS or EHP)",
            Passed = MathF.Max(ehpRatio, dpsRatio) >= 2.0f,
            TtkSeconds = 0f,
            EffectiveDps = rareComp.PreviewEstimatedDps,
            PlayerEhp = rarePlayer.Derived.EffectiveHealthPool,
            TicksSimulated = 1,
            Notes = $"DPS Ratio={dpsRatio:F2}x, EHP Ratio={ehpRatio:F2}x"
        };
    }

    private static int SimulateFight(
        GameClock clock,
        SeededRng rng,
        EventBus events,
        DoTManager dots,
        SkillExecutor executor,
        Combatant player,
        float weaponAvgDmg,
        IReadOnlyList<Combatant> targets,
        SkillData[] rotationSkills,
        SupportData[][] rotationSupports,
        IReadOnlyDictionary<string, StatusEffectDefinition> statusCatalog,
        float maxSeconds,
        BossController? bossCtrl,
        MonsterEntity? bossEntity,
        ref float totalDirect,
        ref float totalDot,
        ref int peakDots)
    {
        int ticks = 0;
        int maxTicks = (int)(maxSeconds / RuntimeConfig.FixedTickDelta);
        float dt = (float)RuntimeConfig.FixedTickDelta;

        var combatantMap = new Dictionary<Guid, Combatant> { [player.Id] = player };
        foreach (var t in targets) combatantMap[t.Id] = t;
        float[] hpBefore = new float[targets.Count];

        while (ticks < maxTicks && targets.Any(t => t.IsAlive))
        {
            clock.Advance(RuntimeConfig.FixedTickDelta);
            ticks++;

            // Keep mana topped dynamically as passive regen/flask proxy in pure offensive throughput measurement
            if (player.Mana < 40f) player.Mana = player.MaxMana;

            if (bossCtrl != null && bossEntity != null)
            {
                bossCtrl.Tick(bossEntity, dt, events);
            }

            // Finish pending windup cast or cast first ready rotation skill
            if (executor.GetActiveCast(player.Id) != null)
            {
                var execRes = executor.TickCastAndExecuteIfReady(player, targets, clock, rng, dots, events, statusCatalog, weaponAvgDmg);
                if (execRes.Success)
                {
                    foreach (var h in execRes.Hits) totalDirect += h.FinalDamage;
                }
            }
            else
            {
                for (int s = 0; s < rotationSkills.Length; s++)
                {
                    var sk = rotationSkills[s];
                    if (executor.IsOnCooldown(player.Id, sk.Id, clock.ElapsedSeconds)) continue;
                    var sups = rotationSupports[s];
                    if (executor.BeginCast(player, sk, sups, targets[0].Position, clock, out _))
                    {
                        var comp = SkillComposer.Compose(sk, sups, player, weaponAvgDmg);
                        if (comp.EffectiveCastTime <= 0f)
                        {
                            var execRes = executor.Execute(player, sk, sups, targets, targets[0].Position, clock, rng, dots, events, statusCatalog, weaponAvgDmg);
                            if (execRes.Success)
                            {
                                foreach (var h in execRes.Hits) totalDirect += h.FinalDamage;
                            }
                        }
                        break;
                    }
                }
            }

            // Tick all active DoTs across targets (`D-C10-C13`)
            for (int i = 0; i < targets.Count; i++)
            {
                hpBefore[i] = targets[i].Health;
                if (targets[i].IsAlive)
                {
                    int cnt = dots.GetEffectsOnTarget(targets[i].Id).Count(e => e.Category == StatusCategory.DamageOverTime);
                    if (cnt > peakDots) peakDots = cnt;
                }
            }

            dots.Tick(RuntimeConfig.FixedTickDelta, combatantMap, events);

            for (int i = 0; i < targets.Count; i++)
            {
                totalDot += MathF.Max(0f, hpBefore[i] - targets[i].Health);
            }
        }

        return ticks;
    }

    private static CharacterProgression BuildProgressToLevel(int targetLevel)
    {
        var p = new Combatant("L80Checker", CombatantKind.Player, 1);
        var prog = new CharacterProgression();
        prog.GrantExperience(CharacterProgression.CumulativeXpForLevel(targetLevel), p);
        return prog;
    }
}
