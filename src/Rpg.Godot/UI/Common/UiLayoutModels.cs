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
                W("TitleHeader", "/MainMenu/CenterColumn/TitleHeader", "PanelContainer", 640, 110, 640, 128, "Ornate Brass Title Banner"),
                W("ActionButtons", "/MainMenu/CenterColumn/ActionButtons", "VBoxContainer", 740, 272, 440, 340, "Play / Gallery / Inventory / Tree / Settings"),
                W("SaveSlotsPanel", "/MainMenu/SaveSlotsPanel", "PanelContainer", 1320, 240, 540, 460, "3 Manual Save Slots + Autosave"),
                W("ScreenshotToolbar", "/MainMenu/ScreenshotHelper/Toolbar", "PanelContainer", 1420, 16, 484, 44, "Embedded Screenshot & Grid Bar")
            ]),
            "HUD" => CreateManifest("HUD", "Combat HUD", "res://src/Rpg.Godot/UI/Screens/HudScreen.tscn",
            [
                W("MinimapPanel", "/HUD/TopRight/MinimapPanel", "PanelContainer", 1628, 72, 268, 256, "Octagonal Minimap + Riftgate Switcher"),
                W("BossFrame", "/HUD/TopCenter/BossFrame", "PanelContainer", 620, 20, 680, 96, "Boss HP, Phase Pips, Ward & Resist Strip"),
                W("StatusTrack", "/HUD/BottomBar/StatusTrack", "HBoxContainer", 508, 864, 904, 44, "Last Epoch Active Buff/Ailment Pill Track"),
                W("HealthManaCluster", "/HUD/BottomBar/HealthManaCluster", "PanelContainer", 256, 916, 240, 144, "PoE Crimson Life + Energy Shield Globe"),
                W("SkillBar", "/HUD/BottomBar/SkillBar", "PanelContainer", 508, 916, 904, 144, "5-Flask Belt + 8-Slot Skill Console + 10-Segment XP"),
                W("CombatControlRow", "/HUD/BottomRight/CombatControlRow", "PanelContainer", 1424, 916, 472, 64, "PoE Cobalt Mana Globe + Sim/Archetype Controls"),
                W("QuickMenuBar", "/HUD/BottomRight/QuickMenuBar", "HBoxContainer", 1424, 992, 472, 68, "Brass Nav Strip [I P K C M U]"),
                W("ScreenshotToolbar", "/HUD/ScreenshotHelper/Toolbar", "PanelContainer", 1420, 16, 484, 44, "Embedded Screenshot & Grid Bar")
            ]),
            "Inventory" => CreateManifest("Inventory", "Inventory & Equipment", "res://src/Rpg.Godot/UI/Screens/InventoryScreen.tscn",
            [
                W("TooltipPreviewPanel", "/Inventory/Body/TooltipPreviewPanel", "PanelContainer", 680, 84, 420, 640, "PoE/Last Epoch Item Compare Tooltip"),
                W("EquipmentSlotsPanel", "/Inventory/Body/EquipmentSlotsPanel", "PanelContainer", 1120, 84, 768, 436, "Right-Docked Paper-Doll Silhouette (10 Slots)"),
                W("InventoryGridPanel", "/Inventory/Body/InventoryGridPanel", "PanelContainer", 1120, 532, 768, 320, "12x8 Caravan Stash & Bag Grid"),
                W("OverflowTray", "/Inventory/Body/OverflowTray", "PanelContainer", 1120, 864, 768, 116, "Overflow Safeguard Tray (U4)"),
                W("ScreenshotToolbar", "/Inventory/ScreenshotHelper/Toolbar", "PanelContainer", 1420, 16, 484, 44, "Embedded Screenshot & Grid Bar")
            ]),
            "PassiveTree" => CreateManifest("PassiveTree", "Passive Skill Tree", "res://src/Rpg.Godot/UI/Screens/PassiveTreeScreen.tscn",
            [
                W("TreeHeader", "/PassiveTree/Header", "PanelContainer", 48, 20, 1180, 64, "Devotion Affinity Totals + Points + Respec + Undo (U5/U6)"),
                W("GraphCanvas", "/PassiveTree/GraphCanvas", "PanelContainer", 48, 96, 1340, 900, "Celestial Devotion Sky + Brass Keystones"),
                W("NodeInspector", "/PassiveTree/NodeInspector", "PanelContainer", 1408, 96, 464, 900, "Devotion Tome Node Inspector & Allocate"),
                W("ScreenshotToolbar", "/PassiveTree/ScreenshotHelper/Toolbar", "PanelContainer", 1420, 16, 484, 44, "Embedded Screenshot & Grid Bar")
            ]),
            "Skills" => CreateManifest("Skills", "Skills & Support Gems", "res://src/Rpg.Godot/UI/Screens/SkillsScreen.tscn",
            [
                W("ActiveSkillsList", "/Skills/Body/ActiveSkillsList", "PanelContainer", 48, 96, 448, 900, "Mastery Thermometer + SKL001-SKL010"),
                W("SocketComposerPanel", "/Skills/Body/SocketComposerPanel", "PanelContainer", 516, 96, 856, 456, "PoE Linked 4-Socket Gem Chain (U7/U8)"),
                W("SupportStashPanel", "/Skills/Body/SupportStashPanel", "PanelContainer", 516, 568, 856, 428, "SUP001-SUP012 Compatibility Matrix"),
                W("SkillPreviewInspector", "/Skills/Body/SkillPreviewInspector", "PanelContainer", 1392, 96, 480, 900, "Last Epoch Hit/DoT/DPS Telemetry Inspector"),
                W("ScreenshotToolbar", "/Skills/ScreenshotHelper/Toolbar", "PanelContainer", 1420, 16, 484, 44, "Embedded Screenshot & Grid Bar")
            ]),
            "CharacterSheet" => CreateManifest("CharacterSheet", "Character Sheet", "res://src/Rpg.Godot/UI/Screens/CharacterSheetScreen.tscn",
            [
                W("AttributeAllocator", "/CharacterSheet/Body/AttributeAllocator", "PanelContainer", 36, 84, 580, 296, "Physique / Cunning / Spirit Left Dock"),
                W("OffenseStatsPanel", "/CharacterSheet/Body/OffenseStatsPanel", "PanelContainer", 36, 392, 580, 588, "Tab I/II Offense, OA & 6-Channel Penetration"),
                W("DefenseStatsPanel", "/CharacterSheet/Body/DefenseStatsPanel", "PanelContainer", 1248, 84, 636, 896, "Tab III Right Dock: EHP & 6 Resistance Bars [-50..+50]"),
                W("ScreenshotToolbar", "/CharacterSheet/ScreenshotHelper/Toolbar", "PanelContainer", 1420, 16, 484, 44, "Embedded Screenshot & Grid Bar")
            ]),
            "Map" => CreateManifest("Map", "World Map & Endgame Tiers", "res://src/Rpg.Godot/UI/Screens/MapScreen.tscn",
            [
                W("AreaRoutePanel", "/Map/Body/AreaRoutePanel", "PanelContainer", 48, 96, 640, 900, "Riftgate & Monolith Constellation Route (AR04->AR01->AR02->AR03)"),
                W("EndgameTierPanel", "/Map/Body/EndgameTierPanel", "PanelContainer", 708, 96, 568, 436, "PoE Map Device / Last Epoch Corruption Tier Dial"),
                W("MapModifiersPanel", "/Map/Body/MapModifiersPanel", "PanelContainer", 708, 548, 568, 448, "Inscribed Map Affixes (Cap 5)"),
                W("CodexLorePanel", "/Map/Body/CodexLorePanel", "PanelContainer", 1296, 96, 576, 900, "Inquisitor's Chronicle & Boss Lore"),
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
