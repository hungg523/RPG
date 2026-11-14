using Godot;
using Rpg.Godot.Adapters;
using Rpg.Godot.UI.Common;
using Rpg.Godot.World;

namespace Rpg.Godot.UI.Screens;

public partial class MainMenuScreen : UiScreenBase
{
    public override string ScreenId => "MainMenu";
    public event Action<string>? NavigateRequested;

    private PlayableWorldArena _worldBackdrop = null!;
    private VBoxContainer _slotsBox = null!;

    protected override void BuildScreenUi()
    {
        _worldBackdrop = new PlayableWorldArena { Name = "WorldBackdrop", IsStandaloneMode = false, MouseFilter = MouseFilterEnum.Ignore };
        _worldBackdrop.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(_worldBackdrop);

        var bg = new ColorRect { Color = new Color(0.035f, 0.028f, 0.024f, 0.72f), MouseFilter = MouseFilterEnum.Ignore };
        bg.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(bg);

        var headerPanel = new PanelContainer { Name = "TitleHeader", Position = new Vector2(640, 110), Size = new Vector2(640, 128) };
        headerPanel.AddThemeStyleboxOverride("panel", UiDesignTokens.CreateOrnatePanelStyle(UiDesignTokens.SurfaceElevated, UiDesignTokens.BorderGold, 16));
        AddChild(headerPanel);

        var titleStack = new VBoxContainer();
        titleStack.AddThemeConstantOverride("separation", 6);
        headerPanel.AddChild(titleStack);
        var title = new Label { Text = "ASHEN REACH", HorizontalAlignment = HorizontalAlignment.Center };
        title.AddThemeFontSizeOverride("font_size", 32);
        title.AddThemeColorOverride("font_color", UiDesignTokens.TextAccentGold);
        titleStack.AddChild(title);
        var subtitle = new Label { Text = "Dark-Fantasy ARPG Framework · Ashwalker Chronicles", HorizontalAlignment = HorizontalAlignment.Center };
        subtitle.AddThemeColorOverride("font_color", UiDesignTokens.TextMuted);
        titleStack.AddChild(subtitle);

        var btnCol = new VBoxContainer { Name = "ActionButtons", Position = new Vector2(740, 272), Size = new Vector2(440, 340) };
        btnCol.AddThemeConstantOverride("separation", 12);
        AddChild(btnCol);

        btnCol.AddChild(MakeNavBtn("Enter The Reach (Live Arena HUD)", "HUD", true));
        btnCol.AddChild(MakeNavBtn("Paper-Doll Inventory & Stash [I]", "Inventory", false));
        btnCol.AddChild(MakeNavBtn("Devotion Constellation Tree [P]", "PassiveTree", false));
        btnCol.AddChild(MakeNavBtn("Character & Offense Split Dock [C]", "CharacterSheet", false));
        btnCol.AddChild(MakeNavBtn("Settings & Scaling Options", "Settings", false));

        var slotsPanel = new PanelContainer { Name = "SaveSlotsPanel", Position = new Vector2(1320, 240), Size = new Vector2(540, 460) };
        slotsPanel.AddThemeStyleboxOverride("panel", UiDesignTokens.CreateOrnatePanelStyle(UiDesignTokens.SurfacePanel, UiDesignTokens.BorderGold, 14));
        AddChild(slotsPanel);

        _slotsBox = new VBoxContainer();
        _slotsBox.AddThemeConstantOverride("separation", 10);
        slotsPanel.AddChild(_slotsBox);
    }

    protected override void OnSessionBound(GameSessionController session)
    {
        _worldBackdrop.BindSession(session);
        foreach (var child in _slotsBox.GetChildren()) child.QueueFree();

        var hdr = new Label { Text = "ASHWALKER ARCHIVES (3 MANUAL + AUTOSAVE)" };
        hdr.AddThemeColorOverride("font_color", UiDesignTokens.TextAccentGold);
        _slotsBox.AddChild(hdr);

        for (int i = 1; i <= 3; i++)
        {
            var slotCard = new PanelContainer();
            slotCard.AddThemeStyleboxOverride("panel", UiDesignTokens.CreatePanelStyle(UiDesignTokens.SurfaceElevated, UiDesignTokens.BorderSubtle, 2, 8));
            slotCard.AddChild(new Label
            {
                Text = $"Slot {i}: save_{i}.dat — {session.Player.Name} (Lv.{session.Progression.Level} {session.ActiveBuildArchetype})",
                ClipText = true
            });
            _slotsBox.AddChild(slotCard);
        }
        var autoLbl = new Label { Text = "Autosave: save_auto.dat (Riftgate Safe-Point & 5 min interval)", AutowrapMode = TextServer.AutowrapMode.Word };
        autoLbl.AddThemeColorOverride("font_color", UiDesignTokens.TextMuted);
        _slotsBox.AddChild(autoLbl);
    }

    private Button MakeNavBtn(string label, string screenTarget, bool primary)
    {
        var btn = new Button { Text = label, CustomMinimumSize = new Vector2(400, 52), FocusMode = FocusModeEnum.None };
        UiDesignTokens.ApplyBeveledButtonTheme(btn, primary ? UiDesignTokens.TextAccentGold : UiDesignTokens.BorderGold, primary ? UiDesignTokens.SurfaceHeader : UiDesignTokens.SurfacePanel);
        btn.Pressed += () => NavigateRequested?.Invoke(screenTarget);
        return btn;
    }
}
