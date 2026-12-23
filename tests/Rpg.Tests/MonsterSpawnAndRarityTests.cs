using System.Numerics;
using Rpg.Content;
using Rpg.Core.AI;
using Rpg.Core.Common;
using Rpg.Core.Stats;
using Rpg.Core.World;
using Xunit;

namespace Rpg.Tests;

public sealed class MonsterSpawnAndRarityTests
{
    [Fact]
    public void RarityRates_ScaleByMapKindLevelTierAndMods_AndClampAtCaps()
    {
        var catalog = SliceCatalogFactory.CreateSliceCatalog();
        var camp = catalog.Maps["AR01"];
        var dungeon = catalog.Maps["AR02"];
        var endgame = catalog.Maps["AR03"];

        var rCamp = MonsterRarityRoller.ComputeRates(camp, 1, 1, 0);
        var rDun = MonsterRarityRoller.ComputeRates(dungeon, 8, 1, 0);
        var rEnd = MonsterRarityRoller.ComputeRates(endgame, 20, 1, 0);
        var rScaled = MonsterRarityRoller.ComputeRates(endgame, 25, 3, 4);
        var rMax = MonsterRarityRoller.ComputeRates(endgame, 200, 10, 50);

        Assert.True(rCamp.MagicPackChance < rDun.MagicPackChance);
        Assert.True(rDun.MagicPackChance < rEnd.MagicPackChance);
        Assert.True(rCamp.RareMonsterChance < rDun.RareMonsterChance);
        Assert.True(rDun.RareMonsterChance < rEnd.RareMonsterChance);
        Assert.True(rScaled.MagicPackChance > rEnd.MagicPackChance);
        Assert.True(rScaled.RareMonsterChance > rEnd.RareMonsterChance);
        Assert.Equal(RuntimeConfig.MagicPackMaxRate, rMax.MagicPackChance);
        Assert.Equal(RuntimeConfig.RareMonsterMaxRate, rMax.RareMonsterChance);
    }

    [Fact]
    public void RollRarity_DeterministicMonteCarloMatchesConfiguredRates()
    {
        var rates = new MonsterRarityRates(MagicPackChance: 0.25f, RareMonsterChance: 0.10f);
        var rng = new SeededRng(4242UL);
        int rare = 0, magic = 0, total = 2000;
        for (int i = 0; i < total; i++)
        {
            var r = MonsterRarityRoller.RollRarity(rng, rates);
            if (r == MonsterRarity.Rare) rare++;
            else if (r == MonsterRarity.Magic) magic++;
        }

        Assert.InRange(rare / (float)total, 0.06f, 0.14f);
        Assert.InRange(magic / (float)total, 0.20f, 0.30f);
    }

    [Fact]
    public void MaxActiveMonsters_ScalesBySizePreset()
    {
        Assert.Equal(24, SpawnSystem.GetMaxActiveMonsters(MapSizePreset.Small));
        Assert.Equal(34, SpawnSystem.GetMaxActiveMonsters(MapSizePreset.Medium));
        Assert.Equal(44, SpawnSystem.GetMaxActiveMonsters(MapSizePreset.Large));
    }

