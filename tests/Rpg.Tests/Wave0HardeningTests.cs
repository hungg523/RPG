using System.Numerics;
using Rpg.Application.Party;
using Rpg.Application.Session;
using Rpg.Content;
using Rpg.Core.AI;
using Rpg.Core.Combat;
using Rpg.Core.Common;
using Rpg.Core.Events;
using Rpg.Core.Items;
using Rpg.Core.Modifiers;
using Rpg.Core.Progression;
using Rpg.Core.Save;
using Rpg.Core.Skills;
using Rpg.Core.Stats;
using Rpg.Core.Status;
using Rpg.Core.World;
using Xunit;

namespace Rpg.Tests;

public sealed class Wave0HardeningTests
{
    [Fact]
    public void SaveManager_ApplyToRuntime_EquipsPassiveGatedAndQuiverBeforeBow_WithoutDeletingGear()
    {
        var catalog = SliceCatalogFactory.CreateSliceCatalog();
        var player = new Combatant("Tester", CombatantKind.Player, 20);
        var progression = new CharacterProgression();
        var tree = new PassiveTree(catalog.PassiveNodes.Values);
        var equipment = new EquipmentManager();
        var inventory = new InventoryGrid();
        var world = new WorldMapManager();
        var achievements = new AchievementTracker(catalog.Achievements.Values);
        var clock = new GameClock();

        var bowBase = catalog.BaseItems.Values.First(b => b.ItemClass == ItemClass.Bow);
        var quiverBase = catalog.BaseItems.Values.First(b => b.ItemClass == ItemClass.Quiver);

        // Pick a passive node granting DEX or pick a real reachable node
        var dexNode = catalog.PassiveNodes.Values.FirstOrDefault(n =>
            n.Modifiers.Any(m => m.Type == ModifierType.Dexterity));
        var model = new SaveModel
        {
            Level = 20,
            Strength = 10,
            Dexterity = Math.Max(10, bowBase.RequiredDexterity - 5),
            Intelligence = 10,
            UnspentAttributePoints = 20,
            PassiveNodeIds = dexNode != null ? [dexNode.Id] : [],
            // Intentionally insert Quiver BEFORE MainHand to reproduce unordered dictionary equip failure.
            Equipment = new Dictionary<ItemSlot, SavedItemDto>
            {
                [ItemSlot.Quiver] = new() { BaseItemId = quiverBase.Id, Rarity = ItemRarity.Common, ItemLevel = 10, DisplayName = quiverBase.Name },
                [ItemSlot.MainHand] = new() { BaseItemId = bowBase.Id, Rarity = ItemRarity.Common, ItemLevel = 10, DisplayName = bowBase.Name }
            }
        };

        // Boost bow requirement only slightly above base DEX using a synthetic high-req bow clone
        var bases = new Dictionary<string, BaseItemData>(catalog.BaseItems, StringComparer.Ordinal);
        if (dexNode != null)
        {
            int bonusDex = (int)dexNode.Modifiers.Where(m => m.Type == ModifierType.Dexterity).Sum(m => m.Value);
            if (bonusDex > 0)
            {
                bases[bowBase.Id] = bowBase with { RequiredDexterity = model.Dexterity + bonusDex };
            }
        }

        SaveManager.ApplyToRuntime(
            model, player, progression, tree, equipment, inventory, world, achievements, clock,
            bases, catalog.Affixes, catalog.UniqueItems, catalog.Skills,
            out _, out _, catalog.Components, catalog.MonsterInfrequents, null, null, null);

        Assert.True(equipment.EquippedItems.ContainsKey(ItemSlot.MainHand), "Bow should be equipped after passive DEX is restored.");
        Assert.True(equipment.EquippedItems.ContainsKey(ItemSlot.Quiver), "Quiver should be equipped after MainHand Bow.");
    }

