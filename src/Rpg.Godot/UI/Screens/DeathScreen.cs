using Godot;
using Rpg.Godot.Adapters;
using Rpg.Godot.UI.Common;

namespace Rpg.Godot.UI.Screens;

public partial class DeathScreen : UiScreenBase
{
    public override string ScreenId => "Death";
    public event Action? RespawnRequested;

    private Label _detailsLabel = null!;

    protected override void BuildScreenUi()
    {
        var dim = new ColorRect { Color = new Color(0.03f, 0.01f, 0.01f, 0.88f) };
        dim.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(dim);

        var modal = new PanelContainer { Name = "CenterModal", Position = new Vector2(610, 300), Size = new Vector2(700, 420) };
        modal.AddThemeStyleboxOverride("panel", UiDesignTokens.CreatePanelStyle(UiDesignTokens.SurfaceElevated, UiDesignTokens.TelegraphDanger, 8, 24));
        AddChild(modal);

        var stack = new VBoxContainer();
        stack.AddThemeConstantOverride("separation", 16);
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

        var respawnBtn = new Button { Text = "Respawn at Last Checkpoint", CustomMinimumSize = new Vector2(360, 52) };
        respawnBtn.Pressed += () =>
        {
            Session?.RespawnAtCheckpoint();
            RespawnRequested?.Invoke();
        };
        stack.AddChild(respawnBtn);
    }

    protected override void OnSessionBound(GameSessionController session)
    {
        _detailsLabel.Text =
            $"Fallen Character: {session.Player.Name} (Lv.{session.Progression.Level})\n" +
            $"Zone: {session.WorldMap.CurrentArea?.Id ?? "AR01"} (Lv.{session.WorldMap.EffectiveMonsterLevel})\n" +
            "Respawning restores HP/Mana/ES cleanly and resets active Boss encounters per contract.";
    }
}
