using Godot;
using Rpg.Godot.Adapters;
using Rpg.Godot.UI.Common;

namespace Rpg.Godot.UI;

/// <summary>
/// Interactive master UI preview gallery hosting all 10 canonical ARPG screens side-by-side in tabs + hotkeys (`I/P/K/C/M/U/ESC`).
/// Supports single-click or `Ctrl+Shift+F12` batch capture of all 10 screens across `100%` / `80%` / `120%` scales.
/// </summary>
public partial class ScreenPreviewGallery : Control
{
    private readonly GameSessionController _session = new();
    private readonly Dictionary<string, UiScreenBase> _screens = new(StringComparer.Ordinal);
    private Control _stage = null!;
    private PanelContainer _navBar = null!;
    private Label _statusBar = null!;
    private string _activeScreenId = "MainMenu";
    private bool _isBatchRunning;

    public override void _Ready()
    {
        SetAnchorsPreset(LayoutPreset.FullRect);
        SetMeta(UiScreenshotHelper.HandlerMetaKey, "csharp");
        if (GetNodeOrNull<CanvasLayer>("ScreenshotHelper") is { } gdHelper) gdHelper.Visible = false;

        var bg = new ColorRect { Color = UiDesignTokens.SurfaceCanvas };
        bg.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(bg);

        _stage = new Control { Name = "Stage" };
        _stage.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(_stage);

        BuildScreen<Screens.MainMenuScreen>("MainMenu");
        BuildScreen<Screens.HudScreen>("HUD");
        BuildScreen<Screens.InventoryScreen>("Inventory");
        BuildScreen<Screens.PassiveTreeScreen>("PassiveTree");
        BuildScreen<Screens.SkillsScreen>("Skills");
        BuildScreen<Screens.CharacterSheetScreen>("CharacterSheet");
        BuildScreen<Screens.MapScreen>("Map");
        BuildScreen<Screens.AchievementScreen>("Achievements");
        BuildScreen<Screens.SettingsScreen>("Settings");
        BuildScreen<Screens.DeathScreen>("Death");

        WireScreenEvents();

        // Gallery switcher strip docked cleanly at top-left (away from top-right ScreenshotToolbar)
        _navBar = new PanelContainer { Name = "GalleryNavBar", Position = new Vector2(16, 8), Size = new Vector2(1380, 44) };
        _navBar.AddThemeStyleboxOverride("panel", UiDesignTokens.CreatePanelStyle(UiDesignTokens.SurfaceElevated, UiDesignTokens.BorderSubtle, 4, 6));
        AddChild(_navBar);

        var navRow = new HBoxContainer();
        navRow.AddThemeConstantOverride("separation", 6);
        _navBar.AddChild(navRow);

        foreach (string id in UiLayoutCatalog.CanonicalScreenIds)
        {
            string screenId = id;
            var btn = new Button { Text = screenId, FocusMode = FocusModeEnum.None };
            btn.Pressed += () => SwitchScreen(screenId);
            navRow.AddChild(btn);
        }

        var batchBtn = new Button { Text = "Export All 10 (.png + .layout.json)", FocusMode = FocusModeEnum.None };
        batchBtn.Pressed += StartBatchCapture;
        navRow.AddChild(batchBtn);

        _statusBar = new Label { Position = new Vector2(20, 56), Text = "Ready | Hotkeys: [I/P/K/C/M/U/ESC] | F11 Grid | F12 Capture | Shift+F12 Crop+JSON | Ctrl+Shift+F12 All 10" };
        _statusBar.AddThemeColorOverride("font_color", UiDesignTokens.TextMuted);
        AddChild(_statusBar);

        bool autoCapture = OS.GetCmdlineArgs().Contains("--auto-capture-all", StringComparer.Ordinal)
            || OS.GetCmdlineUserArgs().Contains("--auto-capture-all", StringComparer.Ordinal);
        if (autoCapture)
        {
            _ = RunAutoCaptureAllAndQuit();
        }
        else
        {
            SwitchScreen("HUD");
        }
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event is not InputEventKey k || !k.IsPressed() || k.IsEcho()) return;

