using Godot;
using Rpg.Core.Common;
using Rpg.Core.Skills;
using Rpg.Core.Stats;
using Rpg.Godot.Adapters;
using Rpg.Godot.UI.Common;
using Rpg.Godot.World;

namespace Rpg.Godot.UI.Screens;

public partial class HudScreen : UiScreenBase
{
    public override string ScreenId => "HUD";
    public event Action<string>? NavigateRequested;

    private PlayableWorldArena _worldArena = null!;
    private Control _minimapRadar = null!;
    private Control _lifeGlobeCanvas = null!;
    private Control _manaGlobeCanvas = null!;
    private Control _xpSegmentOverlay = null!;
    private Control _bossTickOverlay = null!;
    private ProgressBar _conBar = null!;
    private ProgressBar _manaMiniBar = null!;
    private ProgressBar _xpBar = null!;
    private ProgressBar _bossHpBar = null!;
    private Label _hpGlobeLabel = null!;
    private Label _esGlobeLabel = null!;
    private Label _manaGlobeLabel = null!;
    private Label _mapLabel = null!;
    private Label _bossLabel = null!;
    private Label _bossResistLabel = null!;
    private Label _xpLevelLabel = null!;
    private Label _vitalsHeaderLabel = null!;
    private Label _questHeaderLabel = null!;
    private Label _questObjectiveLabel = null!;
    private Button _windupToggleBtn = null!;
    private PanelContainer _castPanel = null!;
    private ProgressBar _castBar = null!;
    private Label _castLabel = null!;
    private HBoxContainer _skillSlotsRow = null!;
    private HBoxContainer _statusRow = null!;
    private Button _realTimeToggleBtn = null!;
    private Button _buildToggleBtn = null!;
    private readonly Dictionary<int, Button> _skillButtons = new();
    private readonly Dictionary<string, Button> _flaskButtons = new();
    private readonly Dictionary<string, string> _flaskKeys = new();
    private string _flaskToast = string.Empty;

