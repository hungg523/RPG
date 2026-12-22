using Rpg.Core.Common;

namespace Rpg.Core.Save;

public enum SaveInvariantSeverity { HardError, Warning }

public sealed record SaveInvariantIssue(string Code, SaveInvariantSeverity Severity, string Message);

public sealed record SaveInvariantReport(bool HasHardErrors, IReadOnlyList<SaveInvariantIssue> Issues);

public static class SaveInvariantRunner
{
    public static SaveInvariantReport Run(SaveModel model, IReadOnlySet<string>? validAreaIds = null, IReadOnlySet<string>? validPackIds = null, bool autoRepair = false)
    {
        var issues = new List<SaveInvariantIssue>();
        void Hard(string code, string message) => issues.Add(new(code, SaveInvariantSeverity.HardError, message));
        void Warn(string code, string message) => issues.Add(new(code, SaveInvariantSeverity.Warning, message));

        if (model.FormatVersion < 1 || model.FormatVersion > RuntimeConfig.CurrentSaveFormatVersion) Hard("format_version", "Save format version is unsupported.");
        if (string.IsNullOrWhiteSpace(model.CharacterName)) Hard("character_name", "Character name must not be blank.");
        if (model.TickCount < 0) Hard("tick_count", "Tick count must not be negative.");
        if (model.GameClockSeconds < 0 || double.IsNaN(model.GameClockSeconds) || double.IsInfinity(model.GameClockSeconds)) Hard("game_clock_seconds", "Game clock seconds must be finite and non-negative.");
        if (model.Level < 1) Hard("level", "Level must be at least one.");

        RepairNegativeCounts(model.ComponentCounts, "component_count_negative", "Component", autoRepair, Warn);
        RepairNegativeCounts(model.CurrencyCounts, "currency_count_negative", "Currency", autoRepair, Warn);
        if (validAreaIds != null && !validAreaIds.Contains(model.CurrentAreaId)) Warn("unknown_current_area", "Current area is not recognized.");
        RepairDuplicates(model.ClearedAreaIds, "duplicate_cleared_area", "Cleared area", autoRepair, Warn);
        RepairDuplicates(model.KilledBossIds, "duplicate_killed_boss", "Killed boss", autoRepair, Warn);
        if (model.HighestEndgameTierUnlocked < 1 || model.HighestEndgameTierUnlocked > 4)
        {
            Warn("endgame_tier_out_of_range", "Highest unlocked endgame tier must be between 1 and 4.");
            if (autoRepair) model.HighestEndgameTierUnlocked = Math.Clamp(model.HighestEndgameTierUnlocked, 1, 4);
        }
        RepairNegativeCounts(model.AchievementCounters, "achievement_counter_negative", "Achievement counter", autoRepair, Warn);
        RepairNegativeCounts(model.BestiaryKillCounts, "bestiary_kill_negative", "Bestiary kill", autoRepair, Warn);
        RepairNegativeCounts(model.MaterialMasteryXp, "material_mastery_xp_negative", "Material mastery XP", autoRepair, Warn);
        RepairDuplicates(model.UnlockedBlueprintIds, "duplicate_blueprint", "Unlocked blueprint", autoRepair, Warn);
        if (model.HighestSpireFloor < 0)
        {
            Warn("spire_floor_negative", "Highest Spire floor must not be negative.");
            if (autoRepair) model.HighestSpireFloor = 0;
        }
        if (validPackIds != null)
        {
            foreach (string packId in model.ActivePackIds.Where(p => !validPackIds.Contains(p)).Distinct(StringComparer.Ordinal))
            {
                Warn("missing_content_pack", $"Content pack '{packId}' referenced by save is not loaded.");
            }
        }
        return new SaveInvariantReport(issues.Any(i => i.Severity == SaveInvariantSeverity.HardError), issues);
    }

    private static void RepairNegativeCounts(Dictionary<string, int> counts, string code, string label, bool autoRepair, Action<string, string> warn)
    {
        foreach (string key in counts.Where(pair => pair.Value < 0).Select(pair => pair.Key).ToArray())
        {
            warn(code, $"{label} count for '{key}' is negative.");
            if (autoRepair) counts[key] = 0;
        }
    }

    private static void RepairDuplicates(List<string> ids, string code, string label, bool autoRepair, Action<string, string> warn)
    {
        if (ids.Count == ids.Distinct(StringComparer.Ordinal).Count()) return;
        warn(code, $"{label} IDs contain duplicates.");
        if (autoRepair)
        {
            var unique = ids.Distinct(StringComparer.Ordinal).ToList();
            ids.Clear();
            ids.AddRange(unique);
        }
    }
}
