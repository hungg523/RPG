using System.Numerics;
using Rpg.Content;
using Rpg.Core.AI;
using Rpg.Core.Combat;
using Rpg.Core.Common;
using Rpg.Core.Events;
using Rpg.Core.Stats;
using Rpg.Core.World;
using Xunit;

namespace Rpg.Tests;

public sealed class AiWorldAndBossTests
{
    [Fact]
    public void A1_A5_A12_A15_AggroLosLeashSpatialGridAndEliteMods()
    {
        var catalog = SliceCatalogFactory.CreateSliceCatalog();
        var clock = new GameClock();
        var bus = new EventBus(clock);
        var ai = new EnemyAiSystem();
        var rng = new SeededRng(505);

        var player = new Combatant("Hero", CombatantKind.Player, 20) { Position = Vector2.Zero };
        var thrall = MonsterEntity.CreateScaled(catalog.Monsters["MON001"], 10, new Vector2(8f, 0f), 1);

        // LOS blocked -> monster stays Idle despite within 12m aggro radius (`A1`)
        ai.Tick((float)RuntimeConfig.FixedTickDelta, clock, player, [thrall], rng, bus, hasLineOfSight: (_, _) => false);
        Assert.Equal(MonsterAiState.Idle, thrall.State);

        // Open LOS -> aggroes to Chase
        ai.Tick((float)RuntimeConfig.FixedTickDelta, clock, player, [thrall], rng, bus, hasLineOfSight: (_, _) => true);
        Assert.Equal(MonsterAiState.Chase, thrall.State);

        // Move > 30m from spawn after taking damage -> triggers leash & heals full (`A2`)
        thrall.Combatant.ApplyDamage(thrall.Combatant.MaxHealth * 0.5f);
        thrall.Combatant.Position = new Vector2(50f, 0f);
        for (int i = 0; i < 600 && thrall.State != MonsterAiState.Idle; i++)
        {
            clock.Advance(RuntimeConfig.FixedTickDelta);
            ai.Tick((float)RuntimeConfig.FixedTickDelta, clock, player, [thrall], rng, bus);
        }
        Assert.Equal(MonsterAiState.Idle, thrall.State);
        Assert.Equal(thrall.Combatant.MaxHealth, thrall.Combatant.Health);

        // SpatialHashGrid radius check (`A12`)
        var grid = new SpatialHashGrid(6f);
        grid.Rebuild([thrall]);
        Assert.Single(grid.QueryRadius(thrall.SpawnPosition, 3f));
        Assert.Empty(grid.QueryRadius(new Vector2(100f, 100f), 3f));

        // Elite rolls distinct MonsterMods without duplicates (`A15`)
        var mods = MonsterModRoller.RollForElite(catalog.MonsterMods.Values.ToList(), rng, 3);
        Assert.Equal(3, mods.Count);
        Assert.Equal(3, mods.Select(m => m.Id).Distinct().Count());
    }

    [Fact]
    public void MeleeMonsterAttackCadenceRespectsAttackSpeedInsteadOfChainingBasicAttacks()
    {
        var catalog = SliceCatalogFactory.CreateSliceCatalog();
        var clock = new GameClock();
        var bus = new EventBus(clock);
        var ai = new EnemyAiSystem();
        var rng = new SeededRng(77);

        var player = new Combatant("Hero", CombatantKind.Player, 20) { Position = Vector2.Zero };
        var thrall = MonsterEntity.CreateScaled(catalog.Monsters["MON001"], 10, new Vector2(1f, 0f), 1);
        thrall.RegisterThreat(player.Id, 10f, 0);

        int casts = 0;
        int ticks = (int)(10.0 / RuntimeConfig.FixedTickDelta);
        for (int i = 0; i < ticks; i++)
        {
            clock.Advance(RuntimeConfig.FixedTickDelta);
            casts += ai.Tick((float)RuntimeConfig.FixedTickDelta, clock, player, [thrall], rng, bus)
                .Count(intent => intent.Kind == AiIntentKind.CastIntent);
        }

        Assert.InRange(casts, 4, 8);
        Assert.Equal(1f, thrall.Combatant.Position.X, 3);
    }

    [Fact]
    public void EngagedMonstersSpreadOutInsteadOfStackingOnTheSameSpot()
    {
        var catalog = SliceCatalogFactory.CreateSliceCatalog();
        var clock = new GameClock();
        var bus = new EventBus(clock);
        var ai = new EnemyAiSystem();
        var rng = new SeededRng(5);

        var player = new Combatant("Hero", CombatantKind.Player, 20) { Position = Vector2.Zero };
        var pack = Enumerable.Range(0, 6)
            .Select(i => MonsterEntity.CreateScaled(catalog.Monsters["MON001"], 10, new Vector2(8f, 0f), i + 1))
            .ToList();
        foreach (var m in pack) m.RegisterThreat(player.Id, 10f, 0);

        int ticks = (int)(6.0 / RuntimeConfig.FixedTickDelta);
        for (int i = 0; i < ticks; i++)
        {
            clock.Advance(RuntimeConfig.FixedTickDelta);
            ai.Tick((float)RuntimeConfig.FixedTickDelta, clock, player, pack, rng, bus);
        }

        for (int a = 0; a < pack.Count; a++)
            for (int b = a + 1; b < pack.Count; b++)
                Assert.True(
                    Vector2.Distance(pack[a].Combatant.Position, pack[b].Combatant.Position) >= EnemyAiSystem.MinMonsterSeparationMeters * 0.8f,
                    $"monsters {a} and {b} overlap");
    }

