using Rpg.Content;
using Rpg.Core.Combat;
using Rpg.Core.Common;
using Rpg.Core.Events;
using Rpg.Core.Modifiers;
using Rpg.Core.Skills;
using Rpg.Core.Stats;
using Rpg.Core.Status;
using Xunit;

namespace Rpg.Tests;

public sealed class CombatFormulaTests
{
    [Fact]
    public void T1_AttackRollsAccuracyVsEvasion_WhileSpellAlwaysHits()
    {
        var attacker = new Combatant("Atk", CombatantKind.Player, 10);
        attacker.SetInnateModifiers([new Modifier { Id = "ACC", Type = ModifierType.Accuracy, Mode = ModifierMode.Added, AppliesTo = "Accuracy", Value = 100f }]);

        var defender = new Combatant("Def", CombatantKind.NormalMonster, 10);
        defender.SetInnateModifiers([new Modifier { Id = "EVA", Type = ModifierType.Evasion, Mode = ModifierMode.Added, AppliesTo = "Evasion", Value = 300f }]);

        var rng = new SeededRng(1001);
        int atkHits = 0;
        for (int i = 0; i < 200; i++)
        {
            var res = DamagePipeline.CalculateHit(attacker, defender, new HitRequest { BaseDamage = 50f, DamageType = DamageType.Physical, IsAttack = true }, rng);
            if (res.HitConfirmed) atkHits++;
        }

        // HitChance = (100+45+10+100) / (255 + 300) ~ 46% -> strict misses must happen
        Assert.InRange(atkHits, 30, 150);

        // Spell always bypasses evasion (`11` §3.1, D-C14)
        for (int i = 0; i < 50; i++)
        {
            var spellRes = DamagePipeline.CalculateHit(attacker, defender, new HitRequest { BaseDamage = 50f, DamageType = DamageType.Fire, IsAttack = false, IsSpell = true }, rng);
            Assert.True(spellRes.HitConfirmed);
            Assert.Equal(100f, spellRes.HitChance);
        }
    }

    [Fact]
    public void T4_SixChannelConversionEnforcesStrictForwardOrderWithoutBackCycles()
    {
        var attacker = new Combatant("Conv", CombatantKind.Player, 1) { BaseCritChance = 0f, Attributes = new AttributeSet(0, 0, 0) };
        attacker.RecomputeStats();
        attacker.SetInnateModifiers(
        [
            new Modifier { Id = "CONV_P_L", Type = ModifierType.DamageConversion, Mode = ModifierMode.Added, AppliesTo = "Physical->Lightning", Value = 0.50f },
            new Modifier { Id = "CONV_L_F", Type = ModifierType.DamageConversion, Mode = ModifierMode.Added, AppliesTo = "Lightning->Fire", Value = 1.00f },
            // Illegal backward conversion must be ignored (`D-C16`)
            new Modifier { Id = "CONV_F_P_ILLEGAL", Type = ModifierType.DamageConversion, Mode = ModifierMode.Added, AppliesTo = "Fire->Physical", Value = 1.00f }
        ]);
        var defender = new Combatant("Target", CombatantKind.NormalMonster, 1);

        var res = DamagePipeline.CalculateHit(attacker, defender, new HitRequest
        {
            BaseDamage = 100f,
            DamageType = DamageType.Physical,
            IsSpell = true
        }, new SeededRng(42));

        Assert.Equal(50f, res.ChannelBreakdown[DamageType.Physical], 1);
        Assert.False(res.ChannelBreakdown.ContainsKey(DamageType.Lightning));
        Assert.Equal(50f, res.ChannelBreakdown[DamageType.Fire], 1);
        Assert.Equal(100f, res.FinalDamage, 1);
    }

