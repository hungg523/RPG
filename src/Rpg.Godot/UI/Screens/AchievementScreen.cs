using Godot;
using Rpg.Core.Common;
using Rpg.Core.Stats;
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
        var bg = new ColorRect { Color = UiDesignTokens.SurfaceCanvas };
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
        sidePanel.AddThemeStyleboxOverride("panel", UiDesignTokens.CreateOrnatePanelStyle(UiDesignTokens.SurfacePanel, UiDesignTokens.BorderGold, 12));
        body.AddChild(sidePanel);
        _sidebarBox = new VBoxContainer();
        _sidebarBox.AddThemeConstantOverride("separation", 10);
        sidePanel.AddChild(_sidebarBox);

        var closeBtn = new Button { Text = "Close [U / ESC]", Position = new Vector2(48, 40), Size = new Vector2(160, 42), FocusMode = FocusModeEnum.None };
        UiDesignTokens.ApplyBeveledButtonTheme(closeBtn, UiDesignTokens.BorderGold);
        closeBtn.Pressed += () => CloseRequested?.Invoke();
        AddChild(closeBtn);
    }

    protected override void OnSessionBound(GameSessionController session)
    {
        foreach (var c in _tabsRow.GetChildren()) c.QueueFree();
        var allBtn = new Button { Text = "All (ACH001-ACH012)", FocusMode = FocusModeEnum.None };
        UiDesignTokens.ApplyBeveledButtonTheme(allBtn, _filterCategory == null ? UiDesignTokens.TextAccentGold : UiDesignTokens.BorderSubtle);
        allBtn.Pressed += () => { _filterCategory = null; OnSessionBound(session); };
        _tabsRow.AddChild(allBtn);

        foreach (AchievementCategory cat in Enum.GetValues<AchievementCategory>())
        {
            var catBtn = new Button { Text = cat.ToString(), FocusMode = FocusModeEnum.None };
            UiDesignTokens.ApplyBeveledButtonTheme(catBtn, _filterCategory == cat ? UiDesignTokens.TextAccentGold : UiDesignTokens.BorderSubtle);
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
            card.AddThemeStyleboxOverride("panel", UiDesignTokens.CreateOrnatePanelStyle(
                unlocked ? UiDesignTokens.SurfaceElevated : UiDesignTokens.SurfacePanel,
                unlocked ? UiDesignTokens.BorderGold : UiDesignTokens.BorderSubtle,
                10));

            var stack = new VBoxContainer();
            stack.AddThemeConstantOverride("separation", 4);
            card.AddChild(stack);

            string title = maskHidden ? $"{ach.Id}: ??? [Hidden Seal]" : $"{ach.Id}: {Loc.Key(ach.NameKey)} [{ach.Category}]";
            string desc = maskHidden ? "Requirements concealed until unlocked." : Loc.Key(ach.DescriptionKey);
            var titleLbl = new Label { Text = $"{title} — {(unlocked ? "UNLOCKED" : "IN PROGRESS")}" };
            titleLbl.AddThemeColorOverride("font_color", unlocked ? UiDesignTokens.TextAccentGold : UiDesignTokens.TextPrimary);
            stack.AddChild(titleLbl);
            var descLbl = new Label { Text = desc, AutowrapMode = TextServer.AutowrapMode.Word };
            descLbl.AddThemeColorOverride("font_color", unlocked ? UiDesignTokens.TextPrimary : UiDesignTokens.TextMuted);
            stack.AddChild(descLbl);

            var achBar = new ProgressBar
            {
                MinValue = 0,
                MaxValue = 100,
                Value = unlocked ? 100 : 35,
                ShowPercentage = false,
                CustomMinimumSize = new Vector2(1180, 8)
            };
            UiDesignTokens.ApplyResourceBarStyle(achBar, unlocked ? UiDesignTokens.TextAccentGold : UiDesignTokens.BeneficialTeal);
            stack.AddChild(achBar);

            _cardsBox.AddChild(card);
        }

        foreach (var c in _sidebarBox.GetChildren()) c.QueueFree();
        var hdr = new PanelContainer();
        hdr.AddThemeStyleboxOverride("panel", UiDesignTokens.CreatePanelStyle(UiDesignTokens.SurfaceHeader, UiDesignTokens.BorderGold, 2, 8));
        var hdrLbl = new Label { Text = $"TOME OF DEEDS: {session.Achievements.UnlockedIds.Count} / {session.Catalog.Achievements.Count} UNLOCKED" };
        hdrLbl.AddThemeColorOverride("font_color", UiDesignTokens.TextAccentGold);
        hdr.AddChild(hdrLbl);
        _sidebarBox.AddChild(hdr);

        var bar = new ProgressBar
        {
            MinValue = 0,
            MaxValue = Math.Max(1, session.Catalog.Achievements.Count),
            Value = session.Achievements.UnlockedIds.Count,
            CustomMinimumSize = new Vector2(460, 20)
        };
        UiDesignTokens.ApplyResourceBarStyle(bar, UiDesignTokens.BorderGold);
        _sidebarBox.AddChild(bar);

        string bosses = session.WorldMap.KilledBossIds.Count > 0 ? string.Join(", ", session.WorldMap.KilledBossIds) : "None felled yet";
        _sidebarBox.AddChild(new Label { Text = $"Felled Guardians: {bosses}", AutowrapMode = TextServer.AutowrapMode.Word });

        var codexHdr = new Label { Text = "BESTIARY & GUARDIAN CODEX" };
        codexHdr.AddThemeColorOverride("font_color", UiDesignTokens.TextAccentGold);
        _sidebarBox.AddChild(codexHdr);

        var codexScroll = new ScrollContainer { CustomMinimumSize = new Vector2(484, 620), SizeFlagsVertical = SizeFlags.ExpandFill };
        _sidebarBox.AddChild(codexScroll);
        var codexList = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        codexList.AddThemeConstantOverride("separation", 6);
        codexScroll.AddChild(codexList);

        foreach (var mon in session.Catalog.GetCombinedMonsters().Values.OrderByDescending(m => m.Kind).ThenBy(m => m.Id, StringComparer.Ordinal))
        {
            bool felled = session.WorldMap.KilledBossIds.Contains(mon.Id);
            bool isBoss = mon.Kind == CombatantKind.Boss;
            var entry = new PanelContainer();
            entry.AddThemeStyleboxOverride("panel", UiDesignTokens.CreatePanelStyle(
                UiDesignTokens.SurfaceCanvas,
                isBoss ? UiDesignTokens.BorderGold : UiDesignTokens.BorderSubtle,
                2,
                6));
            var row = new HBoxContainer();
            row.AddThemeConstantOverride("separation", 10);
            entry.AddChild(row);

            if (AssetRegistry.TryLoadTexture2D(mon.Id, out var mTex) && mTex != null)
            {
                row.AddChild(new TextureRect
                {
                    Texture = mTex,
                    CustomMinimumSize = new Vector2(36, 36),
                    ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                    StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered
                });
            }

            var info = new Label
            {
                Text = $"{mon.Id}: {Loc.Key(mon.Name)} [{mon.Kind}]\nHP {mon.MaxHealth:F0} · XP {mon.ExperienceReward} · {(felled ? "FELLED" : "ACTIVE THREAT")}",
                SizeFlagsHorizontal = SizeFlags.ExpandFill,
                AutowrapMode = TextServer.AutowrapMode.Word
            };
            info.AddThemeColorOverride("font_color", isBoss ? UiDesignTokens.TextAccentGold : felled ? UiDesignTokens.BeneficialTeal : UiDesignTokens.TextPrimary);
            row.AddChild(info);
            codexList.AddChild(entry);
        }
    }
}
