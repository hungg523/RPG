using Rpg.Application.Session;
using Rpg.Core.AI;
using Rpg.Core.Events;
using Rpg.Core.Items;
using Rpg.Core.Progression;
using Rpg.Core.Stats;
using Xunit;

namespace Rpg.Tests;

public sealed class Wave2GameplayAndZoneTests
{
    [Fact]
    public void LiveOps_XpAndComponentMultipliers_DefaultToOneAndClampRange()
    {
        var session = new GameSessionController(seed: 101UL);
        Assert.Equal(1f, session.GetEffectiveXpMultiplier());
        Assert.Equal(1f, session.GetEffectiveComponentDropMultiplier());

        session.XpEventMultiplierResolver = () => 99f;
        session.ComponentDropMultiplierResolver = () => -5f;
        Assert.Equal(5f, session.GetEffectiveXpMultiplier());
        Assert.Equal(1f, session.GetEffectiveComponentDropMultiplier());

        session.XpEventMultiplierResolver = () => float.NaN;
        Assert.Equal(1f, session.GetEffectiveXpMultiplier());

        session.XpEventMultiplierResolver = () => 2.0f;
        long beforeXp = session.Progression.ExperienceTotal;
        long granted = session.GrantXpWithEventBonus(100);
        Assert.Equal(200, granted);
        Assert.Equal(beforeXp + 200, session.Progression.ExperienceTotal);
    }

    [Fact]
    public void G1_RareAffixPack_AttachesToEliteAndRespectsEhpCap()
    {
        var session = new GameSessionController(seed: 202UL);
        var template = (session.ActiveMonsters.FirstOrDefault(m => m.Template.Kind == CombatantKind.EliteMonster)
                        ?? session.ActiveMonsters.First()).Template with { Kind = CombatantKind.EliteMonster };
        var elite = MonsterEntity.CreateScaled(template, 5, System.Numerics.Vector2.Zero, 1);

        var rolled = session.RollRareAffixPack(elite, maxMods: 2);
        Assert.NotNull(rolled);
        Assert.InRange(rolled!.EstimatedEhpMultiplier, 1f, rolled.Pack.MaxEhpMultiplierCap + 0.001f);
        Assert.True(session.ActiveRarePacks.ContainsKey(elite.Combatant.Id));
    }

    [Fact]
    public void G2_BossEncounterChoreographer_TriggersTelegraphAndVulnerableWindow()
    {
        var session = new GameSessionController(seed: 303UL);
        var template = session.Catalog.Monsters.Values.First(m => m.Kind == CombatantKind.Boss);
        var boss = MonsterEntity.CreateScaled(template, 10, System.Numerics.Vector2.Zero, 1);
        boss.Combatant.Health = boss.Combatant.MaxHealth * 0.50f;

        var startActions = session.TickBossChoreography(boss, 0.1f, aliveTransitionAdds: 1);
        Assert.Contains(startActions, a => a.Kind == BossTransitionActionKind.EmitTelegraph && a.Phase == 2);

        // Advance past default 1.5s telegraph into transition channel
        var transitionActions = session.TickBossChoreography(boss, 2.0f, aliveTransitionAdds: 0);
        Assert.Contains(transitionActions, a => a.Kind == BossTransitionActionKind.SpawnAddWave);

        // Completing adds opens vulnerable window
        var vulnActions = session.TickBossChoreography(boss, 0.1f, aliveTransitionAdds: 0);
        Assert.Contains(vulnActions, a => a.Kind == BossTransitionActionKind.OpenVulnerableWindow);
        Assert.True(session.ActiveBossChoreographer!.IsVulnerable);
    }

    [Fact]
    public void G3_BestiaryMastery_TracksEventBusKillsAutomatically()
    {
        var session = new GameSessionController(seed: 404UL);
        for (int i = 0; i < BestiaryMasteryTracker.Tier2Kills; i++)
        {
            session.Events.Publish(new CombatEvent(CombatEventKind.OnKill, session.Player.Id, Guid.Empty, RefId: "MON001"));
        }

        var entry = session.BestiaryMastery.GetEntry("MON001");
        Assert.Equal(BestiaryMasteryTracker.Tier2Kills, entry.KillCount);
        Assert.Equal(BestiaryIntelLevel.TacticsRevealed, entry.IntelLevel);
        Assert.NotEmpty(session.BestiaryMastery.GetModifiersAgainst("MON001"));
    }

    [Fact]
    public void G4_ComponentCraftingWorkbench_SalvagesItemAndDiscoversBlueprint()
    {
        var session = new GameSessionController(seed: 505UL);
        var item = session.Inventory.Items.First().Item;
        var salvage = session.SalvageInventoryItem(item.InstanceId);

        Assert.NotNull(salvage);
        Assert.True(salvage!.MasteryXpGained > 0);
        Assert.All(salvage.YieldedMaterials, kv => Assert.True(session.ComponentStash.GetValueOrDefault(kv.Key) >= kv.Value));

        var recipe = new CraftingRecipeDef("BP_TEST_BLADE", "CMP_TEST", ["MAT_A", "MAT_B"]);
        session.ComponentStash["MAT_A"] = 1;
        session.ComponentStash["MAT_B"] = 1;

        var discovered = session.ExperimentInCrucible(["MAT_A", "MAT_B"], [recipe]);
        Assert.Equal(CrucibleOutcomeKind.BlueprintDiscovered, discovered.Outcome);
        Assert.Contains("BP_TEST_BLADE", session.UnlockedCraftingBlueprints);
    }

    [Fact]
    public void G5_EndlessSpire_AdvancesFloorAndPreservesBestRecordOnAbandon()
    {
        var session = new GameSessionController(seed: 606UL);
        var f1 = session.StartOrAdvanceSpireFloor(runSeed: 42UL);
        Assert.Equal(1, f1.FloorNumber);
        Assert.True(session.SpireRun.IsActive);

        Assert.Equal(1, session.CompleteCurrentSpireFloor());
        var f2 = session.StartOrAdvanceSpireFloor();
        Assert.Equal(2, f2.FloorNumber);

        session.AbandonSpireRun();
        Assert.False(session.SpireRun.IsActive);
        Assert.Equal(1, session.SpireRun.HighestFloorCleared);
    }
}