    [Fact]
    public void CreateScaled_PreservesDefaultNormalMonster_AndScalesMagicAndRare()
    {
        var catalog = SliceCatalogFactory.CreateSliceCatalog();
        var tmpl = catalog.Monsters["MON001"];
        var mods = catalog.MonsterMods.Values.ToList();

        var normal = MonsterEntity.CreateScaled(tmpl, 10, Vector2.Zero, 1);
        var magic = MonsterEntity.CreateScaled(tmpl, 10, Vector2.Zero, 2, eliteMods: mods.Take(1).ToList(), rarityOverride: MonsterRarity.Magic);
        var pack = RareAffixPackRoller.RollPack(mods, new SeededRng(99UL), 2);
        var rare = MonsterEntity.CreateScaled(tmpl, 10, Vector2.Zero, 3, rarityOverride: MonsterRarity.Rare, rarePack: pack);

        Assert.Equal(MonsterRarity.Normal, normal.Rarity);
        Assert.Equal(1.0f, normal.RewardExperienceMultiplier);
        Assert.Equal(1.0f, normal.RewardLootMultiplier);

        Assert.Equal(MonsterRarity.Magic, magic.Rarity);
        Assert.True(magic.Combatant.MaxHealth > normal.Combatant.MaxHealth * 1.4f);
        float magicBonus = 1f + mods[0].RewardBonusMultiplier;
        Assert.Equal(RuntimeConfig.MagicMonsterXpMultiplier * magicBonus, magic.RewardExperienceMultiplier, 4);
        Assert.Equal(RuntimeConfig.MagicMonsterLootMultiplier * magicBonus, magic.RewardLootMultiplier, 4);

        Assert.Equal(MonsterRarity.Rare, rare.Rarity);
        Assert.NotNull(rare.RarePack);
        Assert.True(rare.Combatant.MaxHealth > normal.Combatant.MaxHealth * 2.0f);
        float rareBonus = 1f + pack.SelectedMods.DistinctBy(m => m.Id).Sum(m => m.RewardBonusMultiplier);
        Assert.Equal(RuntimeConfig.RareMonsterXpMultiplier * rareBonus, rare.RewardExperienceMultiplier, 4);
        Assert.Equal(RuntimeConfig.RareMonsterLootMultiplier * rareBonus, rare.RewardLootMultiplier, 4);

        var gilded = MonsterEntity.CreateScaled(tmpl, 10, Vector2.Zero, 4, eliteMods: [catalog.MonsterMods["MM30"]], rarityOverride: MonsterRarity.Rare);
        Assert.Equal(RuntimeConfig.RareMonsterLootMultiplier * 1.65f, gilded.RewardLootMultiplier, 4);
    }

    [Fact]
    public void SpawnInitialAreaWaves_EnforcesPityWalkabilitySeparationClearanceAndBoss()
    {
        var catalog = SliceCatalogFactory.CreateSliceCatalog();
        var monsters = catalog.GetCombinedMonsters();
        var mods = catalog.MonsterMods.Values.ToList();
        var map = catalog.Maps["AR02"];
        var inst = ProceduralMapGenerator.Generate(map, 55555UL);
        var spawner = new SpawnSystem();
        var playerPos = inst.EntryPortalPosition;

        var spawned = spawner.SpawnInitialAreaWaves(
            map,
            catalog.LootTables[map.SpawnTableId],
            monsters,
            playerPos,
            map.RecommendedLevel,
            new SeededRng(55555UL),
            [],
            mods,
            inst,
            endgameTier: 1,
            activeMapModifierCount: 0);

        Assert.NotEmpty(spawned);
        Assert.Contains(spawned, m => m.Rarity == MonsterRarity.Magic);
        Assert.Contains(spawned, m => m.Rarity == MonsterRarity.Rare);
        Assert.Contains(spawned, m => m.Template.Id == map.BossId);
        Assert.All(spawned, m =>
        {
            Assert.True(Vector2.Distance(m.SpawnPosition, playerPos) >= SpawnSystem.MinSpawnDistanceFromPlayerMeters - 0.01f);
            Assert.True(inst.IsFootprintWalkable(m.SpawnPosition), $"Unwalkable spawn for {m.Template.Id} at {m.SpawnPosition}");
        });

        for (int i = 0; i < spawned.Count; i++)
        {
            for (int j = i + 1; j < spawned.Count; j++)
            {
                if (spawned[i].Template.Kind == CombatantKind.Boss || spawned[j].Template.Kind == CombatantKind.Boss) continue;
                Assert.True(
                    Vector2.Distance(spawned[i].SpawnPosition, spawned[j].SpawnPosition) >= RuntimeConfig.MinMonsterSpawnSeparationMeters - 0.01f,
                    $"Monsters {i} and {j} spawned too close");
            }
        }
    }

    [Fact]
    public void BossAlwaysSpawns_EvenWhenAuthoredSpawnPointIsUnwalkable()
    {
        var catalog = SliceCatalogFactory.CreateSliceCatalog();
        var monsters = catalog.GetCombinedMonsters();
        var mods = catalog.MonsterMods.Values.ToList();
        var baseMap = catalog.Maps["AR03"];
        var inst = ProceduralMapGenerator.Generate(baseMap, 1234UL);
        var map = baseMap with { SpawnPoints = [new Vector2(-10f, -24f)] };
        var spawner = new SpawnSystem();

        var spawned = spawner.SpawnInitialAreaWaves(
            map,
            catalog.LootTables[map.SpawnTableId],
            monsters,
            inst.EntryPortalPosition,
            map.RecommendedLevel,
            new SeededRng(1234UL),
            [],
            mods,
            inst);

        Assert.Contains(spawned, m => m.Template.Id == "B01");
    }
}