    protected override void BuildScreenUi()
    {
        // Background Live 2D Isometric World (`22` L0-L7)
        _worldArena = new PlayableWorldArena { Name = "WorldArenaHost", IsStandaloneMode = false };
        _worldArena.SetAnchorsPreset(LayoutPreset.FullRect);
        _worldArena.WorldStateChanged += () => { if (Session != null) RefreshLiveCombatHud(Session); };
        _worldArena.NavigateRequested += target => NavigateRequested?.Invoke(target);
        AddChild(_worldArena);

        // Top-Right Octagonal Minimap + Riftgate Switcher (`Y=72` below ScreenshotToolbar)
        var minimapPanel = new PanelContainer { Name = "MinimapPanel", Position = new Vector2(1628, 72), Size = new Vector2(268, 256) };
        minimapPanel.AddThemeStyleboxOverride("panel", UiDesignTokens.CreateOrnatePanelStyle(UiDesignTokens.SurfacePanel, UiDesignTokens.BorderGold, 8));
        AddChild(minimapPanel);
        var mapStack = new VBoxContainer();
        mapStack.AddThemeConstantOverride("separation", 5);
        minimapPanel.AddChild(mapStack);
        _mapLabel = new Label { Text = "AR01: Ashen Fields", ClipText = true };
        _mapLabel.AddThemeColorOverride("font_color", UiDesignTokens.TextAccentGold);
        mapStack.AddChild(_mapLabel);

        _minimapRadar = new Control { Name = "MinimapRadar", CustomMinimumSize = new Vector2(248, 128) };
        _minimapRadar.Draw += OnDrawMinimapRadar;
        mapStack.AddChild(_minimapRadar);

        var zoneRow = new HBoxContainer();
        zoneRow.AddThemeConstantOverride("separation", 4);
        mapStack.AddChild(zoneRow);
        foreach (string z in new[] { "AR01", "AR04", "AR05", "AR06" })
        {
            string zoneId = z;
            var zBtn = new Button { Text = zoneId, CustomMinimumSize = new Vector2(58, 30), FocusMode = FocusModeEnum.None };
            UiDesignTokens.ApplyBeveledButtonTheme(zBtn);
            zBtn.Pressed += () =>
            {
                if (Session == null) return;
                Session.TravelToWaypoint(zoneId, tier: 1);
                OnSessionBound(Session);
            };
            zoneRow.AddChild(zBtn);
        }

        BuildQuestAndCastOverlays();

        // Top-Center Boss Encounter Frame (Ward + Phase Ticks + Resist Strip)
        var bossPanel = new PanelContainer { Name = "BossFrame", Position = new Vector2(620, 20), Size = new Vector2(680, 96) };
        bossPanel.AddThemeStyleboxOverride("panel", UiDesignTokens.CreateOrnatePanelStyle(UiDesignTokens.SurfaceElevated, UiDesignTokens.BorderCrimson, 8));
        AddChild(bossPanel);
        var bossStack = new VBoxContainer();
        bossStack.AddThemeConstantOverride("separation", 3);
        bossPanel.AddChild(bossStack);
        _bossLabel = new Label { Text = "Boss Encounter Ready — B01 The Warlord", HorizontalAlignment = HorizontalAlignment.Center, ClipText = true };
        _bossLabel.AddThemeColorOverride("font_color", UiDesignTokens.TextAccentGold);
        bossStack.AddChild(_bossLabel);

        var bossBarHost = new Control { CustomMinimumSize = new Vector2(660, 20) };
        bossStack.AddChild(bossBarHost);
        _bossHpBar = new ProgressBar { MinValue = 0, MaxValue = 100, Value = 100, Position = Vector2.Zero, Size = new Vector2(660, 20) };
        UiDesignTokens.ApplyResourceBarStyle(_bossHpBar, UiDesignTokens.TelegraphDanger, UiDesignTokens.BorderGold);
        bossBarHost.AddChild(_bossHpBar);

        _bossTickOverlay = new Control { Position = Vector2.Zero, Size = new Vector2(660, 20), MouseFilter = MouseFilterEnum.Ignore };
        _bossTickOverlay.Draw += OnDrawBossPhaseTicks;
        bossBarHost.AddChild(_bossTickOverlay);

        _bossResistLabel = new Label
        {
            Text = "RES: PHYS 25% | FIRE 40% | COLD 20% | LIGHT 20% | PSN 30% | VOID 15%",
            HorizontalAlignment = HorizontalAlignment.Center,
            ClipText = true
        };
        _bossResistLabel.AddThemeColorOverride("font_color", UiDesignTokens.TextMuted);
        bossStack.AddChild(_bossResistLabel);

        // Last Epoch Buff & Ailment Pill Track (cleanly centered above bottom dock)
        _statusRow = new HBoxContainer { Name = "StatusTrack", Position = new Vector2(508, 864), Size = new Vector2(904, 44) };
        _statusRow.AddThemeConstantOverride("separation", 6);
        AddChild(_statusRow);

        // Left PoE Crimson Life + Cyan Energy Shield Globe Cluster
        var vitalsPanel = new PanelContainer { Name = "HealthManaCluster", Position = new Vector2(256, 916), Size = new Vector2(240, 144) };
        vitalsPanel.AddThemeStyleboxOverride("panel", UiDesignTokens.CreateOrnatePanelStyle(UiDesignTokens.SurfacePanel, UiDesignTokens.BorderCrimson, 6));
        AddChild(vitalsPanel);
        var vitalsRow = new HBoxContainer();
        vitalsRow.AddThemeConstantOverride("separation", 8);
        vitalsPanel.AddChild(vitalsRow);

        _lifeGlobeCanvas = new Control { Name = "LifeGlobe", CustomMinimumSize = new Vector2(106, 126) };
        _lifeGlobeCanvas.Draw += OnDrawLifeGlobe;
        vitalsRow.AddChild(_lifeGlobeCanvas);

        var vitalsText = new VBoxContainer();
        vitalsText.AddThemeConstantOverride("separation", 4);
        vitalsRow.AddChild(vitalsText);
        _vitalsHeaderLabel = new Label { Text = "VITALS", CustomMinimumSize = new Vector2(110, 20), ClipText = true };
        _vitalsHeaderLabel.AddThemeColorOverride("font_color", UiDesignTokens.TextAccentGold);
        vitalsText.AddChild(_vitalsHeaderLabel);
        _hpGlobeLabel = new Label { Text = "HP: 100/100", CustomMinimumSize = new Vector2(110, 24), ClipText = true };
        _hpGlobeLabel.AddThemeColorOverride("font_color", new Color(0.98f, 0.74f, 0.72f, 1f));
        vitalsText.AddChild(_hpGlobeLabel);
        _esGlobeLabel = new Label { Text = "ES: 0/0", CustomMinimumSize = new Vector2(110, 24), ClipText = true };
        _esGlobeLabel.AddThemeColorOverride("font_color", UiDesignTokens.ResourceEnergyShield.Lightened(0.25f));
        vitalsText.AddChild(_esGlobeLabel);
        _xpLevelLabel = new Label { Text = "Lv.1 · 25%", CustomMinimumSize = new Vector2(110, 24), ClipText = true };
        _xpLevelLabel.AddThemeColorOverride("font_color", UiDesignTokens.TextMuted);
        vitalsText.AddChild(_xpLevelLabel);

        // Bottom-Center 5-Flask Belt + 8-Slot Skill Console + 10-Segment XP Bar
        var skillPanel = new PanelContainer { Name = "SkillBar", Position = new Vector2(508, 916), Size = new Vector2(904, 144) };
        skillPanel.AddThemeStyleboxOverride("panel", UiDesignTokens.CreateOrnatePanelStyle(UiDesignTokens.SurfaceElevated, UiDesignTokens.BorderGold, 6));
        AddChild(skillPanel);
        var sbStack = new VBoxContainer();
        sbStack.AddThemeConstantOverride("separation", 4);
        skillPanel.AddChild(sbStack);

        var flaskAndBarsRow = new HBoxContainer();
        flaskAndBarsRow.AddThemeConstantOverride("separation", 6);
        sbStack.AddChild(flaskAndBarsRow);

        _conBar = new ProgressBar { MinValue = 0, MaxValue = 100, Value = 100, CustomMinimumSize = new Vector2(154, 24) };
        UiDesignTokens.ApplyResourceBarStyle(_conBar, UiDesignTokens.ResourceHealth, UiDesignTokens.BorderCrimson);
        flaskAndBarsRow.AddChild(_conBar);

        (string Key, string Name, Color Tint)[] flasks =
        [
            ("F1", "Life", UiDesignTokens.ResourceHealth),
            ("F2", "Mana", UiDesignTokens.ResourceMana),
            ("F3", "Quick", UiDesignTokens.BeneficialTeal),
            ("F4", "Iron", UiDesignTokens.BorderGold),
            ("F5", "Ward", UiDesignTokens.DamageDotViolet)
        ];
        foreach (var f in flasks)
        {
            string fName = f.Name;
            var fb = new Button { Text = $"[{f.Key}] {f.Name}", CustomMinimumSize = new Vector2(108, 28), ClipText = true, FocusMode = FocusModeEnum.None };
            UiDesignTokens.ApplyBeveledButtonTheme(fb, f.Tint, UiDesignTokens.SurfaceCanvas, f.Tint.Lightened(0.35f), padX: 3, padY: 2);
            fb.Pressed += () => UseUtilityFlask(fName);
            _flaskButtons[fName] = fb;
            _flaskKeys[fName] = f.Key;
            flaskAndBarsRow.AddChild(fb);
        }

        _manaMiniBar = new ProgressBar { MinValue = 0, MaxValue = 100, Value = 100, CustomMinimumSize = new Vector2(154, 24) };
        UiDesignTokens.ApplyResourceBarStyle(_manaMiniBar, UiDesignTokens.ResourceMana, UiDesignTokens.ResourceEnergyShield);
        flaskAndBarsRow.AddChild(_manaMiniBar);

        _skillSlotsRow = new HBoxContainer();
        _skillSlotsRow.AddThemeConstantOverride("separation", 5);
        sbStack.AddChild(_skillSlotsRow);

        var xpHost = new Control { CustomMinimumSize = new Vector2(888, 16) };
        sbStack.AddChild(xpHost);
        _xpBar = new ProgressBar { MinValue = 0, MaxValue = 1, Value = 0.25, Position = Vector2.Zero, Size = new Vector2(888, 16) };
        UiDesignTokens.ApplyResourceBarStyle(_xpBar, UiDesignTokens.TextAccentGold, UiDesignTokens.BorderSubtle);
        xpHost.AddChild(_xpBar);
        _xpSegmentOverlay = new Control { Position = Vector2.Zero, Size = new Vector2(888, 16), MouseFilter = MouseFilterEnum.Ignore };
        _xpSegmentOverlay.Draw += OnDrawXpSegments;
        xpHost.AddChild(_xpSegmentOverlay);

        // Bottom-Right PoE Mana Globe + Simulation Controls
        var combatPanel = new PanelContainer { Name = "CombatControlRow", Position = new Vector2(1424, 916), Size = new Vector2(472, 64) };
        combatPanel.AddThemeStyleboxOverride("panel", UiDesignTokens.CreateOrnatePanelStyle(UiDesignTokens.SurfacePanel, UiDesignTokens.ResourceMana, 5));
        AddChild(combatPanel);
        var simRow = new HBoxContainer();
        simRow.AddThemeConstantOverride("separation", 5);
        combatPanel.AddChild(simRow);

        _manaGlobeCanvas = new Control { Name = "ManaGlobe", CustomMinimumSize = new Vector2(44, 48) };
        _manaGlobeCanvas.Draw += OnDrawManaGlobe;
        simRow.AddChild(_manaGlobeCanvas);

        _manaGlobeLabel = new Label { Text = "MP: 50/50", CustomMinimumSize = new Vector2(106, 44), VerticalAlignment = VerticalAlignment.Center, ClipText = true };
        _manaGlobeLabel.AddThemeColorOverride("font_color", new Color(0.70f, 0.85f, 1.0f, 1f));
        simRow.AddChild(_manaGlobeLabel);

        var stepBtn = new Button { Text = "+0.5s", CustomMinimumSize = new Vector2(78, 42), ClipText = true, FocusMode = FocusModeEnum.None };
        UiDesignTokens.ApplyBeveledButtonTheme(stepBtn, UiDesignTokens.BorderGold, null, null, padX: 3, padY: 2);
        stepBtn.Pressed += () =>
        {
            if (Session == null) return;
            Session.StepSimulationTicks(30);
            RefreshLiveCombatHud(Session);
        };
        simRow.AddChild(stepBtn);

        _realTimeToggleBtn = new Button { Text = "RT: OFF", CustomMinimumSize = new Vector2(90, 42), ClipText = true, FocusMode = FocusModeEnum.None };
        UiDesignTokens.ApplyBeveledButtonTheme(_realTimeToggleBtn, UiDesignTokens.BorderGold, null, null, padX: 3, padY: 2);
        _realTimeToggleBtn.Pressed += ToggleRealTimeMode;
        simRow.AddChild(_realTimeToggleBtn);

        _buildToggleBtn = new Button { Text = "ASSASSIN", CustomMinimumSize = new Vector2(106, 42), ClipText = true, FocusMode = FocusModeEnum.None };
        UiDesignTokens.ApplyBeveledButtonTheme(_buildToggleBtn, UiDesignTokens.BeneficialTeal, null, null, padX: 3, padY: 2);
        _buildToggleBtn.Pressed += () =>
        {
            if (Session == null) return;
            string next = Session.ActiveBuildArchetype switch
            {
                "ASSASSIN" => "ARCANIST",
                "ARCANIST" => "VANGUARD",
                _ => "ASSASSIN"
            };
            Session.ApplyBuildArchetype(next);
            OnSessionBound(Session);
        };
        simRow.AddChild(_buildToggleBtn);

        // Brass Quick Navigation Strip
        var quickPanel = new HBoxContainer { Name = "QuickMenuBar", Position = new Vector2(1424, 992), Size = new Vector2(472, 68) };
        quickPanel.AddThemeConstantOverride("separation", 5);
        AddChild(quickPanel);
        quickPanel.AddChild(MakeQuickBtn("INV\n[I]", "Inventory"));
        quickPanel.AddChild(MakeQuickBtn("DEV\n[P]", "PassiveTree"));
        quickPanel.AddChild(MakeQuickBtn("SKL\n[K]", "Skills"));
        quickPanel.AddChild(MakeQuickBtn("CHR\n[C]", "CharacterSheet"));
        quickPanel.AddChild(MakeQuickBtn("MAP\n[M]", "Map"));
        quickPanel.AddChild(MakeQuickBtn("ACH\n[U]", "Achievements"));
    }

