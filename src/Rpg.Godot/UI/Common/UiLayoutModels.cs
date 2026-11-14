using System.Text.Json;

namespace Rpg.Godot.UI.Common;

public sealed record UiRectDto(float X, float Y, float Width, float Height);

public sealed record UiWidgetLayoutDto(
    string Name,
    string Path,
    string ControlType,
    UiRectDto Rect,
    bool Visible,
    string RoleNote = "");

public sealed record UiScreenLayoutManifest
{
    public string ScreenId { get; init; } = string.Empty;
    public string ScreenTitle { get; init; } = string.Empty;
    public string ScenePath { get; init; } = string.Empty;
    public int ReferenceWidth { get; init; } = 1920;
    public int ReferenceHeight { get; init; } = 1080;
    public float UiScalePercent { get; init; } = 100f;
    public string ScreenshotScriptPath { get; init; } = "res://src/Rpg.Godot/UI/Common/ui_screenshot_helper.gd";
    public List<UiWidgetLayoutDto> Panels { get; init; } = [];
}

/// <summary>
/// Headless layout manifest catalog & serializer allowing both Godot `Shift+F12` runtime exports
/// and CI `--export-ui-layouts` / xUnit verification to inspect every screen's geometry cleanly.
/// </summary>
public static class UiLayoutCatalog
{
    public static readonly string[] CanonicalScreenIds =
    [
        "MainMenu",
        "HUD",
        "Inventory",
        "PassiveTree",
        "Skills",
        "CharacterSheet",
        "Map",
        "Achievements",
        "Settings",
        "Death"
    ];

    public static List<UiScreenLayoutManifest> BuildAllCanonicalManifests(float uiScalePercent = 100f)
        => CanonicalScreenIds.Select(id => BuildCanonicalManifest(id, uiScalePercent)).ToList();

