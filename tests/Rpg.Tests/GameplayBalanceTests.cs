using System.Numerics;
using Rpg.Application.Session;
using Rpg.Content;
using Rpg.Core.Combat;
using Rpg.Core.Common;
using Rpg.Core.Events;
using Rpg.Core.Items;
using Rpg.Core.Skills;
using Rpg.Core.Stats;
using Rpg.Core.Status;
using Xunit;

namespace Rpg.Tests;

public sealed class GameplayBalanceTests
{
    [Fact]
    public void SkillRange_DoesNotHitDistantEnemies_AndSmartClampsRangedSkills()
    {
        var catalog = SliceCatalogFactory.CreateSliceCatalog();
        var clock = new GameClock();
        var bus = new EventBus(clock);
        var dots = new DoTManager();
        var exec = new SkillExecutor();
        var rng = new SeededRng(42);

        var caster = new Combatant("RangeHero", CombatantKind.Player, 15) { Position = Vector2.Zero };
        caster.RecomputeStats();
        caster.RestoreFullResources();

        var farEnemy = new Combatant("FarTarget", CombatantKind.NormalMonster, 15) { Position = new Vector2(40f, 0f) };
        farEnemy.RecomputeStats();
        farEnemy.RestoreFullResources();

        var aoeSkill = new SkillData
        {
            Id = "TEST_AOE",
            Name = "Test Blast",
            Tags = ["Spell", "Area"],
            DamageType = DamageType.Fire,
            Targeting = SkillTargeting.AoECircle,
            BaseDamage = 100f,
            AreaOfEffect = 2.0f,
            ResourceCost = 5f,
            CastRangeMeters = 10.0f
        };

        var res = exec.Execute(caster, aoeSkill, [], [farEnemy], new Vector2(40f, 0f), clock, rng, dots, bus, catalog.StatusEffects);
        Assert.True(res.Success);
        Assert.Empty(res.AffectedTargetIds);

        var clamped = SkillExecutor.ClampTargetToRange(Vector2.Zero, new Vector2(40f, 0f), 10.0f);
        Assert.Equal(10.0f, clamped.X, 3);
        Assert.Equal(0.0f, clamped.Y, 3);

        var nearEdgeEnemy = new Combatant("EdgeTarget", CombatantKind.NormalMonster, 15) { Position = new Vector2(10.5f, 0f) };
        nearEdgeEnemy.RecomputeStats();
        nearEdgeEnemy.RestoreFullResources();

        clock.Advance(2.0);
        var res2 = exec.Execute(caster, aoeSkill, [], [nearEdgeEnemy], new Vector2(30f, 0f), clock, rng, dots, bus, catalog.StatusEffects);
        Assert.True(res2.Success);
        Assert.Contains(nearEdgeEnemy.Id, res2.AffectedTargetIds);
    }

    [Fact]
    public void PickupRange_WalksToDistantLoot_AndQuickLootCollectsNearby()
    {
        var catalog = SliceCatalogFactory.CreateSliceCatalog();
        var session = new GameSessionController(seed: 20261222UL);
        var affixes = catalog.Affixes.Values.ToList();

        var farItem = AffixAndLootGenerator.GenerateItem(catalog.BaseItems["BASE001"], ItemRarity.Magic, 1, affixes, session.Rng);
        var farPos = session.Player.Position + new Vector2(9f, 0f);
        session.GroundLoot.Add(new GroundLootEntry(farItem, farPos));

        Assert.True(session.TryPickupGroundLootAt(farPos, radiusMeters: 2.2f, playerPickupRangeMeters: 3.6f));
        Assert.Single(session.GroundLoot);
        Assert.Equal(farPos, session.MoveTargetWorld);

        var nearCommon = AffixAndLootGenerator.GenerateItem(catalog.BaseItems["BASE002"], ItemRarity.Common, 1, affixes, session.Rng);
        var nearRare = AffixAndLootGenerator.GenerateItem(catalog.BaseItems["BASE003"], ItemRarity.Rare, 1, affixes, session.Rng);
        session.GroundLoot.Add(new GroundLootEntry(nearCommon, session.Player.Position + new Vector2(1.0f, 0f)));
        session.GroundLoot.Add(new GroundLootEntry(nearRare, session.Player.Position + new Vector2(2.0f, 0f)));

        Assert.True(session.TryPickupNearestLoot(4.0f, ItemRarity.Rare));
        Assert.DoesNotContain(session.GroundLoot, e => e.Item.InstanceId == nearRare.InstanceId);
        Assert.Contains(session.GroundLoot, e => e.Item.InstanceId == nearCommon.InstanceId);
    }

    [Fact]
    public void DropRates_WeightCurrencyOrbs_FilterBaseItemLevel_AndGrantBossGem()
    {
        var catalog = SliceCatalogFactory.CreateSliceCatalog();
        var rng = new SeededRng(9911);

        int transCount = 0;
        int exaltCount = 0;
        for (int i = 0; i < 4000; i++)
        {
            var orb = AffixAndLootGenerator.RollCurrencyOrb(rng, endgameTier: 0);
            if (orb == CurrencyOrbType.Transmutation) transCount++;
            if (orb == CurrencyOrbType.Exalted) exaltCount++;
        }
        Assert.True(transCount > exaltCount * 6, $"Expected Transmutation ({transCount}) >> Exalted ({exaltCount})");

        var bases = catalog.BaseItems.Values.ToList();
        for (int i = 0; i < 200; i++)
        {
            var chosen = AffixAndLootGenerator.SelectLevelAppropriateBase(bases, areaLevel: 1, rng);
            Assert.True(chosen.RequiredLevel <= 4, $"Expected ReqLv <= 4 at areaLevel 1, got {chosen.RequiredLevel}");
        }

        var compIds = catalog.Components.Keys.ToList();
        for (int i = 0; i < 300; i++)
        {
            var cid = AffixAndLootGenerator.RollComponentId(rng, compIds, areaLevel: 1, allowMythic: false);
            Assert.DoesNotContain(cid, new[] { "CMP007", "CMP008" });
        }

        var drops = AffixAndLootGenerator.GenerateBossDrops(
            "B01",
            areaLevel: 5,
            bases,
            catalog.Affixes.Values.ToList(),
            catalog.UniqueItems.Values.ToList(),
            catalog.Skills.Keys.ToList(),
            new SeededRng(123));
        Assert.All(drops.Items.Where(i => i.Rarity == ItemRarity.Rare), i => Assert.Equal(7, i.ItemLevel));
        Assert.NotEmpty(drops.DroppedGemIds);
    }
}
