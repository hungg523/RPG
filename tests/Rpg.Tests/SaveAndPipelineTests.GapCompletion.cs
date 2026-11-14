using System.Numerics;
using Rpg.Content;
using Rpg.Core.Combat;
using Rpg.Core.Common;
using Rpg.Godot.Adapters;
using Xunit;

namespace Rpg.Tests;

public sealed partial class SaveAndPipelineTests
{
    [Fact]
    public void AllFiveAnalyzedGaps_LocaleVi100Percent_CoreMaps_Assets88_CastWindup_Flasks_And_WallClamping_WorkDeterministically()
    {
        var catalog = SliceCatalogFactory.CreateSliceCatalog();
        try
        {
            // 1. 100% Vietnamese locale parity + L4 ContentValidator pass under vi
            var enStrings = Loc.SnapshotLocale("en");
            var viStrings = Loc.SnapshotLocale("vi");
            var missingVi = enStrings.Keys
                .Where(k => !viStrings.TryGetValue(k, out string? v) || string.IsNullOrWhiteSpace(v))
                .ToList();
            Assert.Empty(missingVi);

            Loc.SetLocale("vi");
            var viValidation = ContentValidator.Validate(catalog, strictSliceCounts: true);
            Assert.True(viValidation.Passed, string.Join(" | ", viValidation.Errors.Concat(viValidation.Warnings)));
            Loc.SetLocale("en");

            // 2. Core expansion maps AR04..AR14 (preserving Maps.Count == 3 strict Slice contract)
            Assert.Equal(3, catalog.Maps.Count);
            Assert.Equal(11, catalog.CoreMapExtensions.Count);

            string tempRoot = Path.Combine(Path.GetTempPath(), $"rpg_gap_test_{Guid.NewGuid():N}");
            string tempData = Path.Combine(tempRoot, "data");
            string tempAssets = Path.Combine(tempRoot, "assets");
            try
            {
                ContentJsonSerializer.ExportCatalogToDirectory(catalog, tempData);
                var reloaded = ContentJsonSerializer.LoadFromDirectory(tempData);
                Assert.Equal(3, reloaded.Maps.Count);
                Assert.Equal(11, reloaded.CoreMapExtensions.Count);

                // 3. Procedural 88-entry asset pack generation (80 RGBA PNG + 8 PCM WAV)
                AssetRegistry.ExportManifestToDirectory(catalog, tempAssets);
                var manifest = AssetRegistry.BuildCanonicalManifest(catalog);
                Assert.Equal(88, manifest.Entries.Count);

                foreach (var entry in manifest.Entries)
                {
                    string rel = entry.ResPath["res://assets/".Length..].Replace('/', Path.DirectorySeparatorChar);
                    string diskPath = Path.Combine(tempAssets, rel);
                    Assert.True(File.Exists(diskPath), $"Missing asset file: {diskPath}");
                    byte[] bytes = File.ReadAllBytes(diskPath);
                    Assert.True(bytes.Length >= 44, $"Asset too small: {entry.AssetId}");

                    if (entry.Category == AssetCategory.AudioSfx)
                    {
                        Assert.Equal((byte)'R', bytes[0]);
                        Assert.Equal((byte)'I', bytes[1]);
                        Assert.Equal((byte)'F', bytes[2]);
                        Assert.Equal((byte)'F', bytes[3]);
                    }
                    else
                    {
                        Assert.Equal(137, bytes[0]);
                        Assert.Equal((byte)'P', bytes[1]);
                        Assert.Equal((byte)'N', bytes[2]);
                        Assert.Equal((byte)'G', bytes[3]);
                    }
                }
            }
            finally
            {
                if (Directory.Exists(tempRoot)) Directory.Delete(tempRoot, recursive: true);
            }

            // 4. Expanded Campaign Route AR05 -> AR06 (B02 Boss Gate) -> AR04 -> AR07 (B03) -> AR12 (SB01)
            var session = new GameSessionController();
            session.PrepareRichPreviewState("AR01", "ARCANIST");
            session.EnterArea("AR05", tier: 1);
            Assert.Equal("AR05", session.WorldMap.CurrentArea?.Id);
            var exitAr05 = session.GetExitPortalWorldPosition()!.Value;
            Assert.True(session.TryUseExitPortalAt(exitAr05));
            Assert.Equal("AR06", session.WorldMap.CurrentArea?.Id);

            var bossB02 = session.ActiveMonsters.Single(m => m.Template.Id == "B02");
            var exitAr06 = session.GetExitPortalWorldPosition()!.Value;
            Assert.False(session.TryUseExitPortalAt(exitAr06)); // Blocked while B02 alive

            bossB02.Combatant.ApplyDamage(bossB02.Combatant.MaxHealth * 10f);
            Assert.True(session.TryUseExitPortalAt(exitAr06));
            Assert.Equal("AR04", session.WorldMap.CurrentArea?.Id);
            Assert.Contains("AR07", session.UnlockedWaypointIds);

            session.EnterArea("AR12", tier: 1);
            Assert.Contains(session.ActiveMonsters, m => m.Template.Id == "SB01");

            // 5. Cast Windup Integration (UseCastWindup = true)
            var windupSession = new GameSessionController();
            windupSession.ApplyBuildArchetype("ARCANIST"); // Slot 1 = SKL001 Fireball (CastTime = 0.5s)
            windupSession.UseCastWindup = true;
            var target = windupSession.ActiveMonsters.First(m => m.Combatant.IsAlive);
            float preHp = target.Combatant.Health;
            windupSession.Player.Position = target.Combatant.Position + new Vector2(-3f, 0f);

            var castBegin = windupSession.CastSlotSkillAtTarget(1, target.Combatant.Position);
            Assert.True(castBegin.Success);
            Assert.NotNull(windupSession.SkillExecutor.GetActiveCast(windupSession.Player.Id));
            Assert.Equal(preHp, target.Combatant.Health);

            windupSession.StepSimulationTicks(35); // ~0.58s >= 0.46s cast windup
            Assert.Null(windupSession.SkillExecutor.GetActiveCast(windupSession.Player.Id));
            Assert.True(target.Combatant.Health < preHp);

            // 6. Utility Flask 8s Cooldown & Debuff Cleanse + Arena Wall Clamping (in safe Hub AR04)
            windupSession.EnterArea("AR04", tier: 1);
            windupSession.Player.RestoreFullResources();
            windupSession.Player.ApplyDamage(15f);
            Assert.True(windupSession.TryUseUtilityFlask("Granite", 8.0f));
            Assert.Equal(windupSession.Player.MaxHealth, windupSession.Player.Health);
            Assert.False(windupSession.TryUseUtilityFlask("Granite", 8.0f)); // Blocked on cooldown
            windupSession.StepSimulationTicks(500); // +8.33s clears 8s cooldown
            Assert.True(windupSession.TryUseUtilityFlask("Granite", 8.0f));

            windupSession.MoveTargetWorld = new Vector2(-50f, 30f);
            windupSession.StepSimulationTicks(120);
            Assert.InRange(windupSession.Player.Position.X, -3.5f, 64f);
            Assert.InRange(windupSession.Player.Position.Y, -8.2f, 8.2f);

            // 7. True Lv.1 Starter Onboarding, Class Selection (Vanguard), Intro Cache, AR04 Hub NPCs, Act I Objectives & UI Chrome Locale
            var starter = new GameSessionController();
            starter.StartNewCampaignCharacter("Kael", "VANGUARD", trueLevel1Starter: true);
            Assert.True(starter.IsTrueStarterMode);
            Assert.Equal("VANGUARD", starter.ActiveBuildArchetype);
            Assert.Equal(1, starter.Progression.Level);
            Assert.Empty(starter.PassiveTree.AllocatedNodeIds);
            Assert.Equal("AR01", starter.WorldMap.CurrentArea?.Id);
            Assert.False(string.IsNullOrWhiteSpace(starter.GetActiveQuestObjectiveText()));

            Assert.True(starter.TryInteractWorldObjectAt(new Vector2(6f, 2f), out string? cacheNav));
            Assert.Null(cacheNav);
            Assert.True(starter.IntroSupplyCacheOpened);
            Assert.Equal(2, starter.GroundLoot.Count);
            Assert.True(starter.Progression.ExperienceTotal >= 60);
            Assert.False(starter.TryInteractWorldObjectAt(new Vector2(6f, 2f), out _));

            starter.EnterArea("AR04", tier: 1);
            Assert.False(string.IsNullOrWhiteSpace(starter.GetActiveQuestObjectiveText()));
            starter.Player.ApplyDamage(12f);
            Assert.True(starter.TryUseUtilityFlask("Life", 8f));
            Assert.NotEmpty(starter.FlaskCooldownUntil);
            starter.Player.ApplyDamage(8f);
            Assert.True(starter.TryInteractWorldObjectAt(new Vector2(-4f, 2.5f), out string? wellNav));
            Assert.Null(wellNav);
            Assert.Equal(starter.Player.MaxHealth, starter.Player.Health);
            Assert.Empty(starter.FlaskCooldownUntil);

            Assert.True(starter.TryInteractWorldObjectAt(new Vector2(0f, -3.5f), out string? stashNav));
            Assert.Equal("Inventory", stashNav);
            Assert.True(starter.TryInteractWorldObjectAt(new Vector2(4.5f, 2.5f), out string? obeliskNav));
            Assert.Equal("Map", obeliskNav);
            Assert.Contains("AR05", starter.UnlockedWaypointIds);

            starter.EnterArea("AR05", tier: 1);
            Assert.Contains("GLASS MARCH", starter.GetActiveQuestObjectiveText());
            starter.EnterArea("AR06", tier: 1);
            Assert.Contains("B02", starter.GetActiveQuestObjectiveText());

            string[] uiKeys =
            [
                "loc.ui.hud.quest_header",
                "loc.ui.main.new_expedition",
                "loc.ui.inv.paperdoll",
                "loc.ui.skills.mastery",
                "loc.ui.map.route_header"
            ];
            foreach (string lang in new[] { "en", "vi" })
            {
                Loc.SetLocale(lang);
                foreach (string uk in uiKeys)
                {
                    Assert.DoesNotContain("loc.ui.", Loc.Key(uk));
                }
            }
        }
        finally
        {
            Loc.SetLocale("en");
        }
    }
}
