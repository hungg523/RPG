using System.Numerics;
using Rpg.Content;
using Rpg.Core.AI;
using Rpg.Core.Combat;
using Rpg.Core.Common;
using Rpg.Core.Events;
using Rpg.Core.Skills;
using Rpg.Core.Stats;
using Rpg.Core.Status;

namespace Rpg.Simulator;

public static partial class BalanceBenchmarkRunner
{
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
}
