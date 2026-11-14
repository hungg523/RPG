using Godot;
using Rpg.Core.Stats;
using Rpg.Godot.Adapters;
using Rpg.Godot.UI.Common;
using Rpg.Godot.World;

namespace Rpg.Godot.UI.Screens;

public partial class CharacterSheetScreen : UiScreenBase
{
    public override string ScreenId => "CharacterSheet";
    public event Action? CloseRequested;

    private PlayableWorldArena _worldBackdrop = null!;
    private VBoxContainer _attrBox = null!;
    private VBoxContainer _offenseBox = null!;
    private VBoxContainer _defenseBox = null!;

    protected override void BuildScreenUi()
    {
        // Split-Screen Dock: Center Corridor (`X=620..1240`) shows live Hero & Arena
        _worldBackdrop = new PlayableWorldArena { Name = "WorldBackdrop", IsStandaloneMode = false, MouseFilter = MouseFilterEnum.Ignore };
        _worldBackdrop.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(_worldBackdrop);

        var leftScrim = new ColorRect
        {
            Name = "LeftDockScrim",
            Position = Vector2.Zero,
            Size = new Vector2(628, 1080),
            Color = new Color(0.035f, 0.028f, 0.024f, 0.80f),
            MouseFilter = MouseFilterEnum.Ignore
        };
        AddChild(leftScrim);

        var rightScrim = new ColorRect
        {
            Name = "RightDockScrim",
            Position = new Vector2(1236, 0),
            Size = new Vector2(684, 1080),
            Color = new Color(0.035f, 0.028f, 0.024f, 0.80f),
            MouseFilter = MouseFilterEnum.Ignore
        };
        AddChild(rightScrim);

        // Top-Left Close Button
        var closeBtn = new Button { Text = "Close [C / ESC]", Position = new Vector2(36, 28), Size = new Vector2(160, 42), FocusMode = FocusModeEnum.None };
        UiDesignTokens.ApplyBeveledButtonTheme(closeBtn, UiDesignTokens.BorderGold);
        closeBtn.Pressed += () => CloseRequested?.Invoke();
        AddChild(closeBtn);

        // Left Dock Top: Physique / Cunning / Spirit Allocator (`X=36..616, Y=84..380`)
        var attrPanel = new PanelContainer { Name = "AttributeAllocator", Position = new Vector2(36, 84), Size = new Vector2(580, 296) };
        attrPanel.AddThemeStyleboxOverride("panel", UiDesignTokens.CreateOrnatePanelStyle(UiDesignTokens.SurfaceElevated, UiDesignTokens.BorderGold, 10));
        AddChild(attrPanel);
        _attrBox = new VBoxContainer();
        _attrBox.AddThemeConstantOverride("separation", 6);
        attrPanel.AddChild(_attrBox);

        // Left Dock Bottom: Tab I / II Offense, OA & 6-Channel Penetration (`X=36..616, Y=392..980`)
        var offensePanel = new PanelContainer { Name = "OffenseStatsPanel", Position = new Vector2(36, 392), Size = new Vector2(580, 588) };
        offensePanel.AddThemeStyleboxOverride("panel", UiDesignTokens.CreateOrnatePanelStyle(UiDesignTokens.SurfacePanel, UiDesignTokens.BorderSubtle, 10));
        AddChild(offensePanel);
        _offenseBox = new VBoxContainer();
        _offenseBox.AddThemeConstantOverride("separation", 5);
        offensePanel.AddChild(_offenseBox);

        // Right Dock: Tab III Defense, 6 Resistance Progress Bars [-50..+50] & Last Epoch EHP Matrix (`X=1248..1884, Y=84..980`)
        var defensePanel = new PanelContainer { Name = "DefenseStatsPanel", Position = new Vector2(1248, 84), Size = new Vector2(636, 896) };
        defensePanel.AddThemeStyleboxOverride("panel", UiDesignTokens.CreateOrnatePanelStyle(UiDesignTokens.SurfacePanel, UiDesignTokens.BorderGold, 10));
        AddChild(defensePanel);
        _defenseBox = new VBoxContainer();
        _defenseBox.AddThemeConstantOverride("separation", 6);
        defensePanel.AddChild(_defenseBox);
    }

