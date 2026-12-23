using System.Numerics;
using Rpg.Application.Session;
using Rpg.Content;
using Rpg.Core.AI;
using Rpg.Core.Common;
using Rpg.Core.Items;
using Rpg.Core.Save;
using Rpg.Core.Stats;
using Xunit;

namespace Rpg.Tests;

public sealed class EngineCatalogAndModDepthTests
{
    [Fact]
    public void FrozenCatalog_ComputesDeterministicContentHash_AndCachesImmutablePools()
    {
        var first = ContentCatalogLoader.LoadRuntimeCatalog(validate: true, freeze: true);
        var second = ContentCatalogLoader.LoadRuntimeCatalog(validate: true, freeze: true);

        Assert.True(first.IsFrozen);
        Assert.Matches("^[0-9a-f]{16}$", first.ContentHash);
        Assert.Equal(first.ContentHash, second.ContentHash);
        Assert.Equal(30, first.MonsterModPool.Count);
        Assert.Equal(12, first.MapModifierPool.Count);
        Assert.Equal(44, first.AffixPool.Count);
        Assert.Equal(22, first.AffixPool.Count(a => a.Slot == AffixSlotKind.Prefix));
        Assert.Equal(22, first.AffixPool.Count(a => a.Slot == AffixSlotKind.Suffix));
        Assert.Equal(44, first.AffixPool.Select(a => a.StatGroup).Distinct(StringComparer.OrdinalIgnoreCase).Count());
        Assert.True(first.HazardPool.Count >= 6);
        Assert.Same(first.AffixPool, first.AffixPool);
        Assert.Same(first.BaseItemPool, first.BaseItemPool);
        Assert.Same(first.UniqueItemPool, first.UniqueItemPool);
        Assert.Same(first.SkillAndSupportIdPool, first.SkillAndSupportIdPool);
        Assert.Same(first.MonsterModPool, first.MonsterModPool);
        Assert.Same(first.MapModifierPool, first.MapModifierPool);
        Assert.Same(first.FrozenMonsters, first.FrozenMonsters);
        Assert.True(first.FrozenMonsterMods.ContainsKey("MM30"));
    }

    [Fact]
    public void ContentCatalogLoader_FailsFast_WhenExplicitDataPathIsMissing()
    {
        string missingDir = Path.Combine(Path.GetTempPath(), $"rpg_missing_data_{Guid.NewGuid():N}");
        Assert.Throws<DirectoryNotFoundException>(() =>
            ContentCatalogLoader.LoadRuntimeCatalog(configuredDataDir: missingDir, validate: true, freeze: true));
    }

    [Fact]
    public void SavedItemDto_PreservesInstanceIdAndContentVersion_AndHandlesLegacyNullUid()
    {
        var catalog = SliceCatalogFactory.CreateSliceCatalog();
        var item = AffixAndLootGenerator.GenerateItem(
            catalog.BaseItems["BASE003"],
            ItemRarity.Rare,
            20,
            catalog.Affixes.Values.ToList(),
            new SeededRng(777UL));

        var saved = SaveManager.ToSavedItem(item, catalog.ContentVersion);
        Assert.Equal(item.InstanceId, saved.InstanceId);
        Assert.Equal(catalog.ContentVersion, saved.ContentVersion);

        var warnings = new List<string>();
        var restored = SaveManager.FromSavedItem(
            saved,
            catalog.BaseItems,
            catalog.Affixes,
            catalog.UniqueItems,
            catalog.Components,
            catalog.MonsterInfrequents,
            warnings);

        Assert.NotNull(restored);
        Assert.Empty(warnings);
        Assert.Equal(item.InstanceId, restored!.InstanceId);

        // Legacy save with null InstanceId should mint a fresh valid Guid cleanly.
        var legacyDto = saved with { InstanceId = null, ContentVersion = null };
        var legacyRestored = SaveManager.FromSavedItem(
            legacyDto,
            catalog.BaseItems,
            catalog.Affixes,
            catalog.UniqueItems,
            catalog.Components,
            catalog.MonsterInfrequents,
            warnings);
        Assert.NotNull(legacyRestored);
        Assert.NotEqual(Guid.Empty, legacyRestored!.InstanceId);
        Assert.NotEqual(item.InstanceId, legacyRestored.InstanceId);

        // GameSessionController.CaptureSaveModel stamps live ContentHash and item ContentVersion/InstanceId.
        var session = new GameSessionController(seed: 1337UL);
        var captured = session.CaptureSaveModel();
        Assert.Equal(session.Catalog.ContentHash, captured.ContentHash);
        Assert.NotEmpty(captured.Equipment);
        Assert.All(captured.Equipment.Values, eq =>
        {
            Assert.NotNull(eq.InstanceId);
            Assert.NotEqual(Guid.Empty, eq.InstanceId!.Value);
            Assert.Equal(session.Catalog.ContentVersion, eq.ContentVersion);
        });
    }

