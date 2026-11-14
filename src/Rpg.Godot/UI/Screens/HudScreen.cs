using Godot;
using Rpg.Core.Common;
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
    private ProgressBar _hpBar = null!;
    private ProgressBar _esBar = null!;
    private ProgressBar _manaBar = null!;
    private ProgressBar _xpBar = null!;
    private ProgressBar _bossHpBar = null!;
    private Label _hpLabel = null!;
    private Label _manaLabel = null!;
    private Label _mapLabel = null!;
    private Label _bossLabel = null!;
    private HBoxContainer _skillSlotsRow = null!;
    private HBoxContainer _statusRow = null!;
    private Button _buildToggleBtn = null!;

    protected override void BuildScreenUi()
    {
        // Background Live 2D Isometric World (`22` L0-L7)
        _worldArena = new PlayableWorldArena { Name = "WorldArenaHost", IsStandaloneMode = false };
        _worldArena.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(_worldArena);

        // Top-Left Minimap + Zone Switcher (`17` §3.1)
        var minimapPanel = new PanelContainer { Name = "MinimapPanel", Position = new Vector2(24, 24), Size = new Vector2(268, 252) };
        minimapPanel.AddThemeStyleboxOverride("panel", UiDesignTokens.CreatePanelStyle());
        AddChild(minimapPanel);
        var mapStack = new VBoxContainer();
        mapStack.AddThemeConstantOverride("separation", 6);
        minimapPanel.AddChild(mapStack);
        _mapLabel = new Label { Text = "AR01: Ashen Fields" };
        _mapLabel.AddThemeColorOverride("font_color", UiDesignTokens.TextAccentGold);
        mapStack.AddChild(_mapLabel);

        _minimapRadar = new Control { Name = "MinimapRadar", CustomMinimumSize = new Vector2(240, 128) };
        _minimapRadar.Draw += OnDrawMinimapRadar;
        mapStack.AddChild(_minimapRadar);

        var zoneRow = new HBoxContainer();
        zoneRow.AddThemeConstantOverride("separation", 4);
        mapStack.AddChild(zoneRow);
        foreach (string z in new[] { "AR01", "AR02", "AR03", "AR04" })
        {
            string zoneId = z;
            var zBtn = new Button { Text = zoneId, FocusMode = FocusModeEnum.None };
            zBtn.Pressed += () =>
            {
                if (Session == null) return;
                Session.EnterArea(zoneId, tier: 2);
                OnSessionBound(Session);
            };
            zoneRow.AddChild(zBtn);
        }

        // Top-Center Boss Frame (`15` §7.2, `17` §3.2)
        var bossPanel = new PanelContainer { Name = "BossFrame", Position = new Vector2(640, 24), Size = new Vector2(640, 96) };
        bossPanel.AddThemeStyleboxOverride("panel", UiDesignTokens.CreatePanelStyle(UiDesignTokens.SurfaceElevated, UiDesignTokens.TelegraphDanger));
        AddChild(bossPanel);
        var bossStack = new VBoxContainer();
        bossStack.AddThemeConstantOverride("separation", 6);
        bossPanel.AddChild(bossStack);
        _bossLabel = new Label { Text = "Boss Encounter Ready — B01 The Warlord", HorizontalAlignment = HorizontalAlignment.Center };
        bossStack.AddChild(_bossLabel);
        _bossHpBar = new ProgressBar { MinValue = 0, MaxValue = 100, Value = 100, CustomMinimumSize = new Vector2(600, 18) };
        ApplyBarColors(_bossHpBar, UiDesignTokens.TelegraphDanger);
        bossStack.AddChild(_bossHpBar);

        // Bottom-Left Health/Mana/ES Cluster
        var vitalsPanel = new PanelContainer { Name = "HealthManaCluster", Position = new Vector2(24, 892), Size = new Vector2(280, 164) };
        vitalsPanel.AddThemeStyleboxOverride("panel", UiDesignTokens.CreatePanelStyle());
        AddChild(vitalsPanel);
        var vStack = new VBoxContainer();
        vStack.AddThemeConstantOverride("separation", 4);
        vitalsPanel.AddChild(vStack);

        _hpLabel = new Label { Text = "HP: 100 / 100" };
        _hpBar = new ProgressBar { MinValue = 0, MaxValue = 100, Value = 100, CustomMinimumSize = new Vector2(248, 22) };
        ApplyBarColors(_hpBar, UiDesignTokens.ResourceHealth);
        _esBar = new ProgressBar { MinValue = 0, MaxValue = 100, Value = 100, CustomMinimumSize = new Vector2(248, 12) };
        ApplyBarColors(_esBar, UiDesignTokens.ResourceEnergyShield);
        _manaLabel = new Label { Text = "Mana: 50 / 50" };
        _manaBar = new ProgressBar { MinValue = 0, MaxValue = 100, Value = 50, CustomMinimumSize = new Vector2(248, 18) };
        ApplyBarColors(_manaBar, UiDesignTokens.ResourceMana);
        vStack.AddChild(_hpLabel);
        vStack.AddChild(_hpBar);
        vStack.AddChild(_esBar);
        vStack.AddChild(_manaLabel);
        vStack.AddChild(_manaBar);

        // Active Status Bar (cleanly above SkillBar row so 0 horizontal collision)
        _statusRow = new HBoxContainer { Name = "StatusTrack", Position = new Vector2(320, 892), Size = new Vector2(210, 40) };
        _statusRow.AddThemeConstantOverride("separation", 6);
        AddChild(_statusRow);

        // Bottom-Center 8-Slot Skill Bar + XP Strip (X=312..1324 leaves 48px gap before CombatControlRow)
        var skillPanel = new PanelContainer { Name = "SkillBar", Position = new Vector2(312, 944), Size = new Vector2(1012, 112) };
        skillPanel.AddThemeStyleboxOverride("panel", UiDesignTokens.CreatePanelStyle(UiDesignTokens.SurfaceElevated, UiDesignTokens.BorderGold));
        AddChild(skillPanel);
        var sbStack = new VBoxContainer();
        sbStack.AddThemeConstantOverride("separation", 6);
        skillPanel.AddChild(sbStack);
        _skillSlotsRow = new HBoxContainer();
        _skillSlotsRow.AddThemeConstantOverride("separation", 6);
        sbStack.AddChild(_skillSlotsRow);
        _xpBar = new ProgressBar { MinValue = 0, MaxValue = 1, Value = 0.25, CustomMinimumSize = new Vector2(970, 10) };
        ApplyBarColors(_xpBar, UiDesignTokens.TextAccentGold);
        sbStack.AddChild(_xpBar);

        // Bottom-Right Live Combat Simulator Bar + Quick Navigation
        var simPanel = new HBoxContainer { Name = "CombatControlRow", Position = new Vector2(1372, 940), Size = new Vector2(524, 44) };
        simPanel.AddThemeConstantOverride("separation", 8);
        AddChild(simPanel);
        var stepBtn = new Button { Text = "Step Sim (+0.5s)", FocusMode = FocusModeEnum.None };
        stepBtn.Pressed += () =>
        {
            if (Session == null) return;
            Session.StepSimulationTicks(30);
            OnSessionBound(Session);
        };
        simPanel.AddChild(stepBtn);

        _buildToggleBtn = new Button { Text = "Build: ASSASSIN", FocusMode = FocusModeEnum.None };
        _buildToggleBtn.Pressed += () =>
        {
            if (Session == null) return;
            string next = Session.ActiveBuildArchetype == "ASSASSIN" ? "ARCANIST" : "ASSASSIN";
            Session.ApplyBuildArchetype(next);
            OnSessionBound(Session);
        };
        simPanel.AddChild(_buildToggleBtn);

        var quickPanel = new HBoxContainer { Name = "QuickMenuBar", Position = new Vector2(1372, 996), Size = new Vector2(524, 52) };
        quickPanel.AddThemeConstantOverride("separation", 6);
        AddChild(quickPanel);
        quickPanel.AddChild(MakeQuickBtn("Inv [I]", "Inventory"));
        quickPanel.AddChild(MakeQuickBtn("Tree [P]", "PassiveTree"));
        quickPanel.AddChild(MakeQuickBtn("Skills [K]", "Skills"));
        quickPanel.AddChild(MakeQuickBtn("Stats [C]", "CharacterSheet"));
        quickPanel.AddChild(MakeQuickBtn("Map [M]", "Map"));
        quickPanel.AddChild(MakeQuickBtn("Ach [U]", "Achievements"));
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (!Visible || Session == null) return;
        if (@event is not InputEventKey k || !k.IsPressed() || k.IsEcho()) return;

        int slot = k.Keycode switch
        {
            Key.Key1 => 1,
            Key.Key2 => 2,
            Key.Key3 => 3,
            Key.Key4 => 4,
            _ => 0
        };
        if (slot > 0)
        {
            Session.CastSlotSkillAtTarget(slot);
            Session.StepSimulationTicks(12);
            OnSessionBound(Session);
            GetViewport().SetInputAsHandled();
        }
    }

    protected override void OnSessionBound(GameSessionController session)
    {
        _worldArena.BindSession(session);
        _minimapRadar.QueueRedraw();

        var p = session.Player;
        _hpBar.MaxValue = p.MaxHealth;
        _hpBar.Value = p.Health;
        _hpLabel.Text = $"HP: {p.Health:F0} / {p.MaxHealth:F0}";

        _esBar.MaxValue = Math.Max(1, p.MaxEnergyShield);
        _esBar.Value = p.EnergyShield;

        _manaBar.MaxValue = p.MaxMana;
        _manaBar.Value = p.Mana;
        _manaLabel.Text = $"Mana: {p.Mana:F0} / {p.MaxMana:F0}";

        _xpBar.Value = session.Progression.GetNormalizedLevelProgress();
        _buildToggleBtn.Text = $"Build: {session.ActiveBuildArchetype}";

        string areaName = session.WorldMap.CurrentArea != null ? Loc.Key(session.WorldMap.CurrentArea.Name) : "Ashen Fields";
        int mods = session.WorldMap.ActiveMapModifiers.Count;
        _mapLabel.Text = $"{areaName} (Lv.{session.WorldMap.EffectiveMonsterLevel})\nMods: {mods} | Enemies: {session.ActiveMonsters.Count(m => m.Combatant.IsAlive)}";

        var boss = session.ActiveMonsters.FirstOrDefault(m => m.Template.Kind == CombatantKind.Boss);
        if (boss != null)
        {
            int phase = session.WorldMap.CurrentBossController?.CurrentPhase ?? 1;
            string imm = boss.Combatant.IsImmuneToDamage ? " [IMMUNE SHIELD]" : "";
            _bossHpBar.Visible = true;
            _bossHpBar.MaxValue = boss.Combatant.MaxHealth;
            _bossHpBar.Value = boss.Combatant.Health;
            _bossLabel.Text = $"{Loc.Key(boss.Template.Name)} — {boss.Combatant.Health:F0}/{boss.Combatant.MaxHealth:F0} HP (Phase {phase}/3){imm}";
        }
        else
        {
            _bossHpBar.Visible = false;
            _bossLabel.Text = $"{areaName} — Clear Zone (Exits Active)";
        }

        foreach (var ch in _skillSlotsRow.GetChildren()) ch.QueueFree();
        for (int i = 1; i <= RuntimeConfig.MaxSkillBarSlots; i++)
        {
            int slotIndex = i;
            var composed = session.GetComposedSlotSkill(slotIndex);
            string label = composed != null
                ? $"{slotIndex}: {Loc.Key(composed.BaseSkill.Name)}\n{composed.PreviewEstimatedDps:F0} DPS"
                : $"[{slotIndex}]\nEmpty";
            var btn = new Button { Text = label, CustomMinimumSize = new Vector2(118, 60), ClipText = true, FocusMode = FocusModeEnum.None };
            btn.Pressed += () =>
            {
                if (Session == null) return;
                Session.CastSlotSkillAtTarget(slotIndex);
                Session.StepSimulationTicks(12);
                OnSessionBound(Session);
            };
            _skillSlotsRow.AddChild(btn);
        }

        foreach (var ch in _statusRow.GetChildren()) ch.QueueFree();
        foreach (var st in session.DoTs.GetEffectsOnTarget(p.Id))
        {
            _statusRow.AddChild(new Label { Text = $"[{Loc.Key(st.Name)} {st.RemainingSeconds:F1}s]" });
        }
    }

    private void OnDrawMinimapRadar()
    {
        var rect = new Rect2(Vector2.Zero, _minimapRadar.Size);
        _minimapRadar.DrawRect(rect, UiDesignTokens.SurfaceCanvas, filled: true);
        _minimapRadar.DrawRect(rect, UiDesignTokens.BorderSubtle, filled: false, width: 1.5f);
        if (Session == null) return;

        var center = rect.Size * 0.5f;
        const float mapScale = 2.6f;

        foreach (var hz in Session.HazardSystem.Zones)
        {
            var rel = hz.Center - Session.Player.Position;
            var pt = center + new Vector2(rel.X * mapScale, rel.Y * mapScale);
            if (rect.HasPoint(pt)) _minimapRadar.DrawCircle(pt, 4f, UiDesignTokens.TelegraphDanger with { A = 0.55f });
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

        _minimapRadar.DrawCircle(center, 4.0f, UiDesignTokens.BeneficialTeal);
    }

    private static void ApplyBarColors(ProgressBar bar, Color fill)
    {
        bar.ShowPercentage = false;
        bar.AddThemeStyleboxOverride("background", new StyleBoxFlat { BgColor = UiDesignTokens.SurfaceCanvas, BorderColor = UiDesignTokens.BorderSubtle, BorderWidthBottom = 1, BorderWidthTop = 1, BorderWidthLeft = 1, BorderWidthRight = 1 });
        bar.AddThemeStyleboxOverride("fill", new StyleBoxFlat { BgColor = fill });
    }

    private Button MakeQuickBtn(string text, string target)
    {
        var b = new Button { Text = text, CustomMinimumSize = new Vector2(78, 40), ClipText = true, FocusMode = FocusModeEnum.None };
        b.Pressed += () => NavigateRequested?.Invoke(target);
        return b;
    }
}