    protected override void OnSessionBound(GameSessionController session)
    {
        _worldBackdrop.BindSession(session);
        var prog = session.Progression;
        var p = session.Player;
        var d = p.Derived;

        // Left Top: Attributes
        foreach (var c in _attrBox.GetChildren()) c.QueueFree();
        AddSectionHeader(_attrBox, $"{p.Name.ToUpperInvariant()} — Lv.{prog.Level} {session.ActiveBuildArchetype}");
        _attrBox.AddChild(new Label
        {
            Text = $"Points — Attr: {prog.UnspentAttributePoints} | Devotion: {session.PassiveTree.AllocatedNodeIds.Count}/{prog.TotalPassivePointsEarned} | Spec: {prog.SpecializationPointsEarned}",
            ClipText = true
        });

        AddAttributeRow("Physique (STR)", d.Strength, "+HP / Block", UiDesignTokens.ResourceHealth, () => { prog.TryAllocateAttribute("str", 1, p); OnSessionBound(session); }, prog.UnspentAttributePoints > 0);
        AddAttributeRow("Cunning (DEX)", d.Dexterity, "+OA / Evasion", UiDesignTokens.BeneficialTeal, () => { prog.TryAllocateAttribute("dex", 1, p); OnSessionBound(session); }, prog.UnspentAttributePoints > 0);
        AddAttributeRow("Spirit (INT)", d.Intelligence, "+Mana / ES / Elem", UiDesignTokens.ResourceMana, () => { prog.TryAllocateAttribute("int", 1, p); OnSessionBound(session); }, prog.UnspentAttributePoints > 0);

        // Left Bottom: Offense & Penetrations
        foreach (var c in _offenseBox.GetChildren()) c.QueueFree();
        AddSectionHeader(_offenseBox, "TAB I / II — OFFENSE & COMBAT TELEMETRY");
        var slot1 = session.GetComposedSlotSkill(1);
        var dpsHdr = new Label { Text = $"Primary Slot [1]: {slot1?.BaseSkill.Id ?? "None"}  —  {slot1?.PreviewEstimatedDps ?? 0f:F1} DPS", ClipText = true };
        dpsHdr.AddThemeColorOverride("font_color", UiDesignTokens.TextAccentGold);
        _offenseBox.AddChild(dpsHdr);
        _offenseBox.AddChild(new Label { Text = $"Offensive Ability (Acc): {d.Accuracy:F1}   |   Weapon Avg: {session.Equipment.GetEquippedWeaponAverageDamage():F1}", ClipText = true });
        _offenseBox.AddChild(new Label { Text = $"Critical Chance: {d.CritChance:F2}%   |   Crit Multiplier: x{d.CritMultiplier:F2}", ClipText = true });
        _offenseBox.AddChild(new Label { Text = $"Attack Speed: x{d.AttackSpeedMultiplier:F2}   |   Cast Speed: x{d.SpellSpeedMultiplier:F2}", ClipText = true });
        _offenseBox.AddChild(new Label { Text = $"Cooldown Reduction: {d.CooldownReductionFraction * 100f:F1}%   |   Resource Cost Mult: x{d.ResourceCostMultiplier:F2}", ClipText = true });

        AddSectionHeader(_offenseBox, "6-CHANNEL PENETRATIONS & AFFINITIES");
        foreach (DamageType dt in Enum.GetValues<DamageType>())
        {
            float pen = d.Penetrations.TryGetValue(dt, out var val) ? val : 0f;
            var row = new HBoxContainer();
            row.AddThemeConstantOverride("separation", 8);
            var lbl = new Label { Text = $"{dt,-10} Pen: {pen:F1}%", CustomMinimumSize = new Vector2(240, 24), ClipText = true };
            lbl.AddThemeColorOverride("font_color", UiDesignTokens.GetDamageTypeColor(dt));
            row.AddChild(lbl);

            var bar = new ProgressBar { MinValue = 0, MaxValue = 50, Value = Math.Clamp(pen, 0f, 50f), CustomMinimumSize = new Vector2(290, 18) };
            UiDesignTokens.ApplyResourceBarStyle(bar, UiDesignTokens.GetDamageTypeColor(dt));
            row.AddChild(bar);
            _offenseBox.AddChild(row);
        }

        // Right Dock: Defense & 6 Resistances + Equipped Gear Link
        foreach (var c in _defenseBox.GetChildren()) c.QueueFree();
        AddSectionHeader(_defenseBox, "TAB III — DEFENSE, WARD & LAST EPOCH EHP");
        _defenseBox.AddChild(new Label { Text = $"Health: {p.Health:F0} / {d.MaxHealth:F0}   |   Energy Shield: {p.EnergyShield:F0} / {d.MaxEnergyShield:F0}", ClipText = true });
        _defenseBox.AddChild(new Label { Text = $"Mana Pool: {p.Mana:F0} / {d.MaxMana:F0}   |   Untyped EHP: {d.EffectiveHealthPool:F0}", ClipText = true });
        _defenseBox.AddChild(new Label { Text = $"Evasion: {d.Evasion:F1}   |   Block: {d.BlockChance * 100f:F1}% (Eff {d.BlockEffectiveness * 100f:F0}%)", ClipText = true });
        _defenseBox.AddChild(new Label { Text = $"Crit Avoidance: {d.CritAvoidance:F1}%", ClipText = true });

        AddSectionHeader(_defenseBox, "RESISTANCE MATRIX (CLAMP [-50% .. +50%])");
        foreach (DamageType dt in Enum.GetValues<DamageType>())
        {
            float res = d.Resistances.TryGetValue(dt, out var r) ? r : 0f;
            float eff = DerivedStats.ClampResistance(res, isPlayer: true);
            float ehp = d.GetEffectiveHealthAgainst(dt, CombatantKind.Player);
            Color dtCol = UiDesignTokens.GetDamageTypeColor(dt);

            var row = new HBoxContainer();
            row.AddThemeConstantOverride("separation", 8);
            var nLbl = new Label { Text = $"{dt,-9} {eff,5:F1}%", CustomMinimumSize = new Vector2(180, 26), ClipText = true };
            nLbl.AddThemeColorOverride("font_color", dtCol);
            row.AddChild(nLbl);

            var resBar = new ProgressBar { MinValue = -50, MaxValue = 50, Value = eff, CustomMinimumSize = new Vector2(210, 20) };
            UiDesignTokens.ApplyResourceBarStyle(resBar, eff >= 0f ? dtCol : UiDesignTokens.TelegraphDanger);
            row.AddChild(resBar);

            var ehpLbl = new Label { Text = $"EHP: {ehp:F0}", CustomMinimumSize = new Vector2(170, 26), ClipText = true };
            ehpLbl.AddThemeColorOverride("font_color", UiDesignTokens.TextMuted);
            row.AddChild(ehpLbl);
            _defenseBox.AddChild(row);
        }

        AddSectionHeader(_defenseBox, $"EQUIPPED LOADOUT SUMMARY ({session.Equipment.EquippedItems.Count}/10 SLOTS)");
        foreach (var kv in session.Equipment.EquippedItems.Take(5))
        {
            var gLbl = new Label { Text = $"• {kv.Key}: {kv.Value.DisplayName} [{kv.Value.Rarity}]", ClipText = true };
            gLbl.AddThemeColorOverride("font_color", UiDesignTokens.GetRarityColor(kv.Value.Rarity));
            _defenseBox.AddChild(gLbl);
        }
    }

