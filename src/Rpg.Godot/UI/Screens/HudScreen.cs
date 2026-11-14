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
    private HBoxContainer _skillSlotsRow = null!;
    private HBoxContainer _statusRow = null!;
    private Button _realTimeToggleBtn = null!;
    private Button _buildToggleBtn = null!;
    private string _flaskToast = string.Empty;

    protected override void BuildScreenUi()
    {
        // Background Live 2D Isometric World (`22` L0-L7)
        _worldArena = new PlayableWorldArena { Name = "WorldArenaHost", IsStandaloneMode = false };
        _worldArena.SetAnchorsPreset(LayoutPreset.FullRect);
        _worldArena.WorldStateChanged += () => { if (Session != null) RefreshLiveCombatHud(Session); };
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
        foreach (string z in new[] { "AR01", "AR02", "AR03", "AR04" })
        {
            string zoneId = z;
            var zBtn = new Button { Text = zoneId, CustomMinimumSize = new Vector2(58, 30), FocusMode = FocusModeEnum.None };
            UiDesignTokens.ApplyBeveledButtonTheme(zBtn);
            zBtn.Pressed += () =>
            {
                if (Session == null) return;
                Session.EnterArea(zoneId, tier: 2);
                OnSessionBound(Session);
            };
            zoneRow.AddChild(zBtn);
        }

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
        var lifeHdr = new Label { Text = "VITALS", CustomMinimumSize = new Vector2(110, 20), ClipText = true };
        lifeHdr.AddThemeColorOverride("font_color", UiDesignTokens.TextAccentGold);
        vitalsText.AddChild(lifeHdr);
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
            string next = Session.ActiveBuildArchetype == "ASSASSIN" ? "ARCANIST" : "ASSASSIN";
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
        Session.Player.RestoreFullResources();
        _flaskToast = $"[{flaskName} Flask Active]";
        RefreshLiveCombatHud(Session);
    }

    public override void _Process(double delta)
    {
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

    protected override void OnSessionBound(GameSessionController session)
    {
        RefreshLiveCombatHud(session);

        foreach (var ch in _skillSlotsRow.GetChildren()) ch.QueueFree();
        for (int i = 1; i <= RuntimeConfig.MaxSkillBarSlots; i++)
        {
            int slotIndex = i;
            var composed = session.GetComposedSlotSkill(slotIndex);
            string label = composed != null
                ? $"{slotIndex}: {Loc.Key(composed.BaseSkill.Name)}\n{composed.PreviewEstimatedDps:F0} DPS"
                : $"[{slotIndex}]\nEmpty";
            Color accent = composed != null
                ? UiDesignTokens.GetDamageTypeColor(composed.BaseSkill.DamageType)
                : UiDesignTokens.BorderSubtle;
            var btn = new Button { Text = label, CustomMinimumSize = new Vector2(107, 56), ClipText = true, FocusMode = FocusModeEnum.None };
            if (composed != null && AssetRegistry.TryLoadTexture2D(composed.BaseSkill.Id, out var skTex) && skTex != null)
            {
                btn.Icon = skTex;
                btn.ExpandIcon = true;
            }
            UiDesignTokens.ApplyBeveledButtonTheme(btn, accent, UiDesignTokens.SurfacePanel, null, padX: 4, padY: 2);
            btn.Pressed += () =>
            {
                if (Session == null) return;
                Session.CastSlotSkillAtTarget(slotIndex);
                if (!Session.IsRealTimeMode)
                {
                    Session.StepSimulationTicks(12);
                }
                RefreshLiveCombatHud(Session);
            };
            _skillSlotsRow.AddChild(btn);
        }
    }

    private void RefreshLiveCombatHud(GameSessionController session)
    {
        _worldArena.BindSession(session);
        _minimapRadar.QueueRedraw();
        _lifeGlobeCanvas.QueueRedraw();
        _manaGlobeCanvas.QueueRedraw();
        _xpSegmentOverlay.QueueRedraw();
        _bossTickOverlay.QueueRedraw();

        var p = session.Player;
        _conBar.MaxValue = Math.Max(1, p.MaxHealth);
        _conBar.Value = p.Health;
        _hpGlobeLabel.Text = $"HP {p.Health:F0}/{p.MaxHealth:F0}";
        _esGlobeLabel.Text = $"ES {p.EnergyShield:F0}/{p.MaxEnergyShield:F0}";

        _manaMiniBar.MaxValue = Math.Max(1, p.MaxMana);
        _manaMiniBar.Value = p.Mana;
        _manaGlobeLabel.Text = $"MP {p.Mana:F0}/{p.MaxMana:F0}";

        double xpNorm = session.Progression.GetNormalizedLevelProgress();
        _xpBar.Value = xpNorm;
        _xpLevelLabel.Text = $"Lv.{session.Progression.Level} ({xpNorm * 100.0:F0}%)";
        _realTimeToggleBtn.Text = session.IsRealTimeMode ? "RT: 60Hz" : "RT: OFF";
        _buildToggleBtn.Text = $"{session.ActiveBuildArchetype}";

        string areaName = session.WorldMap.CurrentArea != null ? Loc.Key(session.WorldMap.CurrentArea.Name) : "Ashen Fields";
        int mods = session.WorldMap.ActiveMapModifiers.Count;
        _mapLabel.Text = $"{areaName} (Lv.{session.WorldMap.EffectiveMonsterLevel})\nMods: {mods} | Foes: {session.ActiveMonsters.Count(m => m.Combatant.IsAlive)}";

        var boss = session.ActiveMonsters.FirstOrDefault(m => m.Template.Kind == CombatantKind.Boss);
        if (boss != null)
        {
            int phase = session.WorldMap.CurrentBossController?.CurrentPhase ?? 1;
            string imm = boss.Combatant.IsImmuneToDamage ? " [WARD IMMUNE]" : "";
            _bossHpBar.Visible = true;
            _bossHpBar.MaxValue = boss.Combatant.MaxHealth;
            _bossHpBar.Value = boss.Combatant.Health;
            _bossLabel.Text = $"{Loc.Key(boss.Template.Name)} — {boss.Combatant.Health:F0}/{boss.Combatant.MaxHealth:F0} (Phase {phase}/3){imm}";
            var res = boss.Combatant.Derived.Resistances;
            _bossResistLabel.Text =
                $"RES: PHYS {Val(res, DamageType.Physical):F0}% | FIRE {Val(res, DamageType.Fire):F0}% | COLD {Val(res, DamageType.Cold):F0}% | LIGHT {Val(res, DamageType.Lightning):F0}% | ACID {Val(res, DamageType.Acid):F0}% | CHAOS {Val(res, DamageType.Chaos):F0}%";
        }
        else
        {
            _bossHpBar.Visible = false;
            _bossLabel.Text = $"{areaName} — Sanctuary / Cleared Zone (Riftgates Active)";
            _bossResistLabel.Text = "ZONE STATUS: RIFTGATE ONLINE · PORTALS UNLOCKED";
        }

        foreach (var ch in _statusRow.GetChildren()) ch.QueueFree();
        AddStatusBadge(
            session.ActiveBuildArchetype == "ASSASSIN" ? "Shadow Veil (+25% Crit)" : "Arcane Aegis (+ES)",
            UiDesignTokens.BeneficialTeal);
        if (!string.IsNullOrEmpty(_flaskToast))
        {
            AddStatusBadge(_flaskToast, UiDesignTokens.BorderGold);
        }
        foreach (var st in session.DoTs.GetEffectsOnTarget(p.Id))
        {
            AddStatusBadge($"{Loc.Key(st.Name)} {st.RemainingSeconds:F1}s", UiDesignTokens.DamageDotViolet);
        }

        if (!p.IsAlive && Visible)
        {
            session.IsRealTimeMode = false;
            NavigateRequested?.Invoke("Death");
        }
    }

    private void AddStatusBadge(string text, Color border)
    {
        var pill = new PanelContainer();
        pill.AddThemeStyleboxOverride("panel", UiDesignTokens.CreatePanelStyle(UiDesignTokens.SurfaceCanvas, border, 3, 5));
        var lbl = new Label { Text = text };
        lbl.AddThemeColorOverride("font_color", border.Lightened(0.30f));
        pill.AddChild(lbl);
        _statusRow.AddChild(pill);
    }

    private static float Val(IReadOnlyDictionary<DamageType, float> map, DamageType dt)
        => map.TryGetValue(dt, out float v) ? v : 0f;

    private void OnDrawLifeGlobe()
    {
        var size = _lifeGlobeCanvas.Size;
        var center = size * 0.5f;
        float radius = Math.Min(size.X, size.Y) * 0.44f;
        float hpPct = Session != null ? Math.Clamp(Session.Player.Health / Math.Max(1f, Session.Player.MaxHealth), 0f, 1f) : 1f;
        float esPct = Session != null && Session.Player.MaxEnergyShield > 0f
            ? Math.Clamp(Session.Player.EnergyShield / Session.Player.MaxEnergyShield, 0f, 1f) : 0f;

        // Glass bowl background
        _lifeGlobeCanvas.DrawCircle(center, radius, UiDesignTokens.SurfaceCanvas);

        // Filled crimson life fluid (clipped polygon rows)
        DrawGlobeFluid(_lifeGlobeCanvas, center, radius - 3f, hpPct, UiDesignTokens.ResourceHealth, new Color(0.95f, 0.34f, 0.30f, 0.90f));

        // PoE / Last Epoch outer cyan Energy Shield crescent
        if (esPct > 0.01f)
        {
            _lifeGlobeCanvas.DrawArc(center, radius + 3.5f, -MathF.PI * 0.5f, -MathF.PI * 0.5f + MathF.Tau * esPct, 32, UiDesignTokens.ResourceEnergyShield.Lightened(0.25f), 4.0f);
        }

        // Brass cage ring & meridian rivets
        _lifeGlobeCanvas.DrawArc(center, radius, 0f, MathF.Tau, 40, UiDesignTokens.BorderGold, 3.0f);
        _lifeGlobeCanvas.DrawArc(center, radius - 4f, -MathF.PI * 0.85f, -MathF.PI * 0.40f, 16, new Color(1f, 0.95f, 0.90f, 0.35f), 2.5f);
        _lifeGlobeCanvas.DrawArc(center, radius * 0.72f, 0f, MathF.Tau, 24, UiDesignTokens.BorderSubtle with { A = 0.45f }, 1.0f);
    }

    private void OnDrawManaGlobe()
    {
        var size = _manaGlobeCanvas.Size;
        var center = size * 0.5f;
        float radius = Math.Min(size.X, size.Y) * 0.46f;
        float mpPct = Session != null ? Math.Clamp(Session.Player.Mana / Math.Max(1f, Session.Player.MaxMana), 0f, 1f) : 1f;

        _manaGlobeCanvas.DrawCircle(center, radius, UiDesignTokens.SurfaceCanvas);
        DrawGlobeFluid(_manaGlobeCanvas, center, radius - 2f, mpPct, UiDesignTokens.ResourceMana, new Color(0.36f, 0.66f, 0.98f, 0.90f));
        _manaGlobeCanvas.DrawArc(center, radius, 0f, MathF.Tau, 32, UiDesignTokens.BorderGold, 2.5f);
    }

    private static void DrawGlobeFluid(Control canvas, Vector2 center, float radius, float fillPct, Color bodyColor, Color surfaceGlow)
    {
        if (fillPct <= 0.01f) return;
        float fillTopY = center.Y + radius - (2f * radius * fillPct);
        var pts = new List<Vector2>();
        const int steps = 28;
        for (int i = 0; i <= steps; i++)
        {
            float a = MathF.PI * (float)i / steps; // bottom semicircle 0..PI, mirrored cleanly
            float x = center.X + MathF.Cos(a) * radius;
            float yBottom = center.Y + MathF.Sin(a) * radius;
            if (yBottom >= fillTopY)
            {
                pts.Add(new Vector2(x, yBottom));
            }
        }
        // Scanline horizontal bands give rock-solid convex circle-chord fill in Godot `_Draw`
        int bandCount = 24;
        for (int b = 0; b < bandCount; b++)
        {
            float y = Mathf.Lerp(fillTopY, center.Y + radius, (b + 0.5f) / bandCount);
            float dy = y - center.Y;
            float halfW = MathF.Sqrt(Math.Max(0f, radius * radius - dy * dy));
            if (halfW > 0.5f)
            {
                Color tint = b == 0 ? surfaceGlow : bodyColor.Darkened(b / (float)bandCount * 0.35f);
                canvas.DrawLine(new Vector2(center.X - halfW, y), new Vector2(center.X + halfW, y), tint, (2f * radius / bandCount) + 0.9f);
            }
        }
    }

    private void OnDrawXpSegments()
    {
        var rect = new Rect2(Vector2.Zero, _xpSegmentOverlay.Size);
        for (int s = 1; s < 10; s++)
        {
            float x = rect.Size.X * (s / 10f);
            _xpSegmentOverlay.DrawLine(new Vector2(x, 0), new Vector2(x, rect.Size.Y), UiDesignTokens.SurfaceCanvas, 2.0f);
        }
    }

    private void OnDrawBossPhaseTicks()
    {
        if (!_bossHpBar.Visible) return;
        var s = _bossTickOverlay.Size;
        foreach (float frac in new[] { 0.35f, 0.70f })
        {
            float x = s.X * frac;
            _bossTickOverlay.DrawLine(new Vector2(x, 0), new Vector2(x, s.Y), UiDesignTokens.BorderGold, 2.2f);
        }
    }

    private void OnDrawMinimapRadar()
    {
        var rect = new Rect2(Vector2.Zero, _minimapRadar.Size);
        _minimapRadar.DrawRect(rect, UiDesignTokens.SurfaceCanvas, filled: true);
        _minimapRadar.DrawRect(rect, UiDesignTokens.BorderGold, filled: false, width: 1.5f);

        var center = rect.Size * 0.5f;
        float ringR = Math.Min(rect.Size.X, rect.Size.Y) * 0.43f;
        _minimapRadar.DrawArc(center, ringR, 0f, MathF.Tau, 8, UiDesignTokens.BorderSubtle, 1.5f);
        _minimapRadar.DrawLine(new Vector2(center.X, 4), new Vector2(center.X, 12), UiDesignTokens.TextAccentGold, 1.5f);
        _minimapRadar.DrawLine(new Vector2(center.X, rect.Size.Y - 12), new Vector2(center.X, rect.Size.Y - 4), UiDesignTokens.BorderSubtle, 1.2f);
        UiDesignTokens.DrawCornerBrackets(_minimapRadar, rect, UiDesignTokens.BorderGold, 10f, 1.8f);

        if (Session == null) return;
        const float mapScale = 2.6f;

        foreach (var hz in Session.HazardSystem.Zones)
        {
            var rel = hz.Center - Session.Player.Position;
            var pt = center + new Vector2(rel.X * mapScale, rel.Y * mapScale);
            if (rect.HasPoint(pt)) _minimapRadar.DrawCircle(pt, 4.2f, UiDesignTokens.TelegraphDanger with { A = 0.55f });
        }

        foreach (var m in Session.ActiveMonsters)
        {
            if (!m.Combatant.IsAlive) continue;
            var rel = m.Combatant.Position - Session.Player.Position;
            var pt = center + new Vector2(rel.X * mapScale, rel.Y * mapScale);
            if (!rect.HasPoint(pt)) continue;
            bool isBoss = m.Template.Kind == CombatantKind.Boss;
            _minimapRadar.DrawCircle(pt, isBoss ? 5.5f : 2.8f, isBoss ? UiDesignTokens.TextAccentGold : UiDesignTokens.TelegraphDanger);
        }

        _minimapRadar.DrawCircle(center, 4.2f, UiDesignTokens.BeneficialTeal);
    }

    private Button MakeQuickBtn(string text, string target)
    {
        var b = new Button { Text = text, CustomMinimumSize = new Vector2(74, 56), ClipText = true, FocusMode = FocusModeEnum.None };
        UiDesignTokens.ApplyBeveledButtonTheme(b, UiDesignTokens.BorderGold, null, null, padX: 3, padY: 2);
        b.Pressed += () => NavigateRequested?.Invoke(target);
        return b;
    }
}