    public static UiScreenLayoutManifest BuildCanonicalManifest(string screenId, float uiScalePercent = 100f)
    {
        float s = Math.Clamp(uiScalePercent, 80f, 120f) / 100f;
        var baseManifest = screenId switch
        {
            "MainMenu" => CreateManifest("MainMenu", "Main Menu", "res://src/Rpg.Godot/UI/Screens/MainMenuScreen.tscn",
            [
                W("TitleHeader", "/MainMenu/CenterColumn/TitleHeader", "PanelContainer", 660, 140, 600, 110, "Title Banner"),
                W("ActionButtons", "/MainMenu/CenterColumn/ActionButtons", "VBoxContainer", 760, 300, 400, 320, "Play / Load / Settings / Gallery / Quit"),
                W("SaveSlotsPanel", "/MainMenu/SaveSlotsPanel", "PanelContainer", 1320, 260, 520, 420, "3 Manual Save Slots + Autosave"),
                W("ScreenshotToolbar", "/MainMenu/ScreenshotHelper/Toolbar", "PanelContainer", 1420, 16, 484, 44, "Embedded Screenshot & Grid Bar")
            ]),
            "HUD" => CreateManifest("HUD", "Combat HUD", "res://src/Rpg.Godot/UI/Screens/HudScreen.tscn",
            [
                W("HealthManaCluster", "/HUD/BottomBar/HealthManaCluster", "PanelContainer", 24, 900, 260, 156, "Health Orb / Mana Orb / ES"),
                W("SkillBar", "/HUD/BottomBar/SkillBar", "PanelContainer", 560, 956, 800, 96, "8-Slot Skill Bar + XP Bar"),
                W("MinimapPanel", "/HUD/TopLeft/MinimapPanel", "PanelContainer", 24, 24, 220, 220, "Zone Minimap + Map Mods"),
                W("BossFrame", "/HUD/TopCenter/BossFrame", "PanelContainer", 660, 24, 600, 84, "Boss HP, Phase & Immunity Banner"),
                W("StatusTrack", "/HUD/BottomLeft/StatusTrack", "HBoxContainer", 300, 900, 420, 44, "Active Buff/Debuff/DoT Icons"),
                W("QuickMenuBar", "/HUD/BottomRight/QuickMenuBar", "HBoxContainer", 1460, 988, 436, 56, "Nav Shortcuts [I P K C M U ESC]"),
                W("ScreenshotToolbar", "/HUD/ScreenshotHelper/Toolbar", "PanelContainer", 1420, 16, 484, 44, "Embedded Screenshot & Grid Bar")
            ]),
            "Inventory" => CreateManifest("Inventory", "Inventory & Equipment", "res://src/Rpg.Godot/UI/Screens/InventoryScreen.tscn",
            [
                W("EquipmentSlotsPanel", "/Inventory/Body/EquipmentSlotsPanel", "PanelContainer", 80, 120, 620, 820, "10 Canonical Paperdoll Slots + 2H Lock"),
                W("InventoryGridPanel", "/Inventory/Body/InventoryGridPanel", "PanelContainer", 740, 120, 740, 620, "12x8 Item Grid"),
                W("OverflowTray", "/Inventory/Body/OverflowTray", "PanelContainer", 740, 760, 740, 180, "Overflow Safeguard Tray (U4)"),
                W("TooltipPreviewPanel", "/Inventory/Body/TooltipPreviewPanel", "PanelContainer", 1500, 120, 380, 560, "Item Compare Tooltip (Alt+Hover)"),
                W("ScreenshotToolbar", "/Inventory/ScreenshotHelper/Toolbar", "PanelContainer", 1420, 16, 484, 44, "Embedded Screenshot & Grid Bar")
            ]),
            "PassiveTree" => CreateManifest("PassiveTree", "Passive Skill Tree", "res://src/Rpg.Godot/UI/Screens/PassiveTreeScreen.tscn",
            [
                W("TreeHeader", "/PassiveTree/Header", "PanelContainer", 48, 24, 920, 64, "Points Available + Respec + Undo (U5/U6)"),
                W("GraphCanvas", "/PassiveTree/GraphCanvas", "PanelContainer", 48, 104, 1340, 880, "40-Node 4-Branch Graph + 6 Alternative Locks"),
                W("NodeInspector", "/PassiveTree/NodeInspector", "PanelContainer", 1412, 104, 460, 420, "Hovered/Selected Node Modifiers & Allocate Button"),
                W("ScreenshotToolbar", "/PassiveTree/ScreenshotHelper/Toolbar", "PanelContainer", 1420, 16, 484, 44, "Embedded Screenshot & Grid Bar")
            ]),
            "Skills" => CreateManifest("Skills", "Skills & Support Gems", "res://src/Rpg.Godot/UI/Screens/SkillsScreen.tscn",
            [
                W("ActiveSkillsList", "/Skills/Body/ActiveSkillsList", "PanelContainer", 48, 104, 420, 860, "SKL001-SKL010 Roster"),
                W("SocketComposerPanel", "/Skills/Body/SocketComposerPanel", "PanelContainer", 492, 104, 880, 460, "3 Support Sockets + Live Preview DPS (U7/U8)"),
                W("SupportStashPanel", "/Skills/Body/SupportStashPanel", "PanelContainer", 492, 584, 880, 380, "SUP001-SUP012 Compatibility Matrix"),
                W("SkillPreviewInspector", "/Skills/Body/SkillPreviewInspector", "PanelContainer", 1396, 104, 476, 860, "Composed Tooltip, Cost, Cooldown, Radius"),
                W("ScreenshotToolbar", "/Skills/ScreenshotHelper/Toolbar", "PanelContainer", 1420, 16, 484, 44, "Embedded Screenshot & Grid Bar")
            ]),
            "CharacterSheet" => CreateManifest("CharacterSheet", "Character Sheet", "res://src/Rpg.Godot/UI/Screens/CharacterSheetScreen.tscn",
            [
                W("AttributeAllocator", "/CharacterSheet/Body/AttributeAllocator", "PanelContainer", 64, 104, 460, 440, "STR / DEX / INT [+1] Allocators"),
                W("OffenseStatsPanel", "/CharacterSheet/Body/OffenseStatsPanel", "PanelContainer", 548, 104, 620, 860, "DPS, Accuracy, Crit, Attack/Spell Speed, Pen"),
                W("DefenseStatsPanel", "/CharacterSheet/Body/DefenseStatsPanel", "PanelContainer", 1192, 104, 664, 860, "HP, Mana, ES, Evasion, Block, 6 Resists [-50..+50], EHP"),
                W("ScreenshotToolbar", "/CharacterSheet/ScreenshotHelper/Toolbar", "PanelContainer", 1420, 16, 484, 44, "Embedded Screenshot & Grid Bar")
            ]),
            "Map" => CreateManifest("Map", "World Map & Endgame Tiers", "res://src/Rpg.Godot/UI/Screens/MapScreen.tscn",
            [
                W("AreaRoutePanel", "/Map/Body/AreaRoutePanel", "PanelContainer", 48, 104, 640, 860, "ACT01-03 Route (AR01 -> AR02 -> AR03)"),
                W("EndgameTierPanel", "/Map/Body/EndgameTierPanel", "PanelContainer", 712, 104, 560, 420, "T1-T4 Tier Selector & Reward Scaling"),
                W("MapModifiersPanel", "/Map/Body/MapModifiersPanel", "PanelContainer", 712, 544, 560, 420, "Active Map Modifiers (Cap 5) + Enter Button"),
                W("CodexLorePanel", "/Map/Body/CodexLorePanel", "PanelContainer", 1296, 104, 576, 860, "Unlocked Area & Boss Lore Entries"),
                W("ScreenshotToolbar", "/Map/ScreenshotHelper/Toolbar", "PanelContainer", 1420, 16, 484, 44, "Embedded Screenshot & Grid Bar")
            ]),
            "Achievements" => CreateManifest("Achievements", "Achievements & Codex", "res://src/Rpg.Godot/UI/Screens/AchievementScreen.tscn",
            [
                W("CategoryTabs", "/Achievements/Header/CategoryTabs", "HBoxContainer", 48, 96, 1280, 48, "Combat / Progression / Loot / Endgame / Secrets"),
                W("AchievementGrid", "/Achievements/Body/AchievementGrid", "ScrollContainer", 48, 164, 1280, 820, "ACH001-ACH012 Cards & Progress Bars"),
                W("SummarySidebar", "/Achievements/Body/SummarySidebar", "PanelContainer", 1356, 164, 516, 820, "Completion Counter + Unlocked Bestiary Preview"),
                W("ScreenshotToolbar", "/Achievements/ScreenshotHelper/Toolbar", "PanelContainer", 1420, 16, 484, 44, "Embedded Screenshot & Grid Bar")
            ]),
            "Settings" => CreateManifest("Settings", "Settings & Keybinds", "res://src/Rpg.Godot/UI/Screens/SettingsScreen.tscn",
            [
                W("VideoAudioPanel", "/Settings/Body/VideoAudioPanel", "PanelContainer", 220, 120, 720, 780, "UI Scale 80%-120%, Fullscreen, Audio Sliders"),
                W("KeybindTablePanel", "/Settings/Body/KeybindTablePanel", "PanelContainer", 980, 120, 720, 780, "Rebindable Controls + Screenshot Shortcuts"),
                W("ScreenshotToolbar", "/Settings/ScreenshotHelper/Toolbar", "PanelContainer", 1420, 16, 484, 44, "Embedded Screenshot & Grid Bar")
            ]),
            _ => CreateManifest("Death", "Fallen in the Reach", "res://src/Rpg.Godot/UI/Screens/DeathScreen.tscn",
            [
                W("DeathSummaryModal", "/Death/CenterModal", "PanelContainer", 610, 300, 700, 420, "Checkpoint Respawn & Wipe Diagnostics"),
                W("ScreenshotToolbar", "/Death/ScreenshotHelper/Toolbar", "PanelContainer", 1420, 16, 484, 44, "Embedded Screenshot & Grid Bar")
            ])
        };

        return baseManifest with
        {
            UiScalePercent = Math.Clamp(uiScalePercent, 80f, 120f),
            Panels = baseManifest.Panels.Select(p => p with
            {
                Rect = new UiRectDto(
                    MathF.Round(p.Rect.X * s, 1),
                    MathF.Round(p.Rect.Y * s, 1),
                    MathF.Round(p.Rect.Width * s, 1),
                    MathF.Round(p.Rect.Height * s, 1))
            }).ToList()
        };
    }

    public static void ExportAllLayoutsToDirectory(string outputDir, float uiScalePercent = 100f)
    {
        Directory.CreateDirectory(outputDir);
        var opts = new JsonSerializerOptions { WriteIndented = true };
        foreach (var m in BuildAllCanonicalManifests(uiScalePercent))
        {
            string file = Path.Combine(outputDir, $"{m.ScreenId}.layout.json");
            File.WriteAllText(file, JsonSerializer.Serialize(m, opts));
        }
    }

    private static UiScreenLayoutManifest CreateManifest(string id, string title, string scenePath, List<UiWidgetLayoutDto> panels)
        => new() { ScreenId = id, ScreenTitle = title, ScenePath = scenePath, Panels = panels };

    private static UiWidgetLayoutDto W(string name, string path, string type, float x, float y, float w, float h, string note)
        => new(name, path, type, new UiRectDto(x, y, w, h), true, note);
}
