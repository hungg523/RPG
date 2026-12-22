using Rpg.Application.Session;
using Rpg.Content;
using Rpg.Core.Common;
using Rpg.Core.World;
using Xunit;

namespace Rpg.Tests;

public sealed class QuestEngineTests
{
    [Fact]
    public void QuestEngine_CampaignFlow_Flags_UnlockCondition_And_CanonHudText()
    {
        var session = new GameSessionController(seed: 1001UL, initializeStarterLoadout: false);
        session.StartNewCampaignCharacter("AshHero", "ASHWALKER_MALE", trueLevel1Starter: true);

        // Prologue auto-accepted
        Assert.Equal(QuestStatus.Active, session.Quests.States["QST_PROLOGUE_01"].Status);
        string ar01Hud = session.GetActiveQuestObjectiveText();
        Assert.Contains("Ashen Fields", ar01Hud);

        // Enter AR04 -> ready to turn in at NPC_ODVAR
        session.EnterArea("AR04", tier: 1);
        Assert.Equal(QuestStatus.ReadyToTurnIn, session.Quests.States["QST_PROLOGUE_01"].Status);
        Assert.Equal("TurnIn", session.Quests.GetNpcMarker("NPC_ODVAR"));

        var turnIn = session.TurnInQuest("QST_PROLOGUE_01", "NPC_ODVAR");
        Assert.True(turnIn.Success);
        Assert.Contains("PROLOGUE_DONE", session.StoryFlags);
        Assert.Equal(QuestStatus.Available, session.Quests.States["QST_ACT1_01"].Status);
        Assert.Equal("Available", session.Quests.GetNpcMarker("NPC_ODVAR"));

        // Accept & complete Act 1 Road -> auto-starts QST_ACT1_02 (The Answering Flame, zero High Cantor drift)
        Assert.True(session.AcceptQuest("QST_ACT1_01").Success);
        session.Quests.RecordProgress(QuestObjectiveKind.KillBoss, "SB01", 1, playerLevel: session.Progression.Level);
        session.EnterArea("AR06", tier: 1);
        Assert.True(session.TurnInQuest("QST_ACT1_01", "NPC_ODVAR").Success);
        Assert.Equal(QuestStatus.Active, session.Quests.States["QST_ACT1_02"].Status);

        string act1Hud = session.GetActiveQuestObjectiveText();
        Assert.Contains("The Answering Flame", act1Hud);
        Assert.DoesNotContain("High Cantor", act1Hud, StringComparison.OrdinalIgnoreCase);

        // Defeating B02 enables Rook's post-Act-I dialogue line via UnlockCondition
        Assert.DoesNotContain(session.TalkToNpc("NPC_ROOK").Lines, l => l.Id == "ROK_3");
        session.Quests.RecordProgress(QuestObjectiveKind.KillBoss, "B02", 1, playerLevel: session.Progression.Level);
        Assert.Contains("B02_DEFEATED", session.StoryFlags);
        Assert.Contains(session.TalkToNpc("NPC_ROOK").Lines, l => l.Id == "ROK_3");
    }

    [Fact]
    public void QuestEngine_SaveAndReload_PreservesQuestStatesAndStoryFlags()
    {
        var session = new GameSessionController(seed: 42UL, initializeStarterLoadout: false);
        session.StartNewCampaignCharacter("SaveHero", "ASHWALKER_FEMALE", trueLevel1Starter: true);
        session.EnterArea("AR04", tier: 1);
        Assert.True(session.TurnInQuest("QST_PROLOGUE_01", "NPC_ODVAR").Success);
        Assert.True(session.AcceptQuest("QST_ACT1_01").Success);

        var saved = session.CaptureSaveModel();
        Assert.Contains("PROLOGUE_DONE", saved.StoryFlags);
        Assert.Contains(saved.QuestStates, q => q.QuestId == "QST_PROLOGUE_01" && q.Status == "Completed");

        var reloaded = new GameSessionController(seed: 99UL, initializeStarterLoadout: false);
        reloaded.LoadFromSaveModel(saved, "ASHWALKER_FEMALE");
        Assert.Contains("PROLOGUE_DONE", reloaded.StoryFlags);
        Assert.Equal(QuestStatus.Completed, reloaded.Quests.States["QST_PROLOGUE_01"].Status);
        Assert.Equal(QuestStatus.Active, reloaded.Quests.States["QST_ACT1_01"].Status);
    }

    [Fact]
    public void ContentValidator_DetectsQuestCyclesAndMissingNpcs_AndRoundTripsJson()
    {
        var original = SliceCatalogFactory.CreateSliceCatalog();
        string tempDir = Path.Combine(Path.GetTempPath(), $"arpg_p4_test_{Guid.NewGuid():N}");
        try
        {
            ContentJsonSerializer.ExportCatalogToDirectory(original, tempDir);
            Assert.True(Directory.GetFiles(Path.Combine(tempDir, "Quests"), "QST_*.json").Length == 7);
            Assert.True(Directory.GetFiles(Path.Combine(tempDir, "Npcs"), "NPC_*.json").Length == 6);
            Assert.True(Directory.GetFiles(Path.Combine(tempDir, "FishboneNodes"), "*.json").Length >= 1);

            var reloaded = ContentJsonSerializer.LoadFromDirectory(tempDir);
            var okReport = ContentValidator.Validate(reloaded, strictSliceCounts: true);
            Assert.True(okReport.Passed, string.Join("; ", okReport.Errors));

            reloaded.Quests["QST_CYC_A"] = new QuestDefinition("QST_CYC_A", "ACT01", QuestCategory.Side, "loc.a", "loc.a", 1, ["QST_CYC_B"], [], "NPC_MISSING", null, false, [new("S1", "loc.s", "AR04", [new("O1", QuestObjectiveKind.EnterArea, "AR04")])], new());
            reloaded.Quests["QST_CYC_B"] = new QuestDefinition("QST_CYC_B", "ACT01", QuestCategory.Side, "loc.b", "loc.b", 1, ["QST_CYC_A"], [], null, null, false, [new("S2", "loc.s", "AR04", [new("O2", QuestObjectiveKind.EnterArea, "AR04")])], new());
            var badReport = ContentValidator.Validate(reloaded, strictSliceCounts: true);
            Assert.False(badReport.L2CrossRefPassed);
            Assert.False(badReport.L3SemanticPassed);
            Assert.Contains(badReport.Errors, e => e.Contains("NPC_MISSING", StringComparison.Ordinal));
            Assert.Contains(badReport.Errors, e => e.Contains("Quest prerequisite cycle detected", StringComparison.OrdinalIgnoreCase));
        }
        finally
        {
            if (Directory.Exists(tempDir)) Directory.Delete(tempDir, recursive: true);
        }
    }
}