        switch (k.Keycode)
        {
            case Key.I: ToggleOrOpen("Inventory"); break;
            case Key.P: ToggleOrOpen("PassiveTree"); break;
            case Key.K: ToggleOrOpen("Skills"); break;
            case Key.C: ToggleOrOpen("CharacterSheet"); break;
            case Key.M: ToggleOrOpen("Map"); break;
            case Key.U: ToggleOrOpen("Achievements"); break;
            case Key.Escape: SwitchScreen(_activeScreenId == "HUD" ? "Settings" : "HUD"); break;
        }
    }

    public void SwitchScreen(string screenId)
    {
        if (!_screens.ContainsKey(screenId)) return;
        _activeScreenId = screenId;
        foreach (var kv in _screens)
        {
            kv.Value.Visible = kv.Key == screenId;
        }
        _screens[screenId].BindSession(_session);
        _statusBar.Text = $"Screen: {screenId} | Scale: {_session.UiScalePercent:F0}% | F11 Grid | F12 PNG | Shift+F12 Crop+JSON | Ctrl+Shift+F12 Batch All 10";
    }

    private void ToggleOrOpen(string screenId)
        => SwitchScreen(_activeScreenId == screenId ? "HUD" : screenId);

    private void BuildScreen<T>(string id) where T : UiScreenBase, new()
    {
        var screen = new T { Visible = false };
        _stage.AddChild(screen);
        screen.BindSession(_session);
        screen.ScreenshotHelper.BatchCaptureRequested += StartBatchCapture;
        screen.ScreenshotHelper.UiScaleChanged += pct => _session.UiScalePercent = pct;
        _screens[id] = screen;
    }

    private void WireScreenEvents()
    {
        if (_screens["MainMenu"] is Screens.MainMenuScreen mm)
            mm.NavigateRequested += target => SwitchScreen(target == "Gallery" ? "Inventory" : target);
        if (_screens["HUD"] is Screens.HudScreen hud)
            hud.NavigateRequested += SwitchScreen;
        if (_screens["Inventory"] is Screens.InventoryScreen inv) inv.CloseRequested += () => SwitchScreen("HUD");
        if (_screens["PassiveTree"] is Screens.PassiveTreeScreen pt) pt.CloseRequested += () => SwitchScreen("HUD");
        if (_screens["Skills"] is Screens.SkillsScreen sk) sk.CloseRequested += () => SwitchScreen("HUD");
        if (_screens["CharacterSheet"] is Screens.CharacterSheetScreen cs) cs.CloseRequested += () => SwitchScreen("HUD");
        if (_screens["Map"] is Screens.MapScreen map) map.CloseRequested += () => SwitchScreen("HUD");
        if (_screens["Achievements"] is Screens.AchievementScreen ach) ach.CloseRequested += () => SwitchScreen("HUD");
        if (_screens["Settings"] is Screens.SettingsScreen set) set.CloseRequested += () => SwitchScreen("HUD");
        if (_screens["Death"] is Screens.DeathScreen dth) dth.RespawnRequested += () => SwitchScreen("HUD");
    }

    private async void StartBatchCapture()
    {
        if (_isBatchRunning) return;
        _isBatchRunning = true;
        string prev = _activeScreenId;
        float prevScale = _session.UiScalePercent;
        bool prevNavVisible = _navBar?.Visible ?? true;
        bool prevStatusVisible = _statusBar?.Visible ?? true;

        try
        {
            if (_navBar != null) _navBar.Visible = false;
            if (_statusBar != null) _statusBar.Visible = false;

            foreach (float scale in new[] { 100f, 80f, 120f })
            {
                foreach (string id in UiLayoutCatalog.CanonicalScreenIds)
                {
                    SwitchScreen(id);
                    _screens[id].ScreenshotHelper.SetUiScalePercent(scale);
                    await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                    await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                    await _screens[id].ScreenshotHelper.CaptureScreenAndLayoutJsonAsync(capturePanelCrops: scale == 100f);
                }
            }
            if (_statusBar != null)
            {
                _statusBar.Text = "Batch capture complete: all 10 screens x 3 scales (80%/100%/120%) exported to res://screenshots/";
            }
        }
        finally
        {
            if (_navBar != null) _navBar.Visible = prevNavVisible;
            if (_statusBar != null) _statusBar.Visible = prevStatusVisible;
            _session.UiScalePercent = prevScale;
            SwitchScreen(prev);
            _screens[prev].ScreenshotHelper.SetUiScalePercent(prevScale);
            _isBatchRunning = false;
        }
    }

    private async Task RunAutoCaptureAllAndQuit()
    {
        if (_isBatchRunning) return;
        _isBatchRunning = true;
        int exitCode = 0;

        try
        {
            if (_navBar != null) _navBar.Visible = false;
            if (_statusBar != null) _statusBar.Visible = false;

            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);

            _session.PrepareRichPreviewState("AR03", "ASSASSIN", bossPhaseTarget: 2);

            foreach (string id in UiLayoutCatalog.CanonicalScreenIds)
            {
                if (_activeScreenId == id)
                {
                    string alt = id == UiLayoutCatalog.CanonicalScreenIds[0]
                        ? UiLayoutCatalog.CanonicalScreenIds[1]
                        : UiLayoutCatalog.CanonicalScreenIds[0];
                    SwitchScreen(alt);
                }
                SwitchScreen(id);

                // 1. Clean 100% + live layout JSON + panel crops
                _screens[id].ScreenshotHelper.SetUiScalePercent(100f);
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                await _screens[id].ScreenshotHelper.CaptureDeterministicNamedPngAsync(
                    fileName: $"{id}_100pct.png",
                    showGridOverlay: false,
                    capturePanelCrops: true,
                    subFolder: "",
                    layoutJsonFileName: $"{id}_live.layout.json",
                    cropTag: "100pct");

                // 2. F11 Grid Overlay at 100%
                await _screens[id].ScreenshotHelper.CaptureDeterministicNamedPngAsync(
                    fileName: $"{id}_grid_100pct.png",
                    showGridOverlay: true,
                    capturePanelCrops: false,
                    subFolder: "grid");

                // 3. 80% Scale
                _screens[id].ScreenshotHelper.SetUiScalePercent(80f);
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                await _screens[id].ScreenshotHelper.CaptureDeterministicNamedPngAsync(
                    fileName: $"{id}_80pct.png",
                    showGridOverlay: false,
                    capturePanelCrops: false,
                    subFolder: "scale_80");

                // 4. 120% Scale
                _screens[id].ScreenshotHelper.SetUiScalePercent(120f);
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                await _screens[id].ScreenshotHelper.CaptureDeterministicNamedPngAsync(
                    fileName: $"{id}_120pct.png",
                    showGridOverlay: false,
                    capturePanelCrops: false,
                    subFolder: "scale_120");
            }

            // 5. World & Boss Arena snapshots at 100% on HUD
            (string FileName, string AreaId, string Archetype, int BossPhase)[] worldSnapshots =
            {
                ("World_AR01_AshenFields_Combat.png", "AR01", "ARCANIST", 1),
                ("World_AR02_SunkenCrypt_Dungeon.png", "AR02", "ASSASSIN", 1),
                ("World_AR03_WarlordsKeep_BossPhase3.png", "AR03", "ASSASSIN", 3),
                ("World_AR04_Hearthfall_Hub.png", "AR04", "ARCANIST", 1),
                ("World_AR05_GlassMarch_Act1.png", "AR05", "ARCANIST", 1),
                ("World_AR06_CinderwatchBastion_BossB02.png", "AR06", "VANGUARD", 2)
            };

            foreach (var snap in worldSnapshots)
            {
                SwitchScreen("MainMenu");
                _session.PrepareRichPreviewState(snap.AreaId, snap.Archetype, snap.BossPhase);
                SwitchScreen("HUD");
                _screens["HUD"].ScreenshotHelper.SetUiScalePercent(100f);
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                await _screens["HUD"].ScreenshotHelper.CaptureDeterministicNamedPngAsync(
                    fileName: snap.FileName,
                    showGridOverlay: false,
                    capturePanelCrops: false,
                    subFolder: "world");
            }

            GD.Print($"[AutoCapture] Completed all 10 UI screens (100%/grid/80%/120%) + {worldSnapshots.Length} World/Boss snapshots.");
        }
        catch (System.Exception ex)
        {
            GD.PrintErr($"[AutoCapture] Failed: {ex}");
            exitCode = 1;
        }
        finally
        {
            _isBatchRunning = false;
            AssetRegistry.ClearCaches();
            GetTree().Quit(exitCode);
        }
    }
}