    private void AddAttributeRow(string label, int val, string bonusHint, Color accent, Action onAlloc, bool enabled)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 8);
        var nameLbl = new Label { Text = $"{label}: {val}", CustomMinimumSize = new Vector2(220, 32), ClipText = true };
        nameLbl.AddThemeColorOverride("font_color", accent.Lightened(0.30f));
        row.AddChild(nameLbl);

        var hintLbl = new Label { Text = bonusHint, CustomMinimumSize = new Vector2(200, 32), ClipText = true };
        hintLbl.AddThemeColorOverride("font_color", UiDesignTokens.TextMuted);
        row.AddChild(hintLbl);

        var btn = new Button { Text = "+1", CustomMinimumSize = new Vector2(90, 32), Disabled = !enabled, FocusMode = FocusModeEnum.None };
        UiDesignTokens.ApplyBeveledButtonTheme(btn, accent);
        btn.Pressed += onAlloc;
        row.AddChild(btn);
        _attrBox.AddChild(row);
    }

    private static void AddSectionHeader(VBoxContainer parent, string text)
    {
        var hdr = new PanelContainer();
        hdr.AddThemeStyleboxOverride("panel", UiDesignTokens.CreatePanelStyle(UiDesignTokens.SurfaceHeader, UiDesignTokens.BorderSubtle, 2, 5));
        var lbl = new Label { Text = text, ClipText = true };
        lbl.AddThemeColorOverride("font_color", UiDesignTokens.TextAccentGold);
        hdr.AddChild(lbl);
        parent.AddChild(hdr);
    }
}
