using Rpg.Application.Contracts;
using Rpg.Application.Session;
using Rpg.Core.AI;
using Rpg.Core.Stats;
using Rpg.Core.World;
using Xunit;

namespace Rpg.Tests;

public sealed class MapAndRarityIntegrationTests
{
    [Fact]
    public void BuildMapTerrain_ExportsBiomePropsForAllAreas()
    {
        var session = new GameSessionController(seed: 31337UL);
        foreach (string areaId in session.Catalog.Maps.Keys.OrderBy(k => k, StringComparer.Ordinal))
        {
            session.EnterArea(areaId, tier: 1);
            var terrain = GameSnapshotMapper.BuildMapTerrain(session);
            Assert.NotNull(terrain.Props);
            Assert.NotEmpty(terrain.Props!);
            Assert.All(terrain.Props!, p =>
            {
                Assert.False(string.IsNullOrWhiteSpace(p.Id));
                Assert.StartsWith("PROP_", p.PropType, StringComparison.Ordinal);
                Assert.True(p.Scale > 0f);
            });
        }
    }

    [Fact]
    public void BuildWorldTick_ExportsRarityAndRarePacksWithoutDoubleApplyingMods()
    {
        var session = new GameSessionController(seed: 42424UL);
        session.EnterArea("AR02", tier: 1);

        var rares = session.ActiveMonsters.Where(m => m.Rarity == MonsterRarity.Rare).ToList();
        Assert.NotEmpty(rares);
        foreach (var rare in rares)
        {
            Assert.True(session.ActiveRarePacks.ContainsKey(rare.Combatant.Id));
            Assert.Same(rare.RarePack, session.ActiveRarePacks[rare.Combatant.Id]);
        }

        var tick = GameSnapshotMapper.BuildWorldTick(session, Guid.NewGuid(), Guid.NewGuid(), includeExplored: false);
        Assert.Contains(tick.Monsters, m => m.Rarity == "Magic");
        Assert.Contains(tick.Monsters, m => m.Rarity == "Rare" && !string.IsNullOrEmpty(m.RarePackId));
    }

    [Fact]
    public void FlameVeinAndHealingWell_ActivateCleanlyAndGrantExpectedEffects()
    {
        var session = new GameSessionController(seed: 90909UL);
        session.EnterArea("AR02", tier: 1);
        var inst = session.WorldMap.CurrentMapInstance!;

        var vein = inst.Interactives.First(o => o.Kind == MapInteractiveKind.FlameVein);
        long dustBefore = session.FlameDustBalance;
        int matBefore = session.ComponentStash.GetValueOrDefault("MAT_FALLGLASSDUST") + session.ComponentStash.GetValueOrDefault("MAT_IRONSHARD");
        Assert.True(session.TryInteractWorldObjectAt(vein.Position, out _));
        Assert.True(vein.IsActivated);
        Assert.InRange(session.FlameDustBalance - dustBefore, 15, 35);
        int matAfter = session.ComponentStash.GetValueOrDefault("MAT_FALLGLASSDUST") + session.ComponentStash.GetValueOrDefault("MAT_IRONSHARD");
        Assert.Equal(matBefore + 1, matAfter);

        var well = inst.Interactives.First(o => o.Kind == MapInteractiveKind.HealingWell);
        session.Player.Health = MathF.Max(1f, session.Player.MaxHealth * 0.25f);
        session.FlaskCharges["Life"] = 0;
        Assert.True(session.TryInteractWorldObjectAt(well.Position, out _));
        Assert.True(well.IsActivated);
        Assert.Equal(session.Player.MaxHealth, session.Player.Health);
        Assert.Equal(GameSessionController.MaxFlaskCharges, session.FlaskCharges["Life"]);
    }

    [Fact]
    public void MagicAndRareMonsterKills_GrantScaledExperience()
    {
        var session = new GameSessionController(seed: 77777UL);
        var tmpl = session.Catalog.Monsters["MON001"];
        session.ActiveMonsters.Clear();

        long xpStart = session.Progression.ExperienceTotal;
        var magicMob = MonsterEntity.CreateScaled(tmpl, 5, session.Player.Position, 1001, rarityOverride: MonsterRarity.Magic);
        session.ActiveMonsters.Add(magicMob);
        magicMob.Combatant.ApplyDamage(magicMob.Combatant.MaxHealth * 10f);
        session.StepSimulationTicks(1);
        long magicGain = session.Progression.ExperienceTotal - xpStart;
        long expectedMagic = (long)Math.Round(tmpl.ExperienceReward * magicMob.RewardExperienceMultiplier, MidpointRounding.AwayFromZero);
        Assert.Equal(expectedMagic, magicGain);

        xpStart = session.Progression.ExperienceTotal;
        var rareMob = MonsterEntity.CreateScaled(tmpl, 5, session.Player.Position, 1002, rarityOverride: MonsterRarity.Rare);
        session.ActiveMonsters.Add(rareMob);
        rareMob.Combatant.ApplyDamage(rareMob.Combatant.MaxHealth * 10f);
        session.StepSimulationTicks(1);
        long rareGain = session.Progression.ExperienceTotal - xpStart;
        long expectedRare = (long)Math.Round(tmpl.ExperienceReward * rareMob.RewardExperienceMultiplier, MidpointRounding.AwayFromZero);
        Assert.Equal(expectedRare, rareGain);
    }
}
