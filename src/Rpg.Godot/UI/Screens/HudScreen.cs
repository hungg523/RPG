using Godot;
using Rpg.Core.Common;
using Rpg.Core.Stats;
using Rpg.Godot.Adapters;
using Rpg.Godot.UI.Common;

namespace Rpg.Godot.UI.Screens;

public partial class HudScreen : UiScreenBase
{
    public override string ScreenId => "HUD";
    public event Action<string>? NavigateRequested;

    private ProgressBar _hpBar = null!;
    private ProgressBar _esBar = null!;
    private ProgressBar _manaBar = null!;
    private ProgressBar _xpBar = null!;
    private Label _hpLabel = null!;
    private Label _manaLabel = null!;
    private Label _mapLabel = null!;
    private Label _bossLabel = null!;
    private HBoxContainer _skillSlotsRow = null!;
    private HBoxContainer _statusRow = null!;

    protected override void BuildScreenUi()
    {
        // Top-Left Minimap + Map Modifiers Panel
        var minimapPanel = new PanelContainer { Name = "MinimapPanel", Position = new Vector2(24, 24), Size = new Vector2(260, 220) };
        minimapPanel.AddThemeStyleboxOverride("panel", UiDesignTokens.CreatePanelStyle());
        AddChild(minimapPanel);
        var mapStack = new VBoxContainer();
        minimapPanel.AddChild(mapStack);
        _mapLabel = new Label { Text = "AR01: Ashen Fields" };
        _mapLabel.AddThemeColorOverride("font_color", UiDesignTokens.TextAccentGold);
        mapStack.AddChild(_mapLabel);

        // Top-Center Boss Frame
        var bossPanel = new PanelContainer { Name = "BossFrame", Position = new Vector2(660, 24), Size = new Vector2(600, 84) };
        bossPanel.AddThemeStyleboxOverride("panel", UiDesignTokens.CreatePanelStyle(UiDesignTokens.SurfaceElevated, UiDesignTokens.TelegraphDanger));
        AddChild(bossPanel);
        _bossLabel = new Label { Text = "Boss Encounter Ready — B01 The Warlord", HorizontalAlignment = HorizontalAlignment.Center };
        bossPanel.AddChild(_bossLabel);

        // Bottom-Left Health/Mana/ES Cluster
        var vitalsPanel = new PanelContainer { Name = "HealthManaCluster", Position = new Vector2(24, 900), Size = new Vector2(280, 156) };
        vitalsPanel.AddThemeStyleboxOverride("panel", UiDesignTokens.CreatePanelStyle());
        AddChild(vitalsPanel);
        var vStack = new VBoxContainer();
        vitalsPanel.AddChild(vStack);

        _hpLabel = new Label { Text = "HP: 100 / 100" };
        _hpBar = new ProgressBar { MinValue = 0, MaxValue = 100, Value = 100, CustomMinimumSize = new Vector2(240, 22) };
        _esBar = new ProgressBar { MinValue = 0, MaxValue = 100, Value = 100, CustomMinimumSize = new Vector2(240, 12) };
        _manaLabel = new Label { Text = "Mana: 50 / 50" };
        _manaBar = new ProgressBar { MinValue = 0, MaxValue = 100, Value = 50, CustomMinimumSize = new Vector2(240, 18) };
        vStack.AddChild(_hpLabel);
        vStack.AddChild(_hpBar);
        vStack.AddChild(_esBar);
        vStack.AddChild(_manaLabel);
        vStack.AddChild(_manaBar);

        // Active Status Bar
        _statusRow = new HBoxContainer { Name = "StatusTrack", Position = new Vector2(320, 900), Size = new Vector2(420, 44) };
        _statusRow.AddThemeConstantOverride("separation", 6);
        AddChild(_statusRow);

        // Bottom-Center 8-Slot Skill Bar + XP Strip
        var skillPanel = new PanelContainer { Name = "SkillBar", Position = new Vector2(560, 956), Size = new Vector2(800, 100) };
        skillPanel.AddThemeStyleboxOverride("panel", UiDesignTokens.CreatePanelStyle(UiDesignTokens.SurfaceElevated, UiDesignTokens.BorderGold));
        AddChild(skillPanel);
        var sbStack = new VBoxContainer();
        skillPanel.AddChild(sbStack);
        _skillSlotsRow = new HBoxContainer();
        _skillSlotsRow.AddThemeConstantOverride("separation", 8);
        sbStack.AddChild(_skillSlotsRow);
        _xpBar = new ProgressBar { MinValue = 0, MaxValue = 1, Value = 0.25, CustomMinimumSize = new Vector2(760, 10) };
        sbStack.AddChild(_xpBar);

        // Bottom-Right Quick Navigation
        var quickPanel = new HBoxContainer { Name = "QuickMenuBar", Position = new Vector2(1420, 996), Size = new Vector2(476, 52) };
        quickPanel.AddThemeConstantOverride("separation", 6);
        AddChild(quickPanel);
        quickPanel.AddChild(MakeQuickBtn("Inv [I]", "Inventory"));
        quickPanel.AddChild(MakeQuickBtn("Tree [P]", "PassiveTree"));
        quickPanel.AddChild(MakeQuickBtn("Skills [K]", "Skills"));
        quickPanel.AddChild(MakeQuickBtn("Stats [C]", "CharacterSheet"));
        quickPanel.AddChild(MakeQuickBtn("Map [M]", "Map"));
        quickPanel.AddChild(MakeQuickBtn("Ach [U]", "Achievements"));
    }

