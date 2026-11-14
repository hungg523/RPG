using Godot;
using Rpg.Godot.Adapters;
using Rpg.Godot.UI.Common;

namespace Rpg.Godot.UI.Screens;

public partial class MainMenuScreen : UiScreenBase
{
    public override string ScreenId => "MainMenu";
    public event Action<string>? NavigateRequested;

    private VBoxContainer _slotsBox = null!;

    protected override void BuildScreenUi()
    {
        var bg = new ColorRect { Color = UiDesignTokens.SurfaceCanvas };
        bg.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(bg);

        var headerPanel = new PanelContainer { Name = "TitleHeader", Position = new Vector2(660, 140), Size = new Vector2(600, 110) };
        headerPanel.AddThemeStyleboxOverride("panel", UiDesignTokens.CreatePanelStyle(UiDesignTokens.SurfaceElevated, UiDesignTokens.BorderGold, 6, 16));
        AddChild(headerPanel);

        var titleStack = new VBoxContainer();
        headerPanel.AddChild(titleStack);
        var title = new Label { Text = "ASHEN REACH", HorizontalAlignment = HorizontalAlignment.Center };
        title.AddThemeFontSizeOverride("font_size", 32);
        title.AddThemeColorOverride("font_color", UiDesignTokens.TextAccentGold);
        titleStack.AddChild(title);
        var subtitle = new Label { Text = "Vertical Slice v1.11 — Classless ARPG Framework", HorizontalAlignment = HorizontalAlignment.Center };
        subtitle.AddThemeColorOverride("font_color", UiDesignTokens.TextMuted);
        titleStack.AddChild(subtitle);

        var btnCol = new VBoxContainer { Name = "ActionButtons", Position = new Vector2(760, 300), Size = new Vector2(400, 320) };
        btnCol.AddThemeConstantOverride("separation", 12);
        AddChild(btnCol);

        btnCol.AddChild(MakeNavBtn("New Expedition (AR01 Ashen Fields)", "HUD"));
        btnCol.AddChild(MakeNavBtn("Open All 10 UI Screens Gallery", "Gallery"));
        btnCol.AddChild(MakeNavBtn("Inventory & Gear [I]", "Inventory"));
        btnCol.AddChild(MakeNavBtn("Passive Skill Tree [P]", "PassiveTree"));
        btnCol.AddChild(MakeNavBtn("Settings & Keybinds", "Settings"));

        var slotsPanel = new PanelContainer { Name = "SaveSlotsPanel", Position = new Vector2(1320, 260), Size = new Vector2(520, 420) };
        slotsPanel.AddThemeStyleboxOverride("panel", UiDesignTokens.CreatePanelStyle());
        AddChild(slotsPanel);

        _slotsBox = new VBoxContainer();
        _slotsBox.AddThemeConstantOverride("separation", 8);
        slotsPanel.AddChild(_slotsBox);
    }

    protected override void OnSessionBound(GameSessionController session)
    {
        foreach (var child in _slotsBox.GetChildren()) child.QueueFree();

        var hdr = new Label { Text = "SAVE SLOTS (3 Manual + Rolling Autosave)" };
        hdr.AddThemeColorOverride("font_color", UiDesignTokens.TextAccentGold);
        _slotsBox.AddChild(hdr);

        for (int i = 1; i <= 3; i++)
        {
            _slotsBox.AddChild(new Label { Text = $"Slot {i}: save_{i}.dat — Ready ({session.Player.Name} Lv.{session.Progression.Level})" });
        }
        _slotsBox.AddChild(new Label { Text = "Autosave: save_auto.dat (Safe-Point & 5 min interval)" });
    }

    private Button MakeNavBtn(string label, string screenTarget)
    {
        var btn = new Button { Text = label, CustomMinimumSize = new Vector2(360, 46) };
        btn.Pressed += () => NavigateRequested?.Invoke(screenTarget);
        return btn;
    }
}
