using Godot;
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

    protected override void BuildScreenUi()
    {
        _worldBackdrop = new PlayableWorldArena { Name = "WorldBackdrop", IsStandaloneMode = false, MouseFilter = MouseFilterEnum.Ignore };
        _worldBackdrop.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(_worldBackdrop);

        var dim = new ColorRect { Color = new Color(0.055f, 0.014f, 0.014f, 0.80f), MouseFilter = MouseFilterEnum.Ignore };
        dim.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(dim);

        var modal = new PanelContainer { Name = "CenterModal", Position = new Vector2(610, 300), Size = new Vector2(700, 420) };
        modal.AddThemeStyleboxOverride("panel", UiDesignTokens.CreateOrnatePanelStyle(UiDesignTokens.SurfaceElevated, UiDesignTokens.BorderCrimson, 24));
        AddChild(modal);

        var stack = new VBoxContainer();
        stack.AddThemeConstantOverride("separation", 18);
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
    }
}
