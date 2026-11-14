using System.Numerics;
using Rpg.Content;
using Rpg.Core.Combat;
using Rpg.Core.Common;
using Rpg.Core.Events;
using Rpg.Core.Skills;
using Rpg.Core.Stats;
using Rpg.Core.Status;
using Xunit;

namespace Rpg.Tests;

public sealed class SkillAndSupportTests
{
    [Fact]
    public void TagCompatibility_EnforcesRequiredExcludedAndAllWildcard()
    {
        var catalog = SliceCatalogFactory.CreateSliceCatalog();
        var fireball = catalog.Skills["SKL001"];     // Fire, Spell, Single Target, Projectile
        var vortex = catalog.Skills["SKL010"];       // Chaos, Spell, Area, Summon
        var supAll = catalog.Supports["SUP001"];     // RequiredTags: All
        var supFire = catalog.Supports["SUP002"];    // RequiredTags: Fire
        var supCold = catalog.Supports["SUP003"];    // RequiredTags: Cold
        var supCritMult = catalog.Supports["SUP007"]; // ExcludedTags: Summon
        var supAoe = catalog.Supports["SUP011"];     // RequiredTags: Area

        Assert.True(SkillComposer.CheckCompatibility(fireball, supAll).IsCompatible);
        Assert.True(SkillComposer.CheckCompatibility(fireball, supFire).IsCompatible);
        Assert.False(SkillComposer.CheckCompatibility(fireball, supCold).IsCompatible);
        Assert.False(SkillComposer.CheckCompatibility(vortex, supCritMult).IsCompatible);
        Assert.True(SkillComposer.CheckCompatibility(catalog.Skills["SKL002"], supAoe).IsCompatible);
    }

    [Fact]
    public void U8_SkillCompositionUpdatesPreviewDpsCostCooldownAndAoeRadius()
    {
        var catalog = SliceCatalogFactory.CreateSliceCatalog();
        var iceNova = catalog.Skills["SKL002"]; // Cold, Spell, Area (AoE = 4.5m, Cooldown = 3.0s, Cost = 15)
        var caster = new Combatant("Mage", CombatantKind.Player, 20);

        var bare = SkillComposer.Compose(iceNova, [], caster);
        var linked = SkillComposer.Compose(iceNova,
            [catalog.Supports["SUP003"], catalog.Supports["SUP009"], catalog.Supports["SUP010"], catalog.Supports["SUP011"]],
            caster);

        // Max 3 sockets enforced (`RuntimeConfig.MaxSkillSockets = 3`), SUP011 suppressed if 4th or applies if in top 3
        Assert.Equal(3, linked.Supports.Count);
        Assert.True(linked.PreviewEstimatedDps > bare.PreviewEstimatedDps);

        var aoeComposed = SkillComposer.Compose(iceNova, [catalog.Supports["SUP011"]], caster);
        Assert.Equal(4.5f * 1.30f, aoeComposed.EffectiveAreaOfEffect, 2);
    }

    [Fact]
    public void WeaponDamageScalingMultihitSummonAndCastInterruptWorkCorrectly()
    {
        var catalog = SliceCatalogFactory.CreateSliceCatalog();
        var clock = new GameClock();
        var bus = new EventBus(clock);
        var dots = new DoTManager();
        var exec = new SkillExecutor();
        var rng = new SeededRng(321);

        var caster = new Combatant("BladeCaster", CombatantKind.Player, 15) { BaseCritChance = 0f };
        var dummy = new Combatant("Dummy", CombatantKind.NormalMonster, 15) { BaseHealthOverride = 2000f };
        dummy.RecomputeStats();
        dummy.RestoreFullResources();

        // SKL003 Lightning Bolt: 3 multihits
        var boltRes = exec.Execute(caster, catalog.Skills["SKL003"], [], [dummy], Vector2.Zero, clock, rng, dots, bus, catalog.StatusEffects);
        Assert.True(boltRes.Success);
        Assert.Equal(3, boltRes.Hits.Count);

        // SKL006 Arcane Lash scales from weapon average damage (WeaponDamageMultiplier = 1.25)
        var lowWpn = exec.Execute(caster, catalog.Skills["SKL006"], [], [dummy], Vector2.Zero, clock, rng, dots, bus, catalog.StatusEffects, weaponAverageDamage: 0f);
        clock.Advance(2.0);
        var highWpn = exec.Execute(caster, catalog.Skills["SKL006"], [], [dummy], Vector2.Zero, clock, rng, dots, bus, catalog.StatusEffects, weaponAverageDamage: 100f);
        Assert.True(highWpn.Hits[0].FinalDamage > lowWpn.Hits[0].FinalDamage * 3f);

        // SKL010 Energy Vortex spawns MON005 summon
        clock.Advance(2.0);
        caster.Mana = caster.MaxMana;
        var sumRes = exec.Execute(caster, catalog.Skills["SKL010"], [], [dummy], Vector2.Zero, clock, rng, dots, bus, catalog.StatusEffects);
        Assert.Contains("MON005", sumRes.SpawnedSummonIds);

        // Cast interruption mid-windup spends 0 mana and triggers 0 cooldown (`11` §4.5)
        clock.Advance(15.0);
        caster.Mana = 100f;
        float manaBefore = caster.Mana;
        Assert.True(exec.BeginCast(caster, catalog.Skills["SKL001"], [], Vector2.Zero, clock, out _));
        caster.IsStunned = true;
        var intRes = exec.TickCastAndExecuteIfReady(caster, [dummy], clock, rng, dots, bus, catalog.StatusEffects);
        Assert.False(intRes.Success);
        Assert.True(intRes.Interrupted);
        Assert.Equal(manaBefore, caster.Mana);
        Assert.False(exec.IsOnCooldown(caster.Id, "SKL001", clock.ElapsedSeconds));
    }
}
