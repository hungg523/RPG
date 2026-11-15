using Godot;
using Rpg.Core.Common;
using Rpg.Core.Stats;
using Rpg.Godot.Adapters;
using Rpg.Godot.UI.Common;
using Rpg.Godot.World;

namespace Rpg.Godot.UI.Screens;

public partial class DeathScreen : UiScreenBase
{
    public override string ScreenId => "Death";
    public event Action? RespawnRequested;

    private PlayableWorldArena _worldBackdrop = null!;
    private Label _detailsLabel = null!;
    private Label _recapLabel = null!;

    protected override void BuildScreenUi()
    {
        _worldBackdrop = new PlayableWorldArena { Name = "WorldBackdrop", IsStandaloneMode = false, MouseFilter = MouseFilterEnum.Ignore };
        _worldBackdrop.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(_worldBackdrop);

        var dim = new ColorRect { Color = new Color(0.055f, 0.014f, 0.014f, 0.80f), MouseFilter = MouseFilterEnum.Ignore };
        dim.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(dim);

        var modal = new PanelContainer { Name = "CenterModal", Position = new Vector2(580, 250), Size = new Vector2(760, 520) };
        modal.AddThemeStyleboxOverride("panel", UiDesignTokens.CreateOrnatePanelStyle(UiDesignTokens.SurfaceElevated, UiDesignTokens.BorderCrimson, 24));
        AddChild(modal);

        var stack = new VBoxContainer();
        stack.AddThemeConstantOverride("separation", 14);
        modal.AddChild(stack);

        var title = new Label { Text = "YOU HAVE FALLEN IN THE ASHEN REACH", HorizontalAlignment = HorizontalAlignment.Center };
        title.AddThemeFontSizeOverride("font_size", 26);
        title.AddThemeColorOverride("font_color", UiDesignTokens.TelegraphDanger);
        stack.AddChild(title);

        _detailsLabel = new Label
        {
            Text = "Area: AR01\nReturning to last checkpoint restores resources and resets unfinished boss encounters (T-ACT6).",
            HorizontalAlignment = HorizontalAlignment.Center,
            AutowrapMode = TextServer.AutowrapMode.Word
        };
        stack.AddChild(_detailsLabel);

        var recapPanel = new PanelContainer { Name = "DeathRecapPanel" };
        recapPanel.AddThemeStyleboxOverride("panel", UiDesignTokens.CreatePanelStyle(UiDesignTokens.SurfaceCanvas, UiDesignTokens.BorderGold, 2, 12));
        stack.AddChild(recapPanel);
        var recapStack = new VBoxContainer();
        recapStack.AddThemeConstantOverride("separation", 6);
        recapPanel.AddChild(recapStack);
        var recapHdr = new Label { Text = "POST-MORTEM TELEMETRY & TACTICAL RECAP" };
        recapHdr.AddThemeColorOverride("font_color", UiDesignTokens.TextAccentGold);
        recapStack.AddChild(recapHdr);
        _recapLabel = new Label { Text = "Analyzing defensive telemetry...", AutowrapMode = TextServer.AutowrapMode.Word };
        _recapLabel.AddThemeColorOverride("font_color", UiDesignTokens.TextPrimary);
        recapStack.AddChild(_recapLabel);

        var respawnBtn = new Button { Text = "Resurrect at Last Riftgate Checkpoint", CustomMinimumSize = new Vector2(400, 56), FocusMode = FocusModeEnum.None };
        UiDesignTokens.ApplyBeveledButtonTheme(respawnBtn, UiDesignTokens.BorderGold, UiDesignTokens.SurfaceHeader, UiDesignTokens.TextAccentGold);
        respawnBtn.Pressed += () =>
        {
            Session?.RespawnAtCheckpoint();
            RespawnRequested?.Invoke();
        };
        stack.AddChild(respawnBtn);
    }

    protected override void OnSessionBound(GameSessionController session)
    {
        _worldBackdrop.BindSession(session);
        _detailsLabel.Text =
            $"Fallen Ashwalker: {session.Player.Name} (Lv.{session.Progression.Level} {session.ActiveBuildArchetype})\n" +
            $"Sector: {session.WorldMap.CurrentArea?.Id ?? "AR01"} (Monster Lv.{session.WorldMap.EffectiveMonsterLevel})\n" +
            "Riftgate resurrection restores full Life, Mana & Energy Shield and resets active Guardian encounters per contract.";

        var threat = session.ActiveMonsters.FirstOrDefault(m => m.Combatant.IsAlive && m.Template.Kind == CombatantKind.Boss)
            ?? session.ActiveMonsters.FirstOrDefault(m => m.Combatant.IsAlive);
        string threatName = threat != null ? Loc.Key(threat.Template.Name) : "Environmental Hazard / DoT";
        var res = session.Player.Derived.Resistances;
        DamageType[] channels = [DamageType.Physical, DamageType.Fire, DamageType.Cold, DamageType.Lightning, DamageType.Acid, DamageType.Chaos];
        var lowest = channels.OrderBy(dt => res.TryGetValue(dt, out float val) ? val : 0f).First();
        float lowestVal = res.TryGetValue(lowest, out float lv) ? lv : 0f;
        float ehpLowest = session.Player.Derived.GetEffectiveHealthAgainst(lowest);
        _recapLabel.Text =
            $"• Primary Sector Threat: {threatName} (Lv.{session.WorldMap.EffectiveMonsterLevel}, {session.WorldMap.ActiveMapModifiers.Count} Map Affixes)\n" +
            $"• Weakest Channel: {lowest} ({lowestVal:F0}% Res, EHP {ehpLowest:F0}) · Evasion {session.Player.Derived.Evasion:F0} · Max ES {session.Player.MaxEnergyShield:F0}\n" +
            "• Tactical Advisory: Trigger Utility Flasks [F1–F5] to cleanse DoT/Ailments and sidestep crimson Boss Phase 2/3 ground telegraphs.";
    }
}
