using Godot;
using Rpg.Core.Stats;
using Rpg.Godot.Adapters;
using Rpg.Godot.UI.Common;

namespace Rpg.Godot.UI.Screens;

public partial class CharacterSheetScreen : UiScreenBase
{
    public override string ScreenId => "CharacterSheet";
    public event Action? CloseRequested;

    private VBoxContainer _attrBox = null!;
    private VBoxContainer _offenseBox = null!;
    private VBoxContainer _defenseBox = null!;

    protected override void BuildScreenUi()
    {
        var bg = new ColorRect { Color = new Color(0.04f, 0.045f, 0.055f, 0.94f) };
        bg.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(bg);

        var body = new Control { Name = "Body" };
        body.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(body);

        var attrPanel = new PanelContainer { Name = "AttributeAllocator", Position = new Vector2(64, 104), Size = new Vector2(460, 440) };
        attrPanel.AddThemeStyleboxOverride("panel", UiDesignTokens.CreatePanelStyle(UiDesignTokens.SurfaceElevated, UiDesignTokens.BorderGold));
        body.AddChild(attrPanel);
        _attrBox = new VBoxContainer();
        _attrBox.AddThemeConstantOverride("separation", 8);
        attrPanel.AddChild(_attrBox);

        var offensePanel = new PanelContainer { Name = "OffenseStatsPanel", Position = new Vector2(548, 104), Size = new Vector2(620, 860) };
        offensePanel.AddThemeStyleboxOverride("panel", UiDesignTokens.CreatePanelStyle());
        body.AddChild(offensePanel);
        _offenseBox = new VBoxContainer();
        _offenseBox.AddThemeConstantOverride("separation", 6);
        offensePanel.AddChild(_offenseBox);

        var defensePanel = new PanelContainer { Name = "DefenseStatsPanel", Position = new Vector2(1192, 104), Size = new Vector2(664, 860) };
        defensePanel.AddThemeStyleboxOverride("panel", UiDesignTokens.CreatePanelStyle());
        body.AddChild(defensePanel);
        _defenseBox = new VBoxContainer();
        _defenseBox.AddThemeConstantOverride("separation", 6);
        defensePanel.AddChild(_defenseBox);

        var closeBtn = new Button { Text = "Close [C / ESC]", Position = new Vector2(64, 44), Size = new Vector2(160, 40) };
        closeBtn.Pressed += () => CloseRequested?.Invoke();
        AddChild(closeBtn);
    }

