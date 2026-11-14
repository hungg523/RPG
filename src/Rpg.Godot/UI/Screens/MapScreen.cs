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
        var bg = new ColorRect { Color = UiDesignTokens.SurfaceCanvas };
        bg.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(bg);

        var body = new Control { Name = "Body" };
        body.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(body);

        // Riftgate & Monolith Route (`X=48..688`)
        var routePanel = new PanelContainer { Name = "AreaRoutePanel", Position = new Vector2(48, 96), Size = new Vector2(640, 900) };
        routePanel.AddThemeStyleboxOverride("panel", UiDesignTokens.CreateOrnatePanelStyle(UiDesignTokens.SurfacePanel, UiDesignTokens.BorderGold, 10));
        body.AddChild(routePanel);
        _routeBox = new VBoxContainer();
        _routeBox.AddThemeConstantOverride("separation", 8);
        routePanel.AddChild(_routeBox);

        // Last Epoch Monolith / PoE Map Device Tier Dial (`X=708..1276, Y=96..532`)
        var tierPanel = new PanelContainer { Name = "EndgameTierPanel", Position = new Vector2(708, 96), Size = new Vector2(568, 436) };
        tierPanel.AddThemeStyleboxOverride("panel", UiDesignTokens.CreateOrnatePanelStyle(UiDesignTokens.SurfaceElevated, UiDesignTokens.BorderGold, 10));
        body.AddChild(tierPanel);
        _tierBox = new VBoxContainer();
        _tierBox.AddThemeConstantOverride("separation", 8);
        tierPanel.AddChild(_tierBox);

        // Inscribed Map Modifiers Tablet (`X=708..1276, Y=548..996`)
        var modsPanel = new PanelContainer { Name = "MapModifiersPanel", Position = new Vector2(708, 548), Size = new Vector2(568, 448) };
        modsPanel.AddThemeStyleboxOverride("panel", UiDesignTokens.CreateOrnatePanelStyle(UiDesignTokens.SurfacePanel, UiDesignTokens.BorderCrimson, 10));
        body.AddChild(modsPanel);
        _modsBox = new VBoxContainer();
        _modsBox.AddThemeConstantOverride("separation", 6);
        modsPanel.AddChild(_modsBox);

        // Inquisitor's Chronicle & Boss Lore (`X=1296..1872`)
        var lorePanel = new PanelContainer { Name = "CodexLorePanel", Position = new Vector2(1296, 96), Size = new Vector2(576, 900) };
        lorePanel.AddThemeStyleboxOverride("panel", UiDesignTokens.CreateOrnatePanelStyle(UiDesignTokens.SurfacePanel, UiDesignTokens.BorderGold, 10));
        body.AddChild(lorePanel);
        _loreBox = new VBoxContainer();
        _loreBox.AddThemeConstantOverride("separation", 6);
        lorePanel.AddChild(_loreBox);

        var closeBtn = new Button { Text = "Close [M / ESC]", Position = new Vector2(48, 36), Size = new Vector2(160, 42), FocusMode = FocusModeEnum.None };
        UiDesignTokens.ApplyBeveledButtonTheme(closeBtn, UiDesignTokens.BorderGold);
        closeBtn.Pressed += () => CloseRequested?.Invoke();
        AddChild(closeBtn);
    }

    protected override void OnSessionBound(GameSessionController session)
    {
        var world = session.WorldMap;

        foreach (var c in _routeBox.GetChildren()) c.QueueFree();
        AddHeader(_routeBox, "RIFTGATE & MONOLITH EXPEDITION ROUTE");

        var riftCanvas = new Control { CustomMinimumSize = new Vector2(616, 260) };
        string currentAreaId = world.CurrentArea?.Id ?? "AR01";
        riftCanvas.Draw += () => DrawRiftgateWeb(riftCanvas, currentAreaId);
        _routeBox.AddChild(riftCanvas);

        foreach (var act in session.Catalog.Acts.Values.OrderBy(a => a.Order))
        {
            _routeBox.AddChild(new Label { Text = $"{act.Id}: {Loc.Key(act.TitleKey)} ({string.Join(" -> ", act.AreaIds)})", AutowrapMode = TextServer.AutowrapMode.Word });
        }
        _routeBox.AddChild(new Label { Text = $"Active Waypoint: {world.CurrentArea?.Id ?? "None"} (Lv.{world.EffectiveMonsterLevel})" });

        var scroll = new ScrollContainer { CustomMinimumSize = new Vector2(616, 496), SizeFlagsVertical = SizeFlags.ExpandFill };
        _routeBox.AddChild(scroll);
        var routeList = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        routeList.AddThemeConstantOverride("separation", 5);
        scroll.AddChild(routeList);

        (string AreaId, string StageTag)[] routeEntries =
        [
            ("AR04", "Safe Hub"),
            ("AR01", "Prologue / Act I"),
            ("AR05", "Act I March"),
            ("AR06", "Act I Sanctuary Boss"),
            ("AR02", "Act II Crypt"),
            ("AR07", "Act II Ossuary Boss"),
            ("AR08", "Act III Approach"),
            ("AR03", "Act III Citadel Boss"),
            ("AR09", "Resonance Site I"),
            ("AR10", "Resonance Site II"),
            ("AR11", "Resonance Site III"),
            ("AR12", "Pinnacle Fen"),
            ("AR13", "Pinnacle Cistern"),
            ("AR14", "Pinnacle Shear")
        ];

        foreach (var (areaId, stageTag) in routeEntries)
        {
            if (!session.Catalog.Maps.TryGetValue(areaId, out var map) &&
                !session.Catalog.CoreMapExtensions.TryGetValue(areaId, out map))
            {
                continue;
            }

            bool unlocked = session.UnlockedWaypointIds.Contains(map.Id);
            bool cleared = world.ClearedAreaIds.Contains(map.Id);
            bool active = world.CurrentArea?.Id == map.Id;
            string statusTag = active ? "ACTIVE" : cleared ? "CLEARED" : unlocked ? "UNLOCKED" : "LOCKED";
            int travelTier = map.Id == "AR04" ? 1 : _selectedTier;
            var btn = new Button
            {
                Text = $"Riftgate -> {map.Id}: {Loc.Key(map.Name)} [{stageTag} | Boss: {map.BossId ?? "None"}] [{statusTag}]",
                Alignment = HorizontalAlignment.Left,
                CustomMinimumSize = new Vector2(592, 34),
                ClipText = true,
                Disabled = !unlocked,
                FocusMode = FocusModeEnum.None
            };
            UiDesignTokens.ApplyBeveledButtonTheme(btn, active ? UiDesignTokens.BeneficialTeal : unlocked ? UiDesignTokens.BorderGold : UiDesignTokens.BorderSubtle);
            btn.Pressed += () =>
            {
                session.TravelToWaypoint(map.Id, travelTier);
                OnSessionBound(session);
            };
            routeList.AddChild(btn);
        }

        foreach (var c in _tierBox.GetChildren()) c.QueueFree();
        AddHeader(_tierBox, $"MAP DEVICE & CORRUPTION TIERS (T{world.CurrentEndgameTier} / Max T{world.HighestTierUnlocked})");
        var tierRow = new HBoxContainer();
        tierRow.AddThemeConstantOverride("separation", 8);
        _tierBox.AddChild(tierRow);
        for (int t = 1; t <= 4; t++)
        {
            int tier = t;
            bool unlocked = tier <= world.HighestTierUnlocked;
            var tBtn = new Button
            {
                Text = $"Tier {tier}\nLv.{20 + (tier - 1) * 5}",
                CustomMinimumSize = new Vector2(126, 56),
                Disabled = !unlocked,
                FocusMode = FocusModeEnum.None
            };
            UiDesignTokens.ApplyBeveledButtonTheme(tBtn, tier == world.CurrentEndgameTier ? UiDesignTokens.TextAccentGold : UiDesignTokens.BorderSubtle);
            tBtn.Pressed += () =>
            {
                _selectedTier = tier;
                session.EnterArea("AR03", tier);
                OnSessionBound(session);
            };
            tierRow.AddChild(tBtn);
        }
        _tierBox.AddChild(new Label { Text = $"XP Scaling Multiplier: x{world.EndgameXpMultiplier:F2}" });
        _tierBox.AddChild(new Label { Text = $"Minimum Drop Item Level: iLvl {world.MinimumLootItemLevel}" });
        _tierBox.AddChild(new Label { Text = $"Active Environmental Hazards: {session.HazardSystem.Zones.Count}" });
        _tierBox.AddChild(new Label { Text = $"Live Monster Packs in Sector: {session.ActiveMonsters.Count}" });

        foreach (var c in _modsBox.GetChildren()) c.QueueFree();
        AddHeader(_modsBox, $"INSCRIBED MAP AFFIXES ({world.ActiveMapModifiers.Count} / {RuntimeConfig.MaxMapModifiers})");
        if (world.ActiveMapModifiers.Count == 0)
        {
            _modsBox.AddChild(new Label { Text = "Zone free of Monolith/Waystone modifiers." });
        }
        else
        {
            foreach (var mod in world.ActiveMapModifiers)
            {
                var pill = new PanelContainer();
                pill.AddThemeStyleboxOverride("panel", UiDesignTokens.CreatePanelStyle(UiDesignTokens.SurfaceCanvas, UiDesignTokens.BorderCrimson, 2, 6));
                var ml = new Label { Text = $"◆ {mod.Id}: {Loc.Key(mod.NameKey)} [{mod.Scope}] ({mod.Modifier.Type} {mod.Modifier.Value:+0.##;-0.##})", ClipText = true };
                ml.AddThemeColorOverride("font_color", UiDesignTokens.TelegraphDanger.Lightened(0.25f));
                pill.AddChild(ml);
                _modsBox.AddChild(pill);
            }
        }

        foreach (var c in _loreBox.GetChildren()) c.QueueFree();
        int unlockedCount = session.Catalog.LoreEntries.Values.Count(l => session.UnlockedLoreIds.Contains(l.Id) || !l.Hidden);
        AddHeader(_loreBox, $"INQUISITOR'S CHRONICLE ({unlockedCount}/{session.Catalog.LoreEntries.Count} Unlocked)");
        foreach (var lore in session.Catalog.LoreEntries.Values.OrderBy(l => l.Id, StringComparer.Ordinal).Take(10))
        {
            bool unlocked = session.UnlockedLoreIds.Contains(lore.Id) || !lore.Hidden;
            string prefix = unlocked ? "[OPEN]" : "[LOCKED]";
            string line = unlocked
                ? $"{lore.Id} ({lore.Kind}): {Loc.Key(lore.Name)}"
                : $"{lore.Id} ({lore.Kind}): ??? (Unlock: {lore.UnlockEvent} {lore.UnlockRefId})";
            var lbl = new Label { Text = $"{prefix} {line}", AutowrapMode = TextServer.AutowrapMode.Word };
            lbl.AddThemeColorOverride("font_color", unlocked ? UiDesignTokens.TextPrimary : UiDesignTokens.TextMuted);
            _loreBox.AddChild(lbl);
        }
    }

    private static void DrawRiftgateWeb(Control canvas, string currentAreaId)
    {
        var rect = new Rect2(Vector2.Zero, canvas.Size);
        canvas.DrawRect(rect, UiDesignTokens.DevotionSkyBg, true);
        canvas.DrawRect(rect, UiDesignTokens.BorderGold, false, 1.5f);
        UiDesignTokens.DrawCornerBrackets(canvas, rect, UiDesignTokens.BorderGold, 10f, 1.8f);

        (string Id, string Label, Vector2 Pt)[] nodes =
        [
            ("AR04", "AR04\nSanctuary", new Vector2(96, 130)),
            ("AR01", "AR01\nFields", new Vector2(246, 86)),
            ("AR02", "AR02\nCrypt", new Vector2(396, 174)),
            ("AR03", "AR03\nKeep [BOSS]", new Vector2(530, 114))
        ];

        for (int i = 0; i < nodes.Length - 1; i++)
        {
            canvas.DrawLine(nodes[i].Pt, nodes[i + 1].Pt, UiDesignTokens.BorderGold, 2.5f);
        }
        canvas.DrawDashedLine(nodes[0].Pt, nodes[3].Pt, UiDesignTokens.BeneficialTeal with { A = 0.55f }, 1.6f, 6f);

        var font = ThemeDB.FallbackFont;
        foreach (var n in nodes)
        {
            bool active = n.Id == currentAreaId;
            Color ring = active ? UiDesignTokens.BeneficialTeal : n.Id == "AR03" ? UiDesignTokens.TelegraphDanger : UiDesignTokens.BorderGold;
            canvas.DrawCircle(n.Pt, 24f, UiDesignTokens.SurfaceHeader);
            canvas.DrawArc(n.Pt, 24f, 0f, MathF.Tau, 24, ring, active ? 4.0f : 2.2f);
            if (active)
            {
                canvas.DrawArc(n.Pt, 31f, 0f, MathF.Tau, 24, ring with { A = 0.45f }, 2.0f);
            }
            if (font != null)
            {
                canvas.DrawString(font, n.Pt + new Vector2(-36, 40), n.Id, HorizontalAlignment.Center, 72, 12, active ? UiDesignTokens.InteractableGold : UiDesignTokens.TextPrimary);
            }
        }
    }

    private static void AddHeader(VBoxContainer parent, string text)
    {
        var hdr = new PanelContainer();
        hdr.AddThemeStyleboxOverride("panel", UiDesignTokens.CreatePanelStyle(UiDesignTokens.SurfaceHeader, UiDesignTokens.BorderSubtle, 2, 6));
        var lbl = new Label { Text = text, ClipText = true };
        lbl.AddThemeColorOverride("font_color", UiDesignTokens.TextAccentGold);
        hdr.AddChild(lbl);
        parent.AddChild(hdr);
    }
}
