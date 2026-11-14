using Godot;
using Rpg.Core.Common;
using Rpg.Godot.Adapters;
using Rpg.Godot.UI.Common;

namespace Rpg.Godot.UI.Screens;

public partial class MapScreen : UiScreenBase
{
    public override string ScreenId => "Map";
    public event Action? CloseRequested;

    private VBoxContainer _routeBox = null!;
    private VBoxContainer _tierBox = null!;
    private VBoxContainer _modsBox = null!;
    private VBoxContainer _loreBox = null!;
    private int _selectedTier = 1;

    protected override void BuildScreenUi()
    {
        var bg = new ColorRect { Color = new Color(0.04f, 0.045f, 0.055f, 0.94f) };
        bg.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(bg);

        var body = new Control { Name = "Body" };
        body.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(body);

        var routePanel = new PanelContainer { Name = "AreaRoutePanel", Position = new Vector2(48, 104), Size = new Vector2(640, 860) };
        routePanel.AddThemeStyleboxOverride("panel", UiDesignTokens.CreatePanelStyle());
        body.AddChild(routePanel);
        _routeBox = new VBoxContainer();
        routePanel.AddChild(_routeBox);

        var tierPanel = new PanelContainer { Name = "EndgameTierPanel", Position = new Vector2(712, 104), Size = new Vector2(560, 420) };
        tierPanel.AddThemeStyleboxOverride("panel", UiDesignTokens.CreatePanelStyle(UiDesignTokens.SurfaceElevated, UiDesignTokens.BorderGold));
        body.AddChild(tierPanel);
        _tierBox = new VBoxContainer();
        tierPanel.AddChild(_tierBox);

        var modsPanel = new PanelContainer { Name = "MapModifiersPanel", Position = new Vector2(712, 544), Size = new Vector2(560, 420) };
        modsPanel.AddThemeStyleboxOverride("panel", UiDesignTokens.CreatePanelStyle());
        body.AddChild(modsPanel);
        _modsBox = new VBoxContainer();
        modsPanel.AddChild(_modsBox);

        var lorePanel = new PanelContainer { Name = "CodexLorePanel", Position = new Vector2(1296, 104), Size = new Vector2(576, 860) };
        lorePanel.AddThemeStyleboxOverride("panel", UiDesignTokens.CreatePanelStyle());
        body.AddChild(lorePanel);
        _loreBox = new VBoxContainer();
        lorePanel.AddChild(_loreBox);

        var closeBtn = new Button { Text = "Close [M / ESC]", Position = new Vector2(48, 44), Size = new Vector2(160, 40) };
        closeBtn.Pressed += () => CloseRequested?.Invoke();
        AddChild(closeBtn);
    }

    protected override void OnSessionBound(GameSessionController session)
    {
        var world = session.WorldMap;

        foreach (var c in _routeBox.GetChildren()) c.QueueFree();
        AddHeader(_routeBox, "ACT01-03 CAMPAIGN & ENDGAME ROUTE");
        foreach (var act in session.Catalog.Acts.Values.OrderBy(a => a.Order))
        {
            _routeBox.AddChild(new Label { Text = $"{act.Id}: {Loc.Key(act.TitleKey)} ({string.Join(" -> ", act.AreaIds)})" });
        }
        _routeBox.AddChild(new Label { Text = $"Current Area: {world.CurrentArea?.Id ?? "None"} (Lv.{world.EffectiveMonsterLevel})" });
        foreach (var map in session.Catalog.Maps.Values.OrderBy(m => m.Id, StringComparer.Ordinal))
        {
            var btn = new Button
            {
                Text = $"Enter {map.Id}: {Loc.Key(map.Name)} [{map.Kind} | Boss: {map.BossId ?? "None"}]",
                Alignment = HorizontalAlignment.Left
            };
            btn.Pressed += () =>
            {
                session.EnterArea(map.Id, _selectedTier);
                OnSessionBound(session);
            };
            _routeBox.AddChild(btn);
        }

        foreach (var c in _tierBox.GetChildren()) c.QueueFree();
        AddHeader(_tierBox, $"ENDGAME TIER SELECTOR (Active: T{world.CurrentEndgameTier} / Max T{world.HighestTierUnlocked})");
        var tierRow = new HBoxContainer();
        tierRow.AddThemeConstantOverride("separation", 8);
        _tierBox.AddChild(tierRow);
        for (int t = 1; t <= 4; t++)
        {
            int tier = t;
            var tBtn = new Button { Text = $"Tier {tier} (Lv.{20 + (tier - 1) * 5})", Disabled = tier > world.HighestTierUnlocked };
            tBtn.Pressed += () =>
            {
                _selectedTier = tier;
                session.EnterArea("AR03", tier);
                OnSessionBound(session);
            };
            tierRow.AddChild(tBtn);
        }
        _tierBox.AddChild(new Label { Text = $"XP Multiplier: x{world.EndgameXpMultiplier:F2} | Min Loot iLvl: {world.MinimumLootItemLevel}" });
        _tierBox.AddChild(new Label { Text = $"Active Hazards in Zone: {session.HazardSystem.Zones.Count}" });
        _tierBox.AddChild(new Label { Text = $"Active Monster Packs: {session.ActiveMonsters.Count}" });

        foreach (var c in _modsBox.GetChildren()) c.QueueFree();
        AddHeader(_modsBox, $"ACTIVE MAP MODIFIERS ({world.ActiveMapModifiers.Count} / {RuntimeConfig.MaxMapModifiers})");
        if (world.ActiveMapModifiers.Count == 0)
        {
            _modsBox.AddChild(new Label { Text = "No active map modifiers in current campaign zone." });
        }
        else
        {
            foreach (var mod in world.ActiveMapModifiers)
            {
                _modsBox.AddChild(new Label { Text = $"- {mod.Id}: {Loc.Key(mod.NameKey)} [{mod.Scope}] ({mod.Modifier.Type} {mod.Modifier.Value:+0.##;-0.##})" });
            }
        }

        foreach (var c in _loreBox.GetChildren()) c.QueueFree();
        int unlockedCount = session.Catalog.LoreEntries.Values.Count(l => session.UnlockedLoreIds.Contains(l.Id) || !l.Hidden);
        AddHeader(_loreBox, $"AREA & BOSS LORE CODEX ({unlockedCount}/{session.Catalog.LoreEntries.Count} Unlocked)");
        foreach (var lore in session.Catalog.LoreEntries.Values.OrderBy(l => l.Id, StringComparer.Ordinal).Take(10))
        {
            bool unlocked = session.UnlockedLoreIds.Contains(lore.Id) || !lore.Hidden;
            string prefix = unlocked ? "[OPEN]" : "[LOCKED]";
            string line = unlocked
                ? $"{lore.Id} ({lore.Kind}): {Loc.Key(lore.Name)}"
                : $"{lore.Id} ({lore.Kind}): ??? (Unlock: {lore.UnlockEvent} {lore.UnlockRefId})";
            _loreBox.AddChild(new Label { Text = $"{prefix} {line}", AutowrapMode = TextServer.AutowrapMode.Word });
        }
    }

    private static void AddHeader(VBoxContainer parent, string text)
    {
        var lbl = new Label { Text = text };
        lbl.AddThemeColorOverride("font_color", UiDesignTokens.TextAccentGold);
        parent.AddChild(lbl);
    }
}