    protected override void OnSessionBound(GameSessionController session)
    {
        var prog = session.Progression;
        var p = session.Player;
        var d = p.Derived;

        foreach (var c in _attrBox.GetChildren()) c.QueueFree();
        AddSectionHeader(_attrBox, $"CHARACTER ATTRIBUTES — Lv.{prog.Level}");
        _attrBox.AddChild(new Label { Text = $"Unspent Attribute Points: {prog.UnspentAttributePoints}" });
        _attrBox.AddChild(new Label { Text = $"Passive Budget: {session.PassiveTree.AllocatedNodeIds.Count} / {prog.TotalPassivePointsEarned}" });
        _attrBox.AddChild(new Label { Text = $"Specialization Points: {prog.SpecializationPointsEarned}" });

        AddAttributeRow("Strength", d.Strength, () => { prog.TryAllocateAttribute("str", 1, p); OnSessionBound(session); }, prog.UnspentAttributePoints > 0);
        AddAttributeRow("Dexterity", d.Dexterity, () => { prog.TryAllocateAttribute("dex", 1, p); OnSessionBound(session); }, prog.UnspentAttributePoints > 0);
        AddAttributeRow("Intelligence", d.Intelligence, () => { prog.TryAllocateAttribute("int", 1, p); OnSessionBound(session); }, prog.UnspentAttributePoints > 0);

        foreach (var c in _offenseBox.GetChildren()) c.QueueFree();
        AddSectionHeader(_offenseBox, "OFFENSE TELEMETRY");
        var slot1 = session.GetComposedSlotSkill(1);
        _offenseBox.AddChild(new Label { Text = $"Primary Slot Skill: {slot1?.BaseSkill.Id ?? "None"} — Est. DPS: {slot1?.PreviewEstimatedDps ?? 0f:F1}" });
        _offenseBox.AddChild(new Label { Text = $"Accuracy Rating: {d.Accuracy:F1}" });
        _offenseBox.AddChild(new Label { Text = $"Critical Strike Chance: {d.CritChance:F2}%" });
        _offenseBox.AddChild(new Label { Text = $"Critical Multiplier: x{d.CritMultiplier:F2}" });
        _offenseBox.AddChild(new Label { Text = $"Attack Speed Multiplier: x{d.AttackSpeedMultiplier:F2}" });
        _offenseBox.AddChild(new Label { Text = $"Spell Speed Multiplier: x{d.SpellSpeedMultiplier:F2}" });
        _offenseBox.AddChild(new Label { Text = $"Cooldown Reduction: {d.CooldownReductionFraction * 100f:F1}%" });
        _offenseBox.AddChild(new Label { Text = $"Resource Cost Multiplier: x{d.ResourceCostMultiplier:F2}" });
        _offenseBox.AddChild(new Label { Text = $"Weapon Avg Base Damage: {session.Equipment.GetEquippedWeaponAverageDamage():F1}" });

        AddSectionHeader(_offenseBox, "RESISTANCE PENETRATIONS");
        foreach (DamageType dt in Enum.GetValues<DamageType>())
        {
            float pen = d.Penetrations.TryGetValue(dt, out var val) ? val : 0f;
            _offenseBox.AddChild(new Label { Text = $"  {dt} Penetration: {pen:F1}%" });
        }

        foreach (var c in _defenseBox.GetChildren()) c.QueueFree();
        AddSectionHeader(_defenseBox, "DEFENSE & EHP");
        _defenseBox.AddChild(new Label { Text = $"Health: {p.Health:F0} / {d.MaxHealth:F0}" });
        _defenseBox.AddChild(new Label { Text = $"Mana: {p.Mana:F0} / {d.MaxMana:F0}" });
        _defenseBox.AddChild(new Label { Text = $"Energy Shield: {p.EnergyShield:F0} / {d.MaxEnergyShield:F0}" });
        _defenseBox.AddChild(new Label { Text = $"Untyped EHP: {d.EffectiveHealthPool:F0}" });
        _defenseBox.AddChild(new Label { Text = $"Evasion Rating: {d.Evasion:F1}" });
        _defenseBox.AddChild(new Label { Text = $"Block Chance: {d.BlockChance * 100f:F1}% | Effectiveness: {d.BlockEffectiveness * 100f:F1}%" });
        _defenseBox.AddChild(new Label { Text = $"Crit Avoidance: {d.CritAvoidance:F1}%" });

        AddSectionHeader(_defenseBox, "RESISTANCES (PLAYER CLAMP [-50%, +50%])");
        foreach (DamageType dt in Enum.GetValues<DamageType>())
        {
            float res = d.Resistances.TryGetValue(dt, out var r) ? r : 0f;
            float eff = DerivedStats.ClampResistance(res, isPlayer: true);
            float ehp = d.GetEffectiveHealthAgainst(dt, CombatantKind.Player);
            _defenseBox.AddChild(new Label { Text = $"  {dt,-10}: {eff,5:F1}%  (EHP vs {dt}: {ehp:F0})" });
        }
    }

    private void AddAttributeRow(string label, int val, Action onAlloc, bool enabled)
    {
        var row = new HBoxContainer();
        row.AddChild(new Label { Text = $"{label}: {val}", CustomMinimumSize = new Vector2(260, 28) });
        var btn = new Button { Text = "+1 Point", Disabled = !enabled };
        btn.Pressed += onAlloc;
        row.AddChild(btn);
        _attrBox.AddChild(row);
    }

    private static void AddSectionHeader(VBoxContainer parent, string text)
    {
        var lbl = new Label { Text = text };
        lbl.AddThemeColorOverride("font_color", UiDesignTokens.TextAccentGold);
        parent.AddChild(lbl);
    }
}
