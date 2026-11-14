using Rpg.Core.Combat;
using Rpg.Core.Progression;
using Rpg.Core.Save;
using Rpg.Core.Stats;

namespace Rpg.Godot.Adapters;

public sealed partial class GameSessionController
{
    public void ApplyBuildArchetype(string archetypeId)
    {
        ActiveBuildArchetype = archetypeId.Equals("ARCANIST", StringComparison.OrdinalIgnoreCase) ? "ARCANIST" : "ASSASSIN";
        if (ActiveBuildArchetype == "ASSASSIN")
        {
            SkillBar[1] = ("SKL004", ["SUP006", "SUP011"]);
            SkillBar[2] = ("SKL006", ["SUP008", "SUP012"]);
            SkillBar[3] = ("SKL008", ["SUP001", "SUP006"]);
            SkillBar[4] = ("SKL009", ["SUP006", "SUP007"]);
        }
        else
        {
            SkillBar[1] = ("SKL001", ["SUP001", "SUP002"]);
            SkillBar[2] = ("SKL002", ["SUP011", "SUP012"]);
            SkillBar[3] = ("SKL005", ["SUP002", "SUP011"]);
            SkillBar[4] = ("SKL003", ["SUP004", "SUP008"]);
        }
        LastStatusToast = $"Applied {ActiveBuildArchetype} build preset";
    }

    public PassiveAllocationResult AllocatePassive(string nodeId)
    {
        var res = PassiveTree.Allocate(nodeId, Progression, Player);
        if (res.Success)
        {
            Achievements.RecordEvent("PassiveAllocated", nodeId, PassiveTree.AllocatedNodeIds.Count, isAbsoluteMax: true);
        }
        LastStatusToast = res.Message;
        return res;
    }

    public void RespawnAtCheckpoint()
    {
        if (WorldMap.CurrentBossController != null)
        {
            var boss = ActiveMonsters.FirstOrDefault(m => m.Template.Kind == CombatantKind.Boss);
            if (boss != null)
            {
                WorldMap.CurrentBossController.ResetOnPlayerWipe(boss, boss.SpawnPosition);
            }
        }
        Player.Position = WorldMap.ActiveCheckpoint;
        Player.RestoreFullResources();
        LastStatusToast = "Respawned at last checkpoint.";
    }

    public SaveLoadResult SaveSlot(string path)
    {
        var slots = SkillBar.Select(kv => new SavedSkillSlotDto(kv.Key, kv.Value.SkillId, kv.Value.SupportIds)).ToList();
        var model = SaveManager.CaptureState(
            Player, Progression, PassiveTree, Equipment, Inventory,
            slots, WorldMap, Achievements, UnlockedLoreIds, Rng, Clock, UiScalePercent);
        bool inCombat = Player.InCombat(Clock.ElapsedSeconds);
        return SaveManager.SaveToFile(path, model, inCombat);
    }

    public SaveLoadResult LoadSlot(string path)
    {
        var load = SaveManager.LoadFromFile(path);
        if (!load.Success || load.Model == null) return load;

        SaveManager.ApplyToRuntime(
            load.Model, Player, Progression, PassiveTree, Equipment, Inventory, WorldMap, Achievements, Clock,
            Catalog.BaseItems, Catalog.Affixes, Catalog.UniqueItems, Catalog.Skills,
            out var restoredSlots, out var restoredRng);

        SkillBar.Clear();
        foreach (var s in restoredSlots) SkillBar[s.SlotIndex] = (s.SkillId, s.SupportIds);
        UnlockedLoreIds.Clear();
        foreach (var l in load.Model.UnlockedLoreIds) UnlockedLoreIds.Add(l);
        RestoreWaypointsFromWorldState(load.Model.CurrentAreaId);
        UiScalePercent = load.Model.UiScalePercent;
        Rng = restoredRng;
        return load;
    }

    private void RestoreWaypointsFromWorldState(string? savedAreaId)
    {
        UnlockedWaypointIds.Clear();
        UnlockedWaypointIds.Add("AR01");
        if (WorldMap.ClearedAreaIds.Contains("AR01") || WorldMap.CompletedActIds.Contains("ACT01") ||
            savedAreaId == "AR04" || WorldMap.CurrentArea?.Id == "AR04")
        {
            UnlockedWaypointIds.Add("AR04");
            UnlockedWaypointIds.Add("AR02");
        }
        if (WorldMap.ClearedAreaIds.Contains("AR02") || WorldMap.CompletedActIds.Contains("ACT02") ||
            savedAreaId == "AR03" || WorldMap.CurrentArea?.Id == "AR03")
        {
            UnlockedWaypointIds.Add("AR03");
        }
        if (WorldMap.CompletedActIds.Contains("ACT03"))
        {
            UnlockedWaypointIds.UnionWith(["AR01", "AR02", "AR03", "AR04"]);
        }
        if (!string.IsNullOrEmpty(savedAreaId))
        {
            UnlockedWaypointIds.Add(savedAreaId);
        }
        if (!string.IsNullOrEmpty(WorldMap.CurrentArea?.Id))
        {
            UnlockedWaypointIds.Add(WorldMap.CurrentArea.Id);
        }
    }
}