    [Fact]
    public void SaveManager_ApplyToRuntime_PreservesOverflow_Supports_AndCanonicalCurrencies()
    {
        var catalog = SliceCatalogFactory.CreateSliceCatalog();
        var player = new Combatant("Overflow", CombatantKind.Player, 10);
        var progression = new CharacterProgression();
        var tree = new PassiveTree(catalog.PassiveNodes.Values);
        var equipment = new EquipmentManager();
        var inventory = new InventoryGrid();
        var world = new WorldMapManager();
        var achievements = new AchievementTracker(catalog.Achievements.Values);
        var clock = new GameClock();

        var itemBase = catalog.BaseItems.Values.First();
        var overflowItem = new ItemInstance { BaseItem = itemBase, Rarity = ItemRarity.Magic, ItemLevel = 5, DisplayName = "Overflow Blade" };
        inventory.AddOverflowItem(overflowItem);

        var supId = catalog.Supports.Keys.First();
        progression.UnlockedSupportIds.Add(supId);

        var model = SaveManager.CaptureState(
            player, progression, tree, equipment, inventory,
            [new SavedSkillSlotDto(1, catalog.Skills.Keys.First(), [supId, "SUP_MISSING"])],
            world, achievements, [], new SeededRng(99), clock);
        model.CurrencyCounts[FlameCrystalEconomy.IdFlameDust] = 250;
        model.CurrencyCounts[FlameCrystalEconomy.IdFlameCrystal] = 3;

        Assert.Single(model.OverflowInventory);

        var dstInventory = new InventoryGrid();
        var dstProg = new CharacterProgression();
        dstProg.UnlockedSkillIds.Add("SKL001");
        dstProg.UnlockedSkillIds.Add("SKL001");
        var canonicalOut = new Dictionary<string, int>(StringComparer.Ordinal);

        SaveManager.ApplyToRuntime(
            model, new Combatant("Overflow", CombatantKind.Player, 10), dstProg,
            new PassiveTree(catalog.PassiveNodes.Values), new EquipmentManager(), dstInventory,
            new WorldMapManager(), new AchievementTracker(catalog.Achievements.Values),
            new GameClock(), catalog.BaseItems, catalog.Affixes, catalog.UniqueItems, catalog.Skills,
            out var restoredSlots, out _, catalog.Components, catalog.MonsterInfrequents,
            new Dictionary<CurrencyOrbType, int>(), new Dictionary<string, int>(), null,
            supports: catalog.Supports, canonicalCurrencyStashOut: canonicalOut);

        Assert.Single(dstInventory.OverflowItems);
        Assert.Equal("Overflow Blade", dstInventory.OverflowItems[0].DisplayName);
        Assert.Contains(supId, dstProg.UnlockedSupportIds);
        Assert.DoesNotContain("SUP_MISSING", restoredSlots[0].SupportIds);
        Assert.Equal(250, canonicalOut.GetValueOrDefault(FlameCrystalEconomy.IdFlameDust));
        Assert.Equal(3, canonicalOut.GetValueOrDefault(FlameCrystalEconomy.IdFlameCrystal));
    }

    [Fact]
    public void DamagePipeline_CalculateHit_AppliesExtraModifiersCritAndPenetration()
    {
        var attacker = new Combatant("Attacker", CombatantKind.Player, 10) { BaseCritChance = 0f };
        var defender = new Combatant("Defender", CombatantKind.NormalMonster, 10);
        defender.SetBaseResistance(DamageType.Fire, 50f);

        var baseHit = DamagePipeline.CalculateHit(attacker, defender, new HitRequest
        {
            BaseDamage = 100f,
            DamageType = DamageType.Fire,
            IsSpell = true
        }, new SeededRng(1));

        var boostedHit = DamagePipeline.CalculateHit(attacker, defender, new HitRequest
        {
            BaseDamage = 100f,
            DamageType = DamageType.Fire,
            IsSpell = true,
            ExtraModifiers =
            [
                new Modifier { Type = ModifierType.ResistancePenetration, Mode = ModifierMode.Added, AppliesTo = "Fire", Value = 50f },
                new Modifier { Type = ModifierType.CriticalChance, Mode = ModifierMode.Added, AppliesTo = "All", Value = 100f },
                new Modifier { Type = ModifierType.CriticalMultiplier, Mode = ModifierMode.Added, AppliesTo = "All", Value = 0.5f }
            ]
        }, new SeededRng(1));

        Assert.False(baseHit.IsCritical);
        Assert.True(boostedHit.IsCritical);
        Assert.Equal(2.5f, boostedHit.CriticalMultiplier, precision: 2);
        // 100 / 1.5 = 66.67 base vs 100 * 2.5 = 250 boosted
        Assert.True(boostedHit.FinalDamage > baseHit.FinalDamage * 3.5f);
    }

    [Fact]
    public void DerivedStats_And_SkillComposer_CdrRespectsReducedAndIncreasedModes()
    {
        var stats = StatCalculator.Compute(1, CombatantKind.Player, new AttributeSet(),
        [
            new Modifier { Type = ModifierType.CooldownReduction, Mode = ModifierMode.Reduced, AppliesTo = "Cooldown", Value = 0.2f }
        ]);
        Assert.Equal(0.2f, stats.CooldownReductionFraction, precision: 3);

        var skill = new SkillData
        {
            Id = "SKL_TEST",
            Name = "Test",
            DamageType = DamageType.Fire,
            AreaOfEffect = 4.0f,
            Cooldown = 2.0f,
            Tags = ["Spell", "Area"]
        };
        var support = new SupportData
        {
            Id = "SUP_CDR",
            Name = "Rapid Cooldown",
            RequiredTags = ["Spell"],
            Modifiers =
            [
                new Modifier { Type = ModifierType.CooldownReduction, Mode = ModifierMode.Reduced, AppliesTo = "Cooldown", Value = 0.25f }
            ]
        };
        var composed = SkillComposer.Compose(skill, [support]);
        Assert.Equal(1.5f, composed.EffectiveCooldown, precision: 3);
    }