    [Fact]
    public void TacticalMonsterMods_TriggerOnHitStatus_OnDeathColdBurst_AndAuraPulse()
    {
        var session = new GameSessionController(seed: 9001UL);
        session.IsRealTimeMode = true;
        session.EnterArea("AR01");
        session.ActiveMonsters.Clear();
        session.VisualPings.Clear();
        session.Player.BaseHealthOverride = 2000f;
        session.Player.RecomputeStats();
        session.Player.RestoreFullResources();

        // 1. MM21 Serrated applies Bleed (STE004) on confirmed hit, MM24 Siphoning heals monster.
        var origin = session.Player.Position;
        var serratedSiphon = MonsterEntity.CreateScaled(
            session.Catalog.Monsters["MON001"],
            10,
            origin + new Vector2(0.9f, 0f),
            1,
            eliteMods: [session.Catalog.MonsterMods["MM21"], session.Catalog.MonsterMods["MM24"]],
            rarityOverride: MonsterRarity.Rare);
        serratedSiphon.Combatant.Health = serratedSiphon.Combatant.MaxHealth * 0.5f;
        float beforeHp = serratedSiphon.Combatant.Health;
        serratedSiphon.RegisterThreat(session.Player.Id, 25f, session.Clock.ElapsedSeconds);
        session.ActiveMonsters.Add(serratedSiphon);

        for (int i = 0; i < 180; i++) session.TickRealTime(1f / 60f);
        Assert.True(serratedSiphon.Combatant.Health > beforeHp, "MM24 Siphoning should heal monster on hit.");
        var bleeds = session.DoTs.GetEffectsOnTarget(session.Player.Id).Where(e => e.StatusId == "STE004").ToList();
        Assert.NotEmpty(bleeds);
        Assert.True(bleeds[0].SnapshottedDps > 0f, "MM21 Serrated Bleed should snapshot positive DPS.");

        // 2. MM28 Frost-Shatter spawns a Cold delayed death burst telegraph.
        session.ActiveMonsters.Clear();
        session.VisualPings.Clear();
        var shatterer = MonsterEntity.CreateScaled(
            session.Catalog.Monsters["MON001"],
            12,
            new Vector2(2f, 0f),
            2,
            eliteMods: [session.Catalog.MonsterMods["MM28"]],
            rarityOverride: MonsterRarity.Magic);
        shatterer.Combatant.Health = 0f;
        session.ActiveMonsters.Add(shatterer);
        session.TickRealTime(1f / 60f);
        Assert.Contains(session.VisualPings, p => p.SkillId == "VOLATILE_DEATH" && p.DamageType == DamageType.Cold);

        // 3. MM26 War-Banner Aura buffs nearby alive ally once during pulse tick.
        session.ActiveMonsters.Clear();
        session.Player.Position = new Vector2(25f, 0f);
        var banner = MonsterEntity.CreateScaled(
            session.Catalog.Monsters["MON001"],
            10,
            Vector2.Zero,
            3,
            eliteMods: [session.Catalog.MonsterMods["MM26"]],
            rarityOverride: MonsterRarity.Rare);
        var ally = MonsterEntity.CreateScaled(session.Catalog.Monsters["MON001"], 10, new Vector2(2.5f, 0f), 4);
        float baseAttackSpeed = ally.Combatant.Derived.AttackSpeedMultiplier;
        session.ActiveMonsters.Add(banner);
        session.ActiveMonsters.Add(ally);
        for (int i = 0; i < 65; i++) session.TickRealTime(1f / 60f);
        Assert.True(ally.Combatant.Derived.AttackSpeedMultiplier > baseAttackSpeed, "MM26 War-Banner Aura should boost nearby ally attack speed.");
    }
}
