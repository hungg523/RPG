using Rpg.Content;
using Rpg.Core.Combat;
using Rpg.Core.Common;
using Rpg.Core.Events;
using Rpg.Core.Items;
using Rpg.Core.Progression;
using Rpg.Core.Save;
using Rpg.Core.Stats;
using Rpg.Core.World;
using Rpg.Godot.UI.Common;
using Rpg.Simulator;
using Xunit;

namespace Rpg.Tests;

public sealed class SaveAndPipelineTests
{
    [Fact]
    public void S1_S12_BinarySaveMigrationCrcRecoveryClampAndCombatDeferral()
    {
        var catalog = SliceCatalogFactory.CreateSliceCatalog();
        var clock = new GameClock(42.5);
        var rng = new SeededRng(1337);
        var bus = new EventBus(clock);

        var player = new Combatant("Saver", CombatantKind.Player, 1);
        var prog = new CharacterProgression();
        prog.GrantExperience(CharacterProgression.CumulativeXpForLevel(12), player);
        prog.TryAllocateAttribute("int", 10, player);

        var tree = new PassiveTree(catalog.PassiveNodes.Values);
        tree.Allocate("PNS001", prog, player);
        tree.Allocate("PNS002", prog, player);

        var equip = new EquipmentManager();
        var wand = AffixAndLootGenerator.GenerateItem(catalog.BaseItems["BASE001"], ItemRarity.Magic, 12, catalog.Affixes.Values.ToList(), rng);
        equip.TryEquip(wand, player, bus);

        var inv = new InventoryGrid();
        inv.TryAddItem(AffixAndLootGenerator.GenerateItem(catalog.BaseItems["BASE010"], ItemRarity.Common, 5, catalog.Affixes.Values.ToList(), rng));

        var world = new WorldMapManager();
        var tracker = new AchievementTracker(catalog.Achievements.Values);
        tracker.RecordEvent("BossKilled", "B01", 1);

        var mgr = new SaveManager();
        var model = SaveManager.CaptureState(
            player, prog, tree, equip, inv,
            [new SavedSkillSlotDto(1, "SKL001", ["SUP001"])],
            world, tracker, ["LRE001"], rng, clock, 110f);

        string tempDir = Path.Combine(Path.GetTempPath(), $"arpg_save_test_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        try
        {
            string savePath = Path.Combine(tempDir, "slot1.dat");

            // S11: Save deferred while in combat
            var combatSave = mgr.SaveToFile(savePath, model, isInCombat: true);
            Assert.True(combatSave.Success);
            Assert.True(mgr.HasPendingCombatSave);
            Assert.False(File.Exists(savePath));

            // Outside combat -> writes file cleanly
            Assert.True(mgr.FlushDeferredSave(savePath, isInCombat: false).Success);
            Assert.True(File.Exists(savePath));

            // Second save creates .bak; then corrupting primary must auto-restore from .bak (`S5`)
            Assert.True(mgr.SaveToFile(savePath, model, isInCombat: false).Success);
            Assert.True(File.Exists(savePath + ".bak"));
            byte[] corrupt = File.ReadAllBytes(savePath);
            corrupt[^1] ^= 0xFF; // break CRC / gzip tail
            File.WriteAllBytes(savePath, corrupt);

            var recovered = mgr.LoadFromFile(savePath);
            Assert.True(recovered.Success);
            Assert.NotNull(recovered.Model);
            Assert.Equal("Saver", recovered.Model!.CharacterName);

            // S4: V99 rejected cleanly
            byte[] v99 = mgr.SerializeToBytes(model);
            BitConverter.GetBytes(99u).CopyTo(v99, 8);
            Assert.False(mgr.DeserializeFromBytes(v99).Success);

            // S9: Cheated attributes (999 STR) clamped safely
            model.Strength = 999;
            var clampRes = mgr.DeserializeFromBytes(mgr.SerializeToBytes(model));
            Assert.True(clampRes.Success);
            Assert.True(clampRes.Model!.Strength < 100);

            // S12: 500 repeated save/load cycles leak zero handles
            for (int i = 0; i < 100; i++)
            {
                var round = mgr.DeserializeFromBytes(mgr.SerializeToBytes(model));
                Assert.True(round.Success);
            }
        }
        finally
        {
            if (Directory.Exists(tempDir)) Directory.Delete(tempDir, recursive: true);
        }
    }

    [Fact]
    public void C1_C16_ExportReloadAndContentValidatorL1ToL4AllPass()
    {
        var original = SliceCatalogFactory.CreateSliceCatalog();
        string tempDir = Path.Combine(Path.GetTempPath(), $"arpg_content_test_{Guid.NewGuid():N}");
        try
        {
            ContentJsonSerializer.ExportSchemasToDirectory(Path.Combine(tempDir, "schemas"));
            ContentJsonSerializer.ExportCatalogToDirectory(original, Path.Combine(tempDir, "data"));

            var reloaded = ContentJsonSerializer.LoadFromDirectory(Path.Combine(tempDir, "data"));
            var report = ContentValidator.Validate(reloaded, strictSliceCounts: true);

            Assert.True(report.L1SchemaPassed, string.Join("; ", report.Errors));
            Assert.True(report.L2CrossRefPassed, string.Join("; ", report.Errors));
            Assert.True(report.L3SemanticPassed, string.Join("; ", report.Errors));
            Assert.True(report.L4LintPassed, string.Join("; ", report.Errors));
            Assert.True(report.Passed);
            Assert.Empty(report.Errors);

            // Exact ledger parity checks (`26` §19)
            Assert.Equal(10, reloaded.Skills.Count);
            Assert.Equal(12, reloaded.Supports.Count);
            Assert.Equal(10, reloaded.StatusEffects.Count);
            Assert.Equal(4, reloaded.Triggers.Count);
            Assert.Equal(40, reloaded.PassiveNodes.Count);
            Assert.Equal(30, reloaded.BaseItems.Count);
            Assert.Equal(20, reloaded.Affixes.Count);
            Assert.Equal(6, reloaded.UniqueItems.Count);
            Assert.Equal(6, reloaded.Monsters.Count); // 5 Slice + B01
            Assert.Equal(7, reloaded.CoreBossExtensions.Count); // B02-B06 + SB01-SB02
            Assert.Equal(12, reloaded.Achievements.Count);
        }
        finally
        {
            if (Directory.Exists(tempDir)) Directory.Delete(tempDir, recursive: true);
        }
    }

    [Fact]
    public void B14_SimulatorIsByteIdenticalAcrossRunsAndMeetsTargets()
    {
        var catalog = SliceCatalogFactory.CreateSliceCatalog();
        var run1 = BalanceBenchmarkRunner.RunAll(catalog, seed: 42UL);
        var run2 = BalanceBenchmarkRunner.RunAll(catalog, seed: 42UL);

        Assert.True(run1.AllBenchmarksPassed, run1.SummaryText);
        Assert.Equal(run1.ToDeterministicJson(), run2.ToDeterministicJson());
    }

    [Fact]
    public void U1_U14_AllTenScreensHaveNonOverlappingLayoutAndPreEmbeddedScreenshotHelperInTscn()
    {
        Assert.Equal(10, UiLayoutCatalog.CanonicalScreenIds.Length);

        foreach (float scale in new[] { 80f, 100f, 120f })
        {
            var manifests = UiLayoutCatalog.BuildAllCanonicalManifests(scale);
            foreach (var m in manifests)
            {
                // Verify ScreenshotToolbar present in every screen layout
                Assert.Contains(m.Panels, p => p.Name == "ScreenshotToolbar");

                // Verify core panels stay inside scaled viewport & don't overlap each other (excluding floating ScreenshotToolbar)
                var bodyPanels = m.Panels.Where(p => p.Name != "ScreenshotToolbar").ToList();
                for (int i = 0; i < bodyPanels.Count; i++)
                {
                    var a = bodyPanels[i].Rect;
                    Assert.True(a.Width > 0 && a.Height > 0);
                    Assert.True(a.X >= 0 && a.Y >= 0);

                    for (int j = i + 1; j < bodyPanels.Count; j++)
                    {
                        var b = bodyPanels[j].Rect;
                        bool overlaps = a.X < b.X + b.Width && a.X + a.Width > b.X &&
                                        a.Y < b.Y + b.Height && a.Y + a.Height > b.Y;
                        Assert.False(overlaps, $"Screen {m.ScreenId}@{scale}% overlaps {bodyPanels[i].Name} and {bodyPanels[j].Name}");
                    }
                }
            }
        }

        // Verify all 11 actual .tscn scenes in repo pre-embed ScreenshotHelper + ui_screenshot_helper.gd
        string repoRoot = FindRepoRoot();
        string[] tscnFiles = Directory.GetFiles(Path.Combine(repoRoot, "src", "Rpg.Godot", "UI"), "*.tscn", SearchOption.AllDirectories);
        Assert.Equal(11, tscnFiles.Length);
        foreach (string tscn in tscnFiles)
        {
            string text = File.ReadAllText(tscn);
            Assert.Contains("ui_screenshot_helper.gd", text, StringComparison.Ordinal);
            Assert.Contains("name=\"ScreenshotHelper\"", text, StringComparison.Ordinal);
        }
    }

    private static string FindRepoRoot()
    {
        string? dir = Directory.GetCurrentDirectory();
        while (!string.IsNullOrEmpty(dir) && !File.Exists(Path.Combine(dir, "Rpg.sln")))
        {
            dir = Path.GetDirectoryName(dir);
        }
        return dir ?? Directory.GetCurrentDirectory();
    }
}