    private void ToggleRealTimeMode()
    {
        if (Session == null) return;
        Session.IsRealTimeMode = !Session.IsRealTimeMode;
        RefreshLiveCombatHud(Session);
    }

    private void UseUtilityFlask(string flaskName)
    {
        if (Session == null) return;
        Session.TryUseUtilityFlask(flaskName);
        _flaskToast = Session.LastStatusToast;
        RefreshLiveCombatHud(Session);
    }

    public override void _Process(double delta)
    {
        base._Process(delta);
        if (!Visible || Session is not { IsRealTimeMode: true }) return;
        if (Session.TickRealTime((float)delta) > 0)
        {
            RefreshLiveCombatHud(Session);
        }
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (!Visible || Session == null) return;
        if (@event is not InputEventKey k || !k.IsPressed() || k.IsEcho()) return;

        if (k.Keycode == Key.Space)
        {
            ToggleRealTimeMode();
            GetViewport().SetInputAsHandled();
            return;
        }

        string? flask = k.Keycode switch
        {
            Key.F1 => "Life",
            Key.F2 => "Mana",
            Key.F3 => "Quick",
            Key.F4 => "Iron",
            Key.F5 => "Ward",
            _ => null
        };
        if (flask != null)
        {
            UseUtilityFlask(flask);
            GetViewport().SetInputAsHandled();
            return;
        }

        int slot = k.Keycode switch
        {
            Key.Key1 => 1,
            Key.Key2 => 2,
            Key.Key3 => 3,
            Key.Key4 => 4,
            Key.Key5 => 5,
            Key.Key6 => 6,
            Key.Key7 => 7,
            Key.Key8 => 8,
            _ => 0
        };
        if (slot > 0)
        {
            Session.CastSlotSkillAtTarget(slot);
            if (!Session.IsRealTimeMode)
            {
                Session.StepSimulationTicks(12);
            }
            RefreshLiveCombatHud(Session);
            GetViewport().SetInputAsHandled();
        }
    }
}