    protected override void OnSessionBound(GameSessionController session)
    {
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

        string areaName = session.WorldMap.CurrentArea != null ? Loc.Key(session.WorldMap.CurrentArea.Name) : "Ashen Fields";
        int mods = session.WorldMap.ActiveMapModifiers.Count;
        _mapLabel.Text = $"{areaName} (Lv.{session.WorldMap.EffectiveMonsterLevel})\nMap Mods: {mods} | Respawns: {session.ActiveMonsters.Count(m => m.Combatant.IsAlive)}";

        var boss = session.ActiveMonsters.FirstOrDefault(m => m.Template.Kind == CombatantKind.Boss);
        if (boss != null)
        {
            int phase = session.WorldMap.CurrentBossController?.CurrentPhase ?? 1;
            string imm = boss.Combatant.IsImmuneToDamage ? " [IMMUNE]" : "";
            _bossLabel.Text = $"{Loc.Key(boss.Template.Name)} — {boss.Combatant.Health:F0}/{boss.Combatant.MaxHealth:F0} HP (Phase {phase}){imm}";
        }
        else
        {
            _bossLabel.Text = "No Boss Active in Current Zone";
        }

        foreach (var ch in _skillSlotsRow.GetChildren()) ch.QueueFree();
        for (int i = 1; i <= RuntimeConfig.MaxSkillBarSlots; i++)
        {
            var composed = session.GetComposedSlotSkill(i);
            string label = composed != null
                ? $"[{i}]\n{Loc.Key(composed.BaseSkill.Name)}\n{composed.PreviewEstimatedDps:F0} DPS"
                : $"[{i}]\nEmpty";
            _skillSlotsRow.AddChild(new Button { Text = label, CustomMinimumSize = new Vector2(88, 66) });
        }

        foreach (var ch in _statusRow.GetChildren()) ch.QueueFree();
        foreach (var st in session.DoTs.GetEffectsOnTarget(p.Id))
        {
            _statusRow.AddChild(new Label { Text = $"[{Loc.Key(st.Name)} {st.RemainingSeconds:F1}s]" });
        }
    }

    private Button MakeQuickBtn(string text, string target)
    {
        var b = new Button { Text = text, CustomMinimumSize = new Vector2(72, 40) };
        b.Pressed += () => NavigateRequested?.Invoke(target);
        return b;
    }
}
