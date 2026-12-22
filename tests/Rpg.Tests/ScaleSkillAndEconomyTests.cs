using System.Numerics;
using Rpg.Application.Session;
using Rpg.Core.Combat;
using Rpg.Core.Common;
using Rpg.Core.Items;
using Rpg.Core.Modifiers;
using Rpg.Core.Skills;
using Rpg.Core.Stats;
using Rpg.Core.Status;
using Rpg.Core.Events;
using Xunit;

namespace Rpg.Tests;

public sealed class ScaleSkillAndEconomyTests
{
    [Fact]
    public void FlameCrystalEconomy_SubunitMathAndLegacyAliasResolver_AreExact()
    {
        Assert.Equal(100L, FlameCrystalEconomy.CrystalSubunit);
        Assert.Equal(10_000L, FlameCrystalEconomy.SovereignCoreSubunit);
        Assert.Equal("1.25 FC", FlameCrystalEconomy.FormatFlameCrystals(125));
        Assert.Equal("2 Core", FlameCrystalEconomy.FormatFlameCrystals(20_000));
        Assert.Equal(3L, FlameCrystalEconomy.ComputeMarketBurnFee(100, 3));
        Assert.Equal(97L, FlameCrystalEconomy.ComputeMarketNetPayout(100, 3));
        Assert.Equal(1L, FlameCrystalEconomy.ComputeMarketNetPayout(1, 3));
        Assert.Equal(25L, FlameCrystalEconomy.GetSubunitValue("CUR_SUNDERING_EMBER"));
        Assert.Equal(25L, FlameCrystalEconomy.GetSubunitValue("Chaos"));

        string[] legacy = ["Transmutation", "Alteration", "Regal", "Alchemy", "Chaos", "Exalted"];
        foreach (string name in legacy)
        {
            Assert.True(CurrencyAliasResolver.TryResolveCanonicalId(name, out string canonical));
            Assert.StartsWith("CUR_", canonical);
            Assert.True(CurrencyAliasResolver.TryResolveLegacyOrb(canonical, out _));
        }
    }

    [Fact]
    public void SkillComposer_ClampsAoeProjectilesAndPierceToRuntimeCaps()
    {
        var skill = new SkillData
        {
            Id = "SKL_TEST_CAP",
            Tags = ["Spell", "Area", "Projectile"],
            AreaOfEffect = 9f,
            ProjectileCount = 5,
            PierceCount = 5,
            DamageType = DamageType.Fire
        };
        var giantSupport = new SupportData
        {
            Id = "SUP_HUGE",
            RequiredTags = ["Area"],
            Modifiers = [new Modifier { Type = ModifierType.DamageMultiplier, Mode = ModifierMode.Increased, AppliesTo = "Area", Value = 5.0f }]
        };
        var hugeGem = new ItemComponentData("CMP_HUGE", "Huge", [], [], "Cap test", ["SKL_TEST_CAP"], AddedProjectiles: 20, AddedPierceCount: 20, AreaRadiusBonus: 20f);

        var composed = SkillComposer.Compose(skill, [giantSupport], socketedGems: [hugeGem]);
        Assert.Equal(RuntimeConfig.MaxEffectiveAoeMeters, composed.EffectiveAreaOfEffect);
        Assert.Equal(RuntimeConfig.MaxEffectiveProjectileCount, composed.EffectiveProjectileCount);
        Assert.Equal(RuntimeConfig.MaxEffectivePierceCount, composed.EffectivePierceCount);
    }

    [Fact]
    public void SkillExecutor_LineTargeting_HitsAxisCorridorAndMissesWideFlanks()
    {
        var caster = new Combatant("Ashwalker", CombatantKind.Player, 10) { Position = Vector2.Zero, Mana = 100f };
        var onLine = new Combatant("OnLine", CombatantKind.NormalMonster, 1) { Position = new Vector2(5f, 0.3f) };
        var flank = new Combatant("WideFlank", CombatantKind.NormalMonster, 1) { Position = new Vector2(5f, 2.5f) }; // inside old +/-35 deg cone, outside 1.6m corridor
        var lineSkill = new SkillData
        {
            Id = "SKL_LINE_TEST",
            Tags = ["Spell", "Area"],
            Targeting = SkillTargeting.Line,
            CastRangeMeters = 8.5f,
            LineWidth = 1.6f,
            AreaOfEffect = 8.5f,
            BaseDamage = 25f,
            DamageType = DamageType.Chaos
        };

        var exec = new SkillExecutor();
        var clock = new GameClock();
        var res = exec.Execute(caster, lineSkill, [], [onLine, flank], new Vector2(8f, 0f), clock, new SeededRng(7), new DoTManager(), new EventBus(clock), new Dictionary<string, StatusEffectDefinition>());

        Assert.True(res.Success);
        Assert.Contains(onLine.Id, res.AffectedTargetIds);
        Assert.DoesNotContain(flank.Id, res.AffectedTargetIds);
    }

    [Fact]
    public void ClasslessAshwalker_StartsWithEqualFallglassGemsForMaleAndFemale()
    {
        var male = new GameSessionController(seed: 1001UL, initializeStarterLoadout: false);
        male.StartNewCampaignCharacter("AshM", "ASHWALKER_MALE", trueLevel1Starter: true);

        var female = new GameSessionController(seed: 1001UL, initializeStarterLoadout: false);
        female.StartNewCampaignCharacter("AshF", "ASHWALKER_FEMALE", trueLevel1Starter: true);

        Assert.Equal("ASHWALKER_MALE", male.ActiveBuildArchetype);
        Assert.Equal("ASHWALKER_FEMALE", female.ActiveBuildArchetype);
        Assert.Equal(male.Progression.UnlockedSkillIds, female.Progression.UnlockedSkillIds);
        Assert.Contains("SKL001", male.Progression.UnlockedSkillIds);
        Assert.Contains("SKL004", male.Progression.UnlockedSkillIds);
        Assert.Contains("SKL006", male.Progression.UnlockedSkillIds);
        Assert.Contains("SUP001", male.Progression.UnlockedSupportIds);
    }
}