    [Fact]
    public void T6_ResistanceClampsAndPenetrationApplyPerSide()
    {
        var player = new Combatant("Player", CombatantKind.Player, 1);
        player.SetBaseResistance(DamageType.Fire, 200f);
        Assert.Equal(RuntimeConfig.PlayerResistanceMax, player.Derived.Resistances[DamageType.Fire]); // +50% cap

        player.SetBaseResistance(DamageType.Cold, -200f);
        Assert.Equal(RuntimeConfig.PlayerResistanceMin, player.Derived.Resistances[DamageType.Cold]); // -50% floor

        var enemy = new Combatant("Boss", CombatantKind.Boss, 1) { BaseCritAvoidance = 1f };
        enemy.SetBaseResistance(DamageType.Fire, 90f);
        Assert.Equal(RuntimeConfig.EnemyResistanceMax, enemy.Derived.Resistances[DamageType.Fire]); // +75% enemy cap

        var attacker = new Combatant("PenCaster", CombatantKind.Player, 1) { BaseCritChance = 0f, Attributes = new AttributeSet(0, 0, 0) };
        attacker.RecomputeStats();
        attacker.SetInnateModifiers(
        [
            new Modifier { Id = "PEN_FIRE", Type = ModifierType.ResistancePenetration, Mode = ModifierMode.Added, AppliesTo = "Fire", Value = 100f } // capped to 75
        ]);

        // Enemy 75% Fire Res - 75% Pen = 0% Effective Res -> full 100 damage
        var res = DamagePipeline.CalculateHit(attacker, enemy, new HitRequest { BaseDamage = 100f, DamageType = DamageType.Fire, IsSpell = true }, new SeededRng(7));
        Assert.Equal(100f, res.FinalDamage, 1);
    }

    [Fact]
    public void T8_CriticalAppliesBeforeBlockReduction()
    {
        var attacker = new Combatant("CritAtk", CombatantKind.Player, 1) { BaseCritChance = 100f, Attributes = new AttributeSet(0, 0, 0) }; // guaranteed 2.0x crit
        attacker.RecomputeStats();
        var blocker = new Combatant("Tank", CombatantKind.Player, 1);
        blocker.SetInnateModifiers(
        [
            new Modifier { Id = "BLK_C", Type = ModifierType.BlockChance, Mode = ModifierMode.Added, AppliesTo = "Shield", Value = 75f },
            new Modifier { Id = "BLK_E", Type = ModifierType.BlockEffectiveness, Mode = ModifierMode.Added, AppliesTo = "Shield", Value = 50f }
        ]);

        var rng = new SeededRng(99);
        bool sawBlockedCrit = false;
        for (int i = 0; i < 40; i++)
        {
            var r = DamagePipeline.CalculateHit(attacker, blocker, new HitRequest { BaseDamage = 100f, DamageType = DamageType.Physical, IsSpell = true }, rng);
            if (r.IsCritical && r.IsBlocked)
            {
                sawBlockedCrit = true;
                // 100 * 2.0 (crit) * (1 - 0.50 block eff) = 100
                Assert.Equal(100f, r.FinalDamage, 1);
                break;
            }
        }
        Assert.True(sawBlockedCrit);
    }

    [Fact]
    public void T11_T15_DoTStackingRulesCapsImmuneFreezeAndEarliestKillCredit()
    {
        var catalog = SliceCatalogFactory.CreateSliceCatalog();
        var ignite = catalog.StatusEffects["STE001"]; // HighestOnly
        var poison = catalog.StatusEffects["STE002"]; // Independent max 20
        var clock = new GameClock();
        var bus = new EventBus(clock);
        var dots = new DoTManager();

        var srcA = new Combatant("SrcA", CombatantKind.Player, 10);
        var srcB = new Combatant("SrcB", CombatantKind.Player, 10);
        var target = new Combatant("Dummy", CombatantKind.Boss, 10) { BaseHealthOverride = 1000f };
        target.RecomputeStats();
        target.RestoreFullResources();

        // HighestOnly: lower Ignite rejected when higher present
        Assert.True(dots.ApplyStatus(ignite, srcA, target, 100f, clock.ElapsedSeconds));
        Assert.False(dots.ApplyStatus(ignite, srcB, target, 60f, clock.ElapsedSeconds));
        Assert.Equal(100f, dots.GetTotalDoTDps(target.Id), 1);

        // Immune phase freezes DoT timer & deals 0 dmg (`15` §7.4 / A11)
        target.IsImmuneToDamage = true;
        float hpBeforeImmune = target.Health;
        var map = new Dictionary<Guid, Combatant> { [srcA.Id] = srcA, [srcB.Id] = srcB, [target.Id] = target };
        for (int i = 0; i < 120; i++) dots.Tick(RuntimeConfig.FixedTickDelta, map, bus);
        Assert.Equal(hpBeforeImmune, target.Health);
        Assert.Equal(ignite.DurationSeconds, dots.GetEffectsOnTarget(target.Id)[0].RemainingSeconds, 2);

        // Earliest instance gets OnKill credit (`D-C12`) & 20-per-target DoT cap (`D-C13`)
        target.IsImmuneToDamage = false;
        dots.ClearTarget(target.Id);
        Assert.True(dots.ApplyStatus(poison, srcA, target, 50f, gameClockSeconds: 1.0));
        for (int i = 0; i < 19; i++) Assert.True(dots.ApplyStatus(poison, srcB, target, 50f, gameClockSeconds: 2.0 + i * 0.1));
        Assert.False(dots.ApplyStatus(poison, srcB, target, 50f, gameClockSeconds: 4.5)); // STE002 MaxStacks=20 cap enforced

        CombatEvent? killEv = null;
        bus.RegisterHandler(new TriggerHandlerEntry("KILL_WATCH", CombatEventKind.OnKill, 1, (ev, _, _) => killEv = ev));
        target.Health = 20f;
        dots.Tick(1.0, map, bus);
        Assert.NotNull(killEv);
        Assert.True(killEv!.IsDotKill);
        Assert.Equal(srcA.Id, killEv.SourceId);
    }

