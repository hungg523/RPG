using System.Text.Json;
using Rpg.Core.Common;
using Rpg.Core.World;

namespace Rpg.Content;

/// <summary>
/// Seeds canonical data-driven NPCs (aligned with docs/27) and the Act I-III + Endgame quest DAG.
/// </summary>
public static class QuestCatalogFactory
{
    public static void PopulateNpcsAndQuests(ContentRegistry reg)
    {
        if (reg.Npcs.Count == 0)
        {
            foreach (var npc in NpcCatalog.DefaultNpcs)
            {
                if (npc.Id == "NPC_ODVAR")
                {
                    var lines = npc.Lines.ToList();
                    lines.Add(new NpcDialogueLine(
                        "ODV_3",
                        "V3",
                        "The Watch bells stopped ringing after the Warlord's shard shattered. Whatever Draeven held back, the dial on the north square now remembers six more doors.",
                        UnlockCondition: "flag:B01_DEFEATED"));
                    reg.Npcs[npc.Id] = npc with { Lines = lines };
                }
                else if (npc.Id == "NPC_CORVIN")
                {
                    var lines = npc.Lines.ToList();
                    lines.Add(new NpcDialogueLine(
                        "CRV_3",
                        "V1",
                        "Break the brazier if you must — the ember-tithe wagons already cleared the eastern bend, and the Hymn carries farther than fire.",
                        UnlockCondition: "flag:B02_DEFEATED"));
                    reg.Npcs[npc.Id] = npc with { Lines = lines };
                }
                else if (npc.Id == "NPC_ROOK")
                {
                    var lines = npc.Lines.ToList();
                    lines.Add(new NpcDialogueLine(
                        "ROK_3",
                        "V2",
                        "The Answering Flame fell mid-hymn. Proceed beneath the waterline — the Sunken Crypt and Drowned Ossuary answer no gate seal.",
                        UnlockCondition: "flag:B02_DEFEATED"));
                    lines.Add(new NpcDialogueLine(
                        "ROK_5",
                        "V2",
                        "Before you take the Pass of Spears, read my Account: my pen skipped an hour at the fourth bell. Check the gate iron — you will find two closure times.",
                        UnlockCondition: "flag:ACT2_COMPLETE"));
                    lines.Add(new NpcDialogueLine(
                        "ROK_4",
                        "V2",
                        "Log entry appended: past the Keep's gate, a vertical echo repeats itself without closing. We call it the Endless Spire. Entry costs nothing; every fifth floor holds a keeper. Report floor five.",
                        UnlockCondition: "flag:B01_DEFEATED"));
                    reg.Npcs[npc.Id] = npc with { Lines = lines };
                }
                else if (npc.Id == "NPC_ASSAYER")
                {
                    var lines = npc.Lines.ToList();
                    lines.Add(new NpcDialogueLine(
                        "ASY_3",
                        "V3",
                        "The Keep's shard rings against six distant wounds now. Set the Resonance Dial to Ashglass first — weigh what comes back before waking the northern four.",
                        UnlockCondition: "flag:B01_DEFEATED"));
                    lines.Add(new NpcDialogueLine(
                        "ASY_4",
                        "V3",
                        "The caldera shard answered clean. Four breaches wake together now — Stillmere, Roarcliff, Weeping Fen, Deepmouth — and beyond them the folded mile awaits.",
                        UnlockCondition: "flag:ENDGAME_INITIATED"));
                    reg.Npcs[npc.Id] = npc with { Lines = lines };
                }
                else if (npc.Id == "NPC_SMITH")
                {
                    var lines = npc.Lines.ToList();
                    lines.Add(new NpcDialogueLine(
                        "SMT_3",
                        "V0",
                        "With the Warlord's shard unchained, the Ash Crucible wakes to four families: Iron Shard, Ash Hide, Fallglass Dust, and Void Essence. Test pairings in the basin to recover CMP blueprints; mastery sharpens every salvage.",
                        UnlockCondition: "flag:B01_DEFEATED"));
                    reg.Npcs[npc.Id] = npc with { Lines = lines };
                }
                else
                {
                    reg.Npcs[npc.Id] = npc;
                }
            }
        }

        if (reg.Quests.Count > 0) return;

        AddQuest(reg, "QST_PROLOGUE_01", "ACT01", QuestCategory.Main,
            "Prologue: Ashen Fields",
            "Cross the smoldering Ashen Fields and reach Hearthfall Sanctuary.",
            minLevel: 1, prereqs: [], reqFlags: [],
            giverNpc: null, turnInNpc: "NPC_ODVAR", autoAccept: true,
            steps:
            [
                new QuestStepDef("STP_PRO_1", "loc.qst.pro01.step1", "AR01",
                [
                    RegObj("OBJ_PRO_CACHE", QuestObjectiveKind.InteractProp, "SUPPLY_CACHE", 1, optional: true, "Open the Wayfarer Supply Cache"),
                    RegObj("OBJ_PRO_HUB", QuestObjectiveKind.EnterArea, "AR04", 1, optional: false, "Reach Hearthfall Sanctuary (AR04)")
                ])
            ],
            rewards: new QuestRewardDef(Xp: 120, FlameDust: 50, UnlockWaypointIds: ["AR04", "AR05"], SetFlags: ["PROLOGUE_DONE"]));

        AddQuest(reg, "QST_ACT1_01", "ACT01", QuestCategory.Main,
            "The Glass March",
            "Intercept Furnace-Speaker Vael along the eastbound ember-tithe road and reach Cinderwatch Bastion.",
            minLevel: 1, prereqs: ["QST_PROLOGUE_01"], reqFlags: [],
            giverNpc: "NPC_ODVAR", turnInNpc: "NPC_ODVAR", autoAccept: false,
            steps:
            [
                new QuestStepDef("STP_A1_01", "loc.qst.a1_01.step1", "AR05",
                [
                    RegObj("OBJ_A1_SB01", QuestObjectiveKind.KillBoss, "SB01", 1, false, "Defeat Furnace-Speaker Vael (AR05)"),
                    RegObj("OBJ_A1_AR06", QuestObjectiveKind.EnterArea, "AR06", 1, false, "Reach Cinderwatch Bastion (AR06)")
                ])
            ],
            rewards: new QuestRewardDef(Xp: 260, FlameDust: 100, UnlockWaypointIds: ["AR06"], SetFlags: ["ACT1_ROAD_CLEARED"]));

        AddQuest(reg, "QST_ACT1_02", "ACT01", QuestCategory.Main,
            "The Answering Flame",
            "Confront B02 The Answering Flame inside Cinderwatch Bastion as Corvin withdraws east, then report to Captain Ilyen Rook.",
            minLevel: 1, prereqs: ["QST_ACT1_01"], reqFlags: [],
            giverNpc: "NPC_ODVAR", turnInNpc: "NPC_ROOK", autoAccept: true,
            steps:
            [
                new QuestStepDef("STP_A1_02", "loc.qst.a1_02.step1", "AR06",
                [
                    RegObj("OBJ_A1_B02", QuestObjectiveKind.KillBoss, "B02", 1, false, "Slay B02 The Answering Flame (AR06)", ["B02_DEFEATED"])
                ])
            ],
            rewards: new QuestRewardDef(Xp: 500, FlameDust: 150, PassivePoints: 1, UnlockActId: "ACT01", UnlockWaypointIds: ["AR02"], SetFlags: ["ACT1_COMPLETE"]));

        AddQuest(reg, "QST_ACT2_01", "ACT02", QuestCategory.Main,
            "Beneath the Waterline",
            "Recover Ilvara's marginalia, clear Kennel-Master Vorn in AR02, defeat B03 The Ossuary King in AR07, and hear Rook's Account of the skipped hour.",
            minLevel: 1, prereqs: ["QST_ACT1_02"], reqFlags: [],
            giverNpc: "NPC_ROOK", turnInNpc: "NPC_ROOK", autoAccept: false,
            steps:
            [
                new QuestStepDef("STP_A2_01", "loc.qst.a2_01.step1", "AR02",
                [
                    RegObj("OBJ_A2_ILVARA", QuestObjectiveKind.TalkNpc, "NPC_ILVARA_LECTERN", 1, false, "Inspect Ilvara's Marginalia (AR02)"),
                    RegObj("OBJ_A2_SB02", QuestObjectiveKind.KillBoss, "SB02", 1, false, "Slay Kennel-Master Vorn (AR02)")
                ]),
                new QuestStepDef("STP_A2_02", "loc.qst.a2_01.step2", "AR07",
                [
                    RegObj("OBJ_A2_B03", QuestObjectiveKind.KillBoss, "B03", 1, false, "Slay B03 The Ossuary King (AR07) and return for Rook's Account", ["B03_DEFEATED"])
                ])
            ],
            rewards: new QuestRewardDef(Xp: 900, FlameDust: 250, PassivePoints: 1, UnlockActId: "ACT02", UnlockWaypointIds: ["AR08"], SetFlags: ["ACT2_COMPLETE"]));

        AddQuest(reg, "QST_ACT3_01", "ACT03", QuestCategory.Main,
            "The Bound Gate",
            "Cross the Pass of Spears (AR08) to inspect the gate's two closure times, then shatter the shard binding Draeven, The Warlord (B01), inside Warlord's Keep (AR03).",
            minLevel: 1, prereqs: ["QST_ACT2_01"], reqFlags: [],
            giverNpc: "NPC_ROOK", turnInNpc: "NPC_ODVAR", autoAccept: false,
            steps:
            [
                new QuestStepDef("STP_A3_01", "loc.qst.a3_01.step1", "AR08",
                [
                    RegObj("OBJ_A3_AR08", QuestObjectiveKind.EnterArea, "AR08", 1, false, "Cross the Pass of Spears (AR08) and inspect the double-scratched gate")
                ]),
                new QuestStepDef("STP_A3_02", "loc.qst.a3_01.step2", "AR03",
                [
                    RegObj("OBJ_A3_B01", QuestObjectiveKind.KillBoss, "B01", 1, false, "Break the shard binding B01 The Warlord (AR03)", ["B01_DEFEATED"])
                ])
            ],
            rewards: new QuestRewardDef(Xp: 1500, FlameDust: 400, PassivePoints: 2, UnlockActId: "ACT03", UnlockWaypointIds: ["AR09"], SetFlags: ["ACT3_COMPLETE"]));

        AddQuest(reg, "QST_ENDGAME_01", "ACT03", QuestCategory.Main,
            "Resonance Sites",
            "Enter Ashglass Caldera (AR09) via the Resonance Dial and defeat B04 The Cinder-Stuck to unseal the northern four breaches.",
            minLevel: 1, prereqs: ["QST_ACT3_01"], reqFlags: [],
            giverNpc: "NPC_ASSAYER", turnInNpc: "NPC_ASSAYER", autoAccept: false,
            steps:
            [
                new QuestStepDef("STP_END_01", "loc.qst.end01.step1", "AR09",
                [
                    RegObj("OBJ_END_B04", QuestObjectiveKind.KillBoss, "B04", 1, false, "Defeat B04 The Cinder-Stuck (AR09)")
                ])
            ],
            rewards: new QuestRewardDef(Xp: 2000, FlameDust: 600, DropTableId: DropTableCatalogFactory.IdCurrencyPool, UnlockWaypointIds: ["AR10", "AR11", "AR12", "AR13"], SetFlags: ["ENDGAME_INITIATED"]));

        AddQuest(reg, "QST_ENDGAME_02", "ACT03", QuestCategory.Main,
            "Chorus of the Breaches",
            "Silence B05 The Plane-Bound Chorus across AR10-AR13, then cross The Sundered Mile (AR14) to defeat B06 The Mile-Warden.",
            minLevel: 1, prereqs: ["QST_ENDGAME_01"], reqFlags: [],
            giverNpc: "NPC_ASSAYER", turnInNpc: "NPC_ASSAYER", autoAccept: false,
            steps:
            [
                new QuestStepDef("STP_END_02A", "loc.qst.end02.step1", "AR10",
                [
                    RegObj("OBJ_END_B05", QuestObjectiveKind.KillBoss, "B05", 1, false, "Silence B05 The Plane-Bound Chorus (AR10-AR13)")
                ]),
                new QuestStepDef("STP_END_02B", "loc.qst.end02.step2", "AR14",
                [
                    RegObj("OBJ_END_B06", QuestObjectiveKind.KillBoss, "B06", 1, false, "Defeat B06 The Mile-Warden (AR14)")
                ])
            ],
            rewards: new QuestRewardDef(Xp: 3000, FlameDust: 900, DropTableId: DropTableCatalogFactory.IdComponentPool, SetFlags: ["ENDGAME_BREACHES_SEALED"]));

        AddQuest(reg, "QST_ENDGAME_03", "ACT03", QuestCategory.Main,
            "Ascent of the Endless Spire",
            "Enter the Endless Spire from Hearthfall Sanctuary and defeat the milestone keeper on floor 5 for Captain Ilyen Rook.",
            minLevel: 1, prereqs: ["QST_ACT3_01"], reqFlags: [],
            giverNpc: "NPC_ROOK", turnInNpc: "NPC_ROOK", autoAccept: false,
            steps:
            [
                new QuestStepDef("STP_END_03", "loc.qst.end03.step1", "AR04",
                [
                    RegObj("OBJ_END_SPIRE5", QuestObjectiveKind.InteractProp, "SPIRE_FLOOR_5", 1, false, "Clear floor 5 of the Endless Spire")
                ])
            ],
            rewards: new QuestRewardDef(Xp: 2500, FlameDust: 750, DropTableId: DropTableCatalogFactory.IdComponentPool, PassivePoints: 1, SetFlags: ["SPIRE_MILESTONE_5"]));

        AddQuest(reg, "QST_SIDE_CRUCIBLE", "ACT01", QuestCategory.Side,
            "Ash Crucible Trial",
            "Reforge or upgrade any piece of gear using a crafting currency for Cinder-Smith Tarek.",
            minLevel: 1, prereqs: [], reqFlags: [],
            giverNpc: "NPC_SMITH", turnInNpc: "NPC_SMITH", autoAccept: false,
            steps:
            [
                new QuestStepDef("STP_SIDE_01", "loc.qst.side01.step1", "AR04",
                [
                    RegObj("OBJ_SIDE_CRAFT", QuestObjectiveKind.CraftItem, "ANY", 1, false, "Craft or reforge an item")
                ])
            ],
            rewards: new QuestRewardDef(Xp: 150, FlameDust: 50, DropTableId: DropTableCatalogFactory.IdComponentPool));
    }

