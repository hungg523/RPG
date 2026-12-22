using Godot;
using Rpg.Core.Common;
using Rpg.Godot.Adapters;
using Rpg.Godot.UI.Common;

namespace Rpg.Godot.UI.Screens;

public partial class SettingsScreen : UiScreenBase
{
    public override string ScreenId => "Settings";
    public event Action? CloseRequested;

    private Label _scaleLabel = null!;
    private Label _statusLabel = null!;
    private Label _localeLabel = null!;
    private Label _assetStatusLabel = null!;
    private HSlider _scaleSlider = null!;
    private VBoxContainer _keybindBox = null!;

    protected override void BuildScreenUi()
    {
        var bg = new ColorRect { Color = UiDesignTokens.SurfaceCanvas };
        bg.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(bg);

        var body = new Control { Name = "Body" };
        body.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(body);

        var videoPanel = new PanelContainer { Name = "VideoAudioPanel", Position = new Vector2(220, 120), Size = new Vector2(720, 780) };
        videoPanel.AddThemeStyleboxOverride("panel", UiDesignTokens.CreateOrnatePanelStyle(UiDesignTokens.SurfaceElevated, UiDesignTokens.BorderGold, 14));
        body.AddChild(videoPanel);

        var vStack = new VBoxContainer();
        vStack.AddThemeConstantOverride("separation", 12);
        videoPanel.AddChild(vStack);

        var hdr = new Label { Text = "DISPLAY, UI SCALING & ARCHIVE CONTROLS" };
        hdr.AddThemeColorOverride("font_color", UiDesignTokens.TextAccentGold);
        vStack.AddChild(hdr);

        _scaleLabel = new Label { Text = "UI Scale: 100% (Supported: 80% - 120%)" };
        vStack.AddChild(_scaleLabel);

        _scaleSlider = new HSlider { MinValue = 80, MaxValue = 120, Step = 5, Value = 100, CustomMinimumSize = new Vector2(560, 28) };
        _scaleSlider.ValueChanged += val =>
        {
            float pct = (float)val;
            if (Session != null) Session.UiScalePercent = pct;
            ScreenshotHelper.SetUiScalePercent(pct);
            _scaleLabel.Text = $"UI Scale: {pct:F0}% (Supported: 80% - 120%)";
        };
        vStack.AddChild(_scaleSlider);

        var quickScaleRow = new HBoxContainer();
        quickScaleRow.AddThemeConstantOverride("separation", 8);
        vStack.AddChild(quickScaleRow);
        foreach (float preset in new[] { 80f, 100f, 120f })
        {
            var btn = new Button { Text = $"{preset:F0}%", CustomMinimumSize = new Vector2(84, 38), FocusMode = FocusModeEnum.None };
            UiDesignTokens.ApplyBeveledButtonTheme(btn, UiDesignTokens.BorderGold);
            btn.Pressed += () => _scaleSlider.Value = preset;
            quickScaleRow.AddChild(btn);
        }

        _statusLabel = new Label { Text = "Save System Ready (ARPGSAVE V1 CRC32 + GZip)" };
        vStack.AddChild(_statusLabel);

        var saveRow = new HBoxContainer();
        saveRow.AddThemeConstantOverride("separation", 10);
        vStack.AddChild(saveRow);
        var saveBtn = new Button { Text = "Quick Save (save_1.dat)", CustomMinimumSize = new Vector2(220, 42), FocusMode = FocusModeEnum.None };
        UiDesignTokens.ApplyBeveledButtonTheme(saveBtn, UiDesignTokens.BeneficialTeal);
        saveBtn.Pressed += () =>
        {
            if (Session == null) return;
            string path = Path.Combine(OS.GetUserDataDir(), "save_1.dat");
            var res = Session.SaveSlot(path);
            _statusLabel.Text = res.Success ? $"Saved cleanly to {path}" : $"Save deferred: {res.ErrorMessage}";
        };
        saveRow.AddChild(saveBtn);

        var loadBtn = new Button { Text = "Quick Load (save_1.dat)", CustomMinimumSize = new Vector2(220, 42), FocusMode = FocusModeEnum.None };
        UiDesignTokens.ApplyBeveledButtonTheme(loadBtn, UiDesignTokens.BorderGold);
        loadBtn.Pressed += () =>
        {
            if (Session == null) return;
            string path = Path.Combine(OS.GetUserDataDir(), "save_1.dat");
            var res = Session.LoadSlot(path);
            string detail = res.Warnings.Count > 0 ? string.Join("; ", res.Warnings) : res.ErrorMessage;
            _statusLabel.Text = res.Success ? $"Loaded cleanly ({detail})" : $"Load result: {res.ErrorMessage}";
        };
        saveRow.AddChild(loadBtn);

        _localeLabel = new Label { Text = "Language / Ngôn ngữ: EN" };
        vStack.AddChild(_localeLabel);

        var locRow = new HBoxContainer();
        locRow.AddThemeConstantOverride("separation", 8);
        vStack.AddChild(locRow);
        foreach (var (code, text) in new[] { ("en", "English [EN]"), ("vi", "Tiếng Việt [VI]") })
        {
            string locCode = code;
            var locBtn = new Button { Text = text, CustomMinimumSize = new Vector2(150, 38), FocusMode = FocusModeEnum.None };
            UiDesignTokens.ApplyBeveledButtonTheme(locBtn, UiDesignTokens.BorderGold);
            locBtn.Pressed += () =>
            {
                Loc.SetLocale(locCode);
                if (Session != null) OnSessionBound(Session);
                else _localeLabel.Text = $"Language / Ngôn ngữ: {Loc.CurrentLocale.ToUpperInvariant()}";
            };
            locRow.AddChild(locBtn);
        }

        _assetStatusLabel = new Label { Text = "Asset Pipeline: Procedural Fallback Ready | Audio Queue: 0", AutowrapMode = TextServer.AutowrapMode.Word };
        _assetStatusLabel.AddThemeColorOverride("font_color", UiDesignTokens.TextMuted);
        vStack.AddChild(_assetStatusLabel);

        var keyPanel = new PanelContainer { Name = "KeybindTablePanel", Position = new Vector2(980, 120), Size = new Vector2(720, 780) };
        keyPanel.AddThemeStyleboxOverride("panel", UiDesignTokens.CreateOrnatePanelStyle(UiDesignTokens.SurfacePanel, UiDesignTokens.BorderSubtle, 14));
        body.AddChild(keyPanel);
        _keybindBox = new VBoxContainer();
        _keybindBox.AddThemeConstantOverride("separation", 8);
        keyPanel.AddChild(_keybindBox);

        var closeBtn = new Button { Text = "Close [ESC]", Position = new Vector2(48, 40), Size = new Vector2(148, 42), FocusMode = FocusModeEnum.None };
        UiDesignTokens.ApplyBeveledButtonTheme(closeBtn, UiDesignTokens.BorderGold);
        closeBtn.Pressed += () => CloseRequested?.Invoke();
        AddChild(closeBtn);
    }