    [Fact]
    public void T18_DotSnapshotUnaffectedByLaterHitBuffs()
    {
        var catalog = SliceCatalogFactory.CreateSliceCatalog();
        var ignite = catalog.StatusEffects["STE001"];
        var src = new Combatant("Mage", CombatantKind.Player, 20);
        var tgt = new Combatant("Boss", CombatantKind.Boss, 20) { BaseHealthOverride = 5000f };
        tgt.RecomputeStats();
        tgt.RestoreFullResources();

        float snapDps = DamagePipeline.CalculateDoTDps(100f, ignite.AilmentShare, true, DamageType.Fire, src, tgt);
        var dots = new DoTManager();
        dots.ApplyStatus(ignite, src, tgt, snapDps, 0.0);

        // Apply +200% hit damage buff after Ignite applied; live DoT DPS must stay unchanged (`D-C12`, B18)
        src.AddTemporaryModifier(new Modifier { Id = "LATE_BUFF", Type = ModifierType.DamageMultiplier, Mode = ModifierMode.More, AppliesTo = "Fire", Value = 2.0f });
        Assert.Equal(snapDps, dots.GetTotalDoTDps(tgt.Id), 3);
    }

    [Fact]
    public void T19_EventBusEnforcesDepthBudgetAndSelfCooldown()
    {
        var clock = new GameClock();
        var bus = new EventBus(clock);

        Assert.False(bus.Publish(new CombatEvent(CombatEventKind.OnHit, Guid.Empty, Guid.Empty), depth: RuntimeConfig.MaxTriggerDepth + 1));
        Assert.Equal(1, bus.DroppedDepthCount);

        // Self-trigger 0.1s cooldown
        Assert.True(bus.Publish(new CombatEvent(CombatEventKind.OnHit, Guid.Empty, Guid.Empty), selfGuardKey: "SELF_LOOP"));
        Assert.False(bus.Publish(new CombatEvent(CombatEventKind.OnHit, Guid.Empty, Guid.Empty), selfGuardKey: "SELF_LOOP"));
        clock.Advance(0.11);
        Assert.True(bus.Publish(new CombatEvent(CombatEventKind.OnHit, Guid.Empty, Guid.Empty), selfGuardKey: "SELF_LOOP"));

        // 1000 events/tick budget
        bus.BeginTick();
        for (int i = 0; i < RuntimeConfig.MaxEventsPerTick; i++)
        {
            Assert.True(bus.Publish(new CombatEvent(CombatEventKind.OnHit, Guid.Empty, Guid.Empty)));
        }
        Assert.False(bus.Publish(new CombatEvent(CombatEventKind.OnHit, Guid.Empty, Guid.Empty)));
        Assert.Equal(1, bus.DroppedBudgetCount);
    }

    [Fact]
    public void T22_OutOfCombatSustainAndEsRechargeDelay()
    {
        var clock = new GameClock();
        var p = new Combatant("Hero", CombatantKind.Player, 20)
        {
            Attributes = new AttributeSet(10, 10, 80) // 40 ES from INT
        };
        p.RecomputeStats();
        p.Health = p.MaxHealth * 0.5f;
        p.EnergyShield = 0f;
        p.MarkDamageTaken(0.0);

        // During combat + before 2s ES delay: in-combat rate (0.5%/s HP, 0 ES)
        clock.Advance(1.0);
        p.TickRegeneration(clock.ElapsedSeconds, 1.0);
        Assert.Equal(0f, p.EnergyShield);

        // After 4s combat timeout: OOC rate (6%/s HP + ES recharge after 2s)
        clock.Advance(4.5);
        float hpBeforeOoc = p.Health;
        p.TickRegeneration(clock.ElapsedSeconds, 1.0);
        Assert.True(p.Health - hpBeforeOoc > p.MaxHealth * 0.05f);
        Assert.True(p.EnergyShield > 0f);
    }

