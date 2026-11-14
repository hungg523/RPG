using Godot;
using Rpg.Core.Common;
using Rpg.Core.World;
using Rpg.Godot.Adapters;
using Rpg.Godot.UI.Common;

namespace Rpg.Godot.UI.Screens;

public partial class AchievementScreen : UiScreenBase
{
    public override string ScreenId => "Achievements";
    public event Action? CloseRequested;

    private HBoxContainer _tabsRow = null!;
    private VBoxContainer _cardsBox = null!;
    private VBoxContainer _sidebarBox = null!;
    private AchievementCategory? _filterCategory;

    protected override void BuildScreenUi()
    {
        var bg = new ColorRect { Color = new Color(0.04f, 0.045f, 0.055f, 0.94f) };
        bg.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(bg);

        var header = new Control { Name = "Header" };
        header.SetAnchorsPreset(LayoutPreset.TopWide);
        AddChild(header);

        _tabsRow = new HBoxContainer { Name = "CategoryTabs", Position = new Vector2(48, 96), Size = new Vector2(1280, 48) };
        _tabsRow.AddThemeConstantOverride("separation", 8);
        header.AddChild(_tabsRow);

        var body = new Control { Name = "Body" };
        body.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(body);

        var gridScroll = new ScrollContainer { Name = "AchievementGrid", Position = new Vector2(48, 164), Size = new Vector2(1280, 820) };
        body.AddChild(gridScroll);
        _cardsBox = new VBoxContainer { CustomMinimumSize = new Vector2(1240, 0) };
        _cardsBox.AddThemeConstantOverride("separation", 8);
        gridScroll.AddChild(_cardsBox);

        var sidePanel = new PanelContainer { Name = "SummarySidebar", Position = new Vector2(1356, 164), Size = new Vector2(516, 820) };
        sidePanel.AddThemeStyleboxOverride("panel", UiDesignTokens.CreatePanelStyle());
        body.AddChild(sidePanel);
        _sidebarBox = new VBoxContainer();
        sidePanel.AddChild(_sidebarBox);

        var closeBtn = new Button { Text = "Close [U / ESC]", Position = new Vector2(48, 40), Size = new Vector2(160, 40) };
        closeBtn.Pressed += () => CloseRequested?.Invoke();
        AddChild(closeBtn);
    }

    protected override void OnSessionBound(GameSessionController session)
    {
        foreach (var c in _tabsRow.GetChildren()) c.QueueFree();
        var allBtn = new Button { Text = "All (ACH001-ACH012)" };
        allBtn.Pressed += () => { _filterCategory = null; OnSessionBound(session); };
        _tabsRow.AddChild(allBtn);

        foreach (AchievementCategory cat in Enum.GetValues<AchievementCategory>())
        {
            var catBtn = new Button { Text = cat.ToString() };
            catBtn.Pressed += () => { _filterCategory = cat; OnSessionBound(session); };
            _tabsRow.AddChild(catBtn);
        }

        foreach (var c in _cardsBox.GetChildren()) c.QueueFree();
        var list = session.Catalog.Achievements.Values
            .Where(a => _filterCategory == null || a.Category == _filterCategory.Value)
            .OrderBy(a => a.Id, StringComparer.Ordinal);

        foreach (var ach in list)
        {
            bool unlocked = session.Achievements.UnlockedIds.Contains(ach.Id);
            bool maskHidden = ach.Hidden && !unlocked;

            var card = new PanelContainer();
            card.AddThemeStyleboxOverride("panel", UiDesignTokens.CreatePanelStyle(
                unlocked ? UiDesignTokens.SurfaceElevated : UiDesignTokens.SurfacePanel,
                unlocked ? UiDesignTokens.BorderGold : UiDesignTokens.BorderSubtle));

            var stack = new VBoxContainer();
            card.AddChild(stack);

            string title = maskHidden ? $"{ach.Id}: ??? [Hidden Secret]" : $"{ach.Id}: {Loc.Key(ach.NameKey)} [{ach.Category}]";
            string desc = maskHidden ? "Requirements concealed until unlocked." : Loc.Key(ach.DescriptionKey);
            var titleLbl = new Label { Text = $"{title} — {(unlocked ? "UNLOCKED" : "IN PROGRESS")}" };
            titleLbl.AddThemeColorOverride("font_color", unlocked ? UiDesignTokens.TextAccentGold : UiDesignTokens.TextPrimary);
            stack.AddChild(titleLbl);
            stack.AddChild(new Label { Text = desc, AutowrapMode = TextServer.AutowrapMode.Word });

            _cardsBox.AddChild(card);
        }

        foreach (var c in _sidebarBox.GetChildren()) c.QueueFree();
        var hdr = new Label { Text = $"COMPLETION: {session.Achievements.UnlockedIds.Count} / {session.Catalog.Achievements.Count}" };
        hdr.AddThemeColorOverride("font_color", UiDesignTokens.TextAccentGold);
        _sidebarBox.AddChild(hdr);
        _sidebarBox.AddChild(new Label { Text = $"Killed Bosses: {string.Join(", ", session.WorldMap.KilledBossIds)}" });
        _sidebarBox.AddChild(new Label { Text = "Bestiary & Boss Codex Ready (AR01-AR03)." });
    }
}