    private static QuestObjectiveDef RegObj(
        string id,
        QuestObjectiveKind kind,
        string refId,
        int count,
        bool optional,
        string enDesc,
        IReadOnlyList<string>? onCompleteFlags = null)
    {
        string key = $"loc.qst.obj.{id.ToLowerInvariant()}";
        Loc.Register(key, enDesc);
        return new QuestObjectiveDef(id, kind, refId, count, optional, key, onCompleteFlags);
    }

    private static void AddQuest(
        ContentRegistry reg,
        string id,
        string actId,
        QuestCategory category,
        string enTitle,
        string enSummary,
        int minLevel,
        IReadOnlyList<string> prereqs,
        IReadOnlyList<string> reqFlags,
        string? giverNpc,
        string? turnInNpc,
        bool autoAccept,
        IReadOnlyList<QuestStepDef> steps,
        QuestRewardDef rewards)
    {
        string tKey = $"loc.qst.{id.ToLowerInvariant()}.title";
        string sKey = $"loc.qst.{id.ToLowerInvariant()}.summary";
        Loc.Register(tKey, enTitle);
        Loc.Register(sKey, enSummary);
        reg.Quests[id] = new QuestDefinition(
            id, actId, category, tKey, sKey, minLevel, prereqs, reqFlags,
            giverNpc, turnInNpc, autoAccept, steps, rewards);
    }
}