    [Fact]
    public void Armour_MitigatesPhysicalHitsOnly_RespectsCap_AndUpdatesPhysicalEhp()
    {
        var attacker = new Combatant("Brute", CombatantKind.NormalMonster, 10) { BaseCritChance = 0f, Attributes = new AttributeSet(0, 0, 0) };
        attacker.RecomputeStats();

        var defender = new Combatant("Knight", CombatantKind.Player, 10) { BaseArmour = 250 }; // 250 / (250 + 100 + 150) = 50% DR
        defender.RecomputeStats();

        var rng = new SeededRng(123);
        var physRes = DamagePipeline.CalculateHit(attacker, defender, new HitRequest { BaseDamage = 100f, DamageType = DamageType.Physical, IsSpell = true }, rng);
        Assert.Equal(50f, physRes.FinalDamage, 1);

        var fireRes = DamagePipeline.CalculateHit(attacker, defender, new HitRequest { BaseDamage = 100f, DamageType = DamageType.Fire, IsSpell = true }, rng);
        Assert.Equal(100f, fireRes.FinalDamage, 1);

        float dotDps = DamagePipeline.CalculateDoTDps(100f, 1f, false, DamageType.Physical, attacker, defender);
        Assert.Equal(100f, dotDps, 1);

        Assert.Equal(RuntimeConfig.MaxArmourPhysicalReduction, DerivedStats.CalculateArmourPhysicalReduction(100000f, 1), 4);
        Assert.True(defender.Derived.GetEffectiveHealthAgainst(DamageType.Physical, CombatantKind.Player, 10) > defender.Derived.EffectiveHealthPool * 1.9f);
        Assert.Equal(defender.Derived.EffectiveHealthPool, defender.Derived.GetEffectiveHealthAgainst(DamageType.Fire, CombatantKind.Player, 10), 1);

        var snapshot = defender.CreateCombatSnapshot();
        Assert.Equal(250, snapshot.BaseArmour);
        Assert.Equal(250, snapshot.Derived.Armour);
    }

    [Fact]
    public void Shields_ProvideBlockEffectivenessImplicit_AndSnapshotMapperPopulatesExtendedDerivedStats()
    {
        var catalog = SliceCatalogFactory.CreateSliceCatalog();
        Assert.Contains(catalog.BaseItems["BASE006"].ImplicitModifiers, m => m.Type == ModifierType.BlockEffectiveness && m.Value == 25f);
        Assert.Contains(catalog.BaseItems["BASE029"].ImplicitModifiers, m => m.Type == ModifierType.BlockEffectiveness && m.Value == 35f);

        var session = new Rpg.Application.Session.GameSessionController(seed: 424242UL, initializeStarterLoadout: false);
        session.Player.SetBaseResistance(DamageType.Fire, 80f);
        session.Player.AddTemporaryModifier(new Modifier { Id = "TEST_PEN", Type = ModifierType.ResistancePenetration, Mode = ModifierMode.Added, AppliesTo = "Fire", Value = 15f });
        session.Player.BaseArmour = 100;
        session.Player.RecomputeStats();

        var snap = Rpg.Application.Contracts.GameSnapshotMapper.BuildInventoryAndBuild(session, Guid.NewGuid());
        var ds = snap.DerivedStats;
        Assert.Equal(100, ds.Armour);
        Assert.True(ds.EstimatedPhysicalReduction > 0f);
        Assert.NotNull(ds.RawResistances);
        Assert.Equal(80f, ds.RawResistances!["Fire"], 1);
        Assert.Equal(RuntimeConfig.PlayerResistanceMax, ds.Resistances["Fire"], 1);
        Assert.NotNull(ds.Penetrations);
        Assert.Equal(15f, ds.Penetrations!["Fire"], 1);
        Assert.True(ds.HealthRegenOutOfCombat > ds.HealthRegenInCombat);
        Assert.True(ds.ManaRegenOutOfCombat > ds.ManaRegenInCombat);
        Assert.Equal(session.Player.Attributes.Strength, ds.BaseStrength);
    }
}