    [Fact]
    public void A9_A11_TAct6_BossMonotonicPhasesPhase3ImmunityCycleAndWipeReset()
    {
        var catalog = SliceCatalogFactory.CreateSliceCatalog();
        var clock = new GameClock();
        var bus = new EventBus(clock);

        var boss = MonsterEntity.CreateScaled(catalog.Monsters["B01"], 10, new Vector2(12f, 0f), 1);
        var ctrl = new BossController(boss.Template.PhaseThresholds);
        ctrl.OnBossAggro(boss, bus);
        Assert.True(ctrl.AreArenaDoorsLocked);
        Assert.Equal(1, ctrl.CurrentPhase);

        // Drop below 66% -> Phase 2; heal back above 80% -> Phase stays 2 (`A10` monotonic)
        boss.Combatant.Health = boss.Combatant.MaxHealth * 0.60f;
        ctrl.Tick(boss, 0.1f, bus);
        Assert.Equal(2, ctrl.CurrentPhase);
        boss.Combatant.Health = boss.Combatant.MaxHealth * 0.85f;
        ctrl.Tick(boss, 0.1f, bus);
        Assert.Equal(2, ctrl.CurrentPhase);

        // Drop below 33% -> Phase 3 enters 10s Immune -> then 5s Vulnerable (`A11`)
        boss.Combatant.Health = boss.Combatant.MaxHealth * 0.30f;
        ctrl.Tick(boss, 0.1f, bus);
        Assert.Equal(3, ctrl.CurrentPhase);
        Assert.True(boss.Combatant.IsImmuneToDamage);

        ctrl.Tick(boss, 10.1f, bus);
        Assert.False(boss.Combatant.IsImmuneToDamage);

        ctrl.Tick(boss, 5.1f, bus);
        Assert.True(boss.Combatant.IsImmuneToDamage);

        // Player wipe resets Boss to Phase 1, full HP, unlocked doors, zero immunity (`T-ACT6`)
        ctrl.ResetOnPlayerWipe(boss, boss.SpawnPosition);
        Assert.Equal(1, ctrl.CurrentPhase);
        Assert.False(ctrl.AreArenaDoorsLocked);
        Assert.False(boss.Combatant.IsImmuneToDamage);
        Assert.Equal(boss.Combatant.MaxHealth, boss.Combatant.Health);
    }

    [Fact]
    public void W1_W12_SpawnClearanceBudgetPauseRespawnAndMapModLifecycle()
    {
        var catalog = SliceCatalogFactory.CreateSliceCatalog();
        var clock = new GameClock();
        var bus = new EventBus(clock);
        var rng = new SeededRng(808);
        var spawner = new SpawnSystem();
        var world = new WorldMapManager();
        var player = new Combatant("Explorer", CombatantKind.Player, 20);

        var entities = world.EnterArea(
            catalog.Maps["AR02"],
            player,
            catalog.LootTables,
            catalog.Monsters,
            catalog.MapModifiers.Values.ToList(),
            catalog.MonsterMods.Values.ToList(),
            spawner,
            rng,
            bus,
            explicitModifiers: [catalog.MapModifiers["MPD01"], catalog.MapModifiers["MPD03"], catalog.MapModifiers["MPD04"]]); // MPD03+MPD04 Frailty additive on player

        // W1: All non-boss spawns >= 8m from player
        Assert.All(entities, e => Assert.True(Vector2.Distance(e.Combatant.Position, player.Position) >= 7.99f));

        // W5 & W6: Player Frailty (`MPD04`) reduced max HP in AR02, then leaves cleanly on exit to AR01
        float hpWithFrailty = player.MaxHealth;
        world.EnterArea(catalog.Maps["AR01"], player, catalog.LootTables, catalog.Monsters, catalog.MapModifiers.Values.ToList(), catalog.MonsterMods.Values.ToList(), spawner, rng, bus);
        Assert.True(player.MaxHealth > hpWithFrailty);

        // W3: Paused clock freezes 10s respawn timer (`RespawnDelaySeconds = 10.0`)
        var victim = spawner.ActiveMonsters.First(m => m.Template.Kind != CombatantKind.Boss);
        victim.Combatant.Health = 0f;
        spawner.OnMonsterKilled(victim, clock);
        clock.IsPaused = true;
        clock.Advance(15.0);
        Assert.Empty(spawner.TickRespawns(clock, player, catalog.Maps["AR01"].RecommendedLevel, world.BuildSummedMonsterModifiers()));

        clock.IsPaused = false;
        clock.Advance(10.5);
        var respawned = spawner.TickRespawns(clock, player, catalog.Maps["AR01"].RecommendedLevel, world.BuildSummedMonsterModifiers());
        Assert.Single(respawned);

        // W11: Achievements fire once and safely ignore unknown IDs
        var tracker = new AchievementTracker(catalog.Achievements.Values);
        tracker.RestoreState(["ACH001", "ACH009", "NON_EXISTENT_MOD_ACHIEVEMENT"]);
        Assert.Equal(2, tracker.UnlockedIds.Count);
        Assert.Empty(tracker.RecordEvent("BossKilled", "B01", 1)); // already unlocked -> never re-fires
    }
}