    [Fact]
    public void SkillExecutor_SelfTargetedEffects_FireWithoutEnemies_AndOnKillCarriesMonsterContentId()
    {
        var catalog = SliceCatalogFactory.CreateSliceCatalog();
        var caster = new Combatant("Hero", CombatantKind.Player, 10);
        var clock = new GameClock();
        var events = new EventBus(clock);
        var dots = new DoTManager();
        var executor = new SkillExecutor();
        var bestiary = new BestiaryMasteryTracker();
        bestiary.AttachToEventBus(events);

        var selfSkill = new SkillData
        {
            Id = "SKL_SELF",
            Name = "Self Ward",
            DamageType = DamageType.Physical,
            Tags = ["Spell"],
            Effects =
            [
                new SkillEffectDef { Kind = EffectKind.ApplyStatus, Target = EffectTarget.Self, StatusId = "STE006", DurationSeconds = 4f }
            ]
        };
        var res = executor.Execute(
            caster, selfSkill, [], [],
            Vector2.Zero, clock, new SeededRng(1), dots, events, catalog.StatusEffects);
        Assert.True(res.Success);
        Assert.NotEmpty(dots.GetEffectsOnTarget(caster.Id));

        var killSkill = new SkillData { Id = "SKL_KILL", Name = "Strike", BaseDamage = 5000f, DamageType = DamageType.Physical, Tags = ["Spell"] };
        var mobTemplate = catalog.Monsters["MON001"];
        var mob = MonsterEntity.CreateScaled(mobTemplate, 1, new Vector2(1f, 0f), 0);
        executor.Execute(
            caster, killSkill, [], [mob.Combatant],
            mob.Combatant.Position, clock, new SeededRng(2), dots, events, catalog.StatusEffects);

        Assert.Equal("MON001", mob.Combatant.ContentId);
        Assert.Equal(1, bestiary.GetEntry("MON001").KillCount);
    }

    [Fact]
    public void TryUseUtilityFlask_RejectsUnknownNames_AndPreventsDictLeak()
    {
        var session = new GameSessionController();
        session.Player.ApplyDamage(10f);
        Assert.False(session.TryUseUtilityFlask("arbitrary_exploit_1"));
        Assert.False(session.TryUseUtilityFlask("arbitrary_exploit_2"));
        Assert.Empty(session.FlaskCooldownUntil);
        Assert.True(session.TryUseUtilityFlask("Life", 8f));
        Assert.Single(session.FlaskCooldownUntil);
    }

    [Fact]
    public void PartyDirectory_KickMember_RejectsForeignPartyTarget()
    {
        var dir = new PartyDirectory();
        var leaderA = new PartyMemberDto(Guid.NewGuid(), Guid.NewGuid(), "LeaderA", "ASHWALKER_MALE", 1, "AR01", 100, 100, true, true);
        var leaderB = new PartyMemberDto(Guid.NewGuid(), Guid.NewGuid(), "LeaderB", "ASHWALKER_MALE", 1, "AR01", 100, 100, true, true);
        Assert.True(dir.CreateParty(leaderA, "ch-01").Success);
        Assert.True(dir.CreateParty(leaderB, "ch-01").Success);

        var kick = dir.KickMember(leaderA.CharacterId, leaderB.CharacterId);
        Assert.False(kick.Success);
        Assert.NotNull(dir.GetPartyForCharacter(leaderB.CharacterId));
    }

    [Fact]
    public void LoadFromSaveModel_PreservesHighestEndgameTierUnlocked()
    {
        var session = new GameSessionController();
        session.EnterArea("AR03", tier: 3);
        session.WorldMap.ResetCampaignProgress(initialTierUnlocked: 3);
        var model = session.CaptureSaveModel();
        model.CurrentAreaId = "AR03";
        model.HighestEndgameTierUnlocked = 3;

        var reloaded = new GameSessionController();
        reloaded.LoadFromSaveModel(model);
        Assert.Equal(3, reloaded.WorldMap.HighestTierUnlocked);
        Assert.Equal(3, reloaded.WorldMap.CurrentEndgameTier);
    }
}