    protected override void OnSessionBound(GameSessionController session)
    {
        _scaleSlider.SetValueNoSignal(session.UiScalePercent);
        _scaleLabel.Text = $"UI Scale: {session.UiScalePercent:F0}% (Supported: 80% - 120%)";
        _localeLabel.Text = $"Language / Ngôn ngữ: {Loc.CurrentLocale.ToUpperInvariant()}";
        int slotCount = AssetRegistry.BuildCanonicalManifest(session.Catalog).Entries.Count;
        _assetStatusLabel.Text = $"Asset Pipeline: {slotCount} manifest slots (res://assets/) | Recent SFX/VFX: {session.RecentAudioVfxEvents.Count}";

        foreach (var c in _keybindBox.GetChildren()) c.QueueFree();
        var khdr = new Label { Text = "CANONICAL KEYBINDS & UI DEV SHORTCUTS (17 §4)" };
        khdr.AddThemeColorOverride("font_color", UiDesignTokens.TextAccentGold);
        _keybindBox.AddChild(khdr);

        string[] binds =
        [
            "1..8            -> Cast Skill Bar Slot 1..8",
            "F1..F5          -> Use Utility Flask",
            "Space           -> Toggle Real-Time 60Hz Mode",
            "Right-Click     -> Cast Slot 1 / Quick Equip",
            "I               -> Paper-Doll Inventory & Stash",
            "P               -> Devotion Constellation Passive Tree",
            "K               -> Mastery & Linked Support Skills",
            "C               -> Split Character Sheet & EHP Matrix",
            "M               -> Waygate World Map & Resonance Tiers",
            "U               -> Tome of Deeds & Bestiary",
            "ESC             -> Close Top Modal / Settings",
            "F11             -> Toggle 8/32/64px Grid & Rect Inspector",
            "F12             -> Capture Full Screen 1080p PNG",
            "Shift + F12     -> Capture Panel Crops + .layout.json",
            "Ctrl+Shift+F12  -> Batch Capture All 10 Screens"
        ];
        foreach (var line in binds)
        {
            _keybindBox.AddChild(new Label { Text = line });
        }
    }
}
