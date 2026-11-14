using Godot;
using Rpg.Core.Common;
using Rpg.Core.Items;
using Rpg.Godot.Adapters;
using Rpg.Godot.UI.Common;
using Rpg.Godot.World;

namespace Rpg.Godot.UI.Screens;

public partial class InventoryScreen : UiScreenBase
{
    public override string ScreenId => "Inventory";
    public event Action? CloseRequested;

    private PlayableWorldArena _worldBackdrop = null!;
    private VBoxContainer _leftPaperDollCol = null!;
    private VBoxContainer _rightPaperDollCol = null!;
    private Control _silhouetteCanvas = null!;
    private Label _gearSummaryLabel = null!;
    private Control _bagGridCanvas = null!;
    private VBoxContainer _bagItemList = null!;
    private VBoxContainer _overflowList = null!;
    private VBoxContainer _tooltipBox = null!;
    private CheckBox _compareToggle = null!;
    private ItemInstance? _selectedItem;

    protected override void BuildScreenUi()
    {
        // Split-Screen Dock: Live 2D World & Hero visible in open Left Viewport (`X=0..660`)
        _worldBackdrop = new PlayableWorldArena { Name = "WorldBackdrop", IsStandaloneMode = false, MouseFilter = MouseFilterEnum.Ignore };
        _worldBackdrop.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(_worldBackdrop);

        // Soft obsidian scrim only behind right-dock panels (leaves left 2D hero corridor bright & readable)
        var rightScrim = new ColorRect
        {
            Name = "DockBackdropScrim",
            Position = new Vector2(656, 0),
            Size = new Vector2(1264, 1080),
            Color = new Color(0.035f, 0.028f, 0.024f, 0.78f),
            MouseFilter = MouseFilterEnum.Ignore
        };
        AddChild(rightScrim);

        // Left-Edge Quick Dock Actions
        var closeBtn = new Button { Text = "Close [ESC / I]", Position = new Vector2(36, 28), Size = new Vector2(180, 42), FocusMode = FocusModeEnum.None };
        UiDesignTokens.ApplyBeveledButtonTheme(closeBtn, UiDesignTokens.BorderGold);
        closeBtn.Pressed += () => CloseRequested?.Invoke();
        AddChild(closeBtn);

        // PoE / Last Epoch Floating Item Compare Tooltip (`X=680..1100`)
        var tipPanel = new PanelContainer { Name = "TooltipPreviewPanel", Position = new Vector2(680, 84), Size = new Vector2(420, 640) };
        tipPanel.AddThemeStyleboxOverride("panel", UiDesignTokens.CreateOrnatePanelStyle(UiDesignTokens.SurfaceElevated, UiDesignTokens.BorderGold, 10));
        AddChild(tipPanel);
        var tipStack = new VBoxContainer();
        tipStack.AddThemeConstantOverride("separation", 6);
        tipPanel.AddChild(tipStack);
        _compareToggle = new CheckBox { Text = "Side-by-Side Compare [ALT]", ButtonPressed = true, FocusMode = FocusModeEnum.None };
        tipStack.AddChild(_compareToggle);
        _tooltipBox = new VBoxContainer();
        _tooltipBox.AddThemeConstantOverride("separation", 4);
        tipStack.AddChild(_tooltipBox);

        // Right-Docked Paper-Doll Equipment Panel (`X=1120..1888, Y=84..520`)
        var equipPanel = new PanelContainer { Name = "EquipmentSlotsPanel", Position = new Vector2(1120, 84), Size = new Vector2(768, 436) };
        equipPanel.AddThemeStyleboxOverride("panel", UiDesignTokens.CreateOrnatePanelStyle(UiDesignTokens.SurfacePanel, UiDesignTokens.BorderGold, 10));
        AddChild(equipPanel);
        var eqOuter = new VBoxContainer();
        eqOuter.AddThemeConstantOverride("separation", 8);
        equipPanel.AddChild(eqOuter);
        var eqHdr = new Label { Text = "PAPER-DOLL EQUIPMENT (10 SLOTS) — SET I / II" };
        eqHdr.AddThemeColorOverride("font_color", UiDesignTokens.TextAccentGold);
        eqOuter.AddChild(eqHdr);

        var paperDollRow = new HBoxContainer();
        paperDollRow.AddThemeConstantOverride("separation", 10);
        eqOuter.AddChild(paperDollRow);

        _leftPaperDollCol = new VBoxContainer { CustomMinimumSize = new Vector2(236, 360) };
        _leftPaperDollCol.AddThemeConstantOverride("separation", 6);
        paperDollRow.AddChild(_leftPaperDollCol);

        var centerCol = new VBoxContainer { CustomMinimumSize = new Vector2(246, 360) };
        centerCol.AddThemeConstantOverride("separation", 4);
        paperDollRow.AddChild(centerCol);
        _silhouetteCanvas = new Control { Name = "PaperDollSilhouette", CustomMinimumSize = new Vector2(246, 314) };
        _silhouetteCanvas.Draw += OnDrawPaperDollSilhouette;
        centerCol.AddChild(_silhouetteCanvas);
        _gearSummaryLabel = new Label { Text = "Avg Wep: 0 | Arm: 0 | ES: 0", HorizontalAlignment = HorizontalAlignment.Center, ClipText = true };
        _gearSummaryLabel.AddThemeColorOverride("font_color", UiDesignTokens.TextAccentGold);
        centerCol.AddChild(_gearSummaryLabel);

        _rightPaperDollCol = new VBoxContainer { CustomMinimumSize = new Vector2(236, 360) };
        _rightPaperDollCol.AddThemeConstantOverride("separation", 6);
        paperDollRow.AddChild(_rightPaperDollCol);

        // 12x8 Caravan Satchel Grid (`X=1120..1888, Y=532..852`)
        var gridPanel = new PanelContainer { Name = "InventoryGridPanel", Position = new Vector2(1120, 532), Size = new Vector2(768, 320) };
        gridPanel.AddThemeStyleboxOverride("panel", UiDesignTokens.CreateOrnatePanelStyle(UiDesignTokens.SurfacePanel, UiDesignTokens.BorderSubtle, 10));
        AddChild(gridPanel);
        var gStack = new VBoxContainer();
        gStack.AddThemeConstantOverride("separation", 6);
        gridPanel.AddChild(gStack);
        var bagHdrRow = new HBoxContainer();
        bagHdrRow.AddThemeConstantOverride("separation", 12);
        gStack.AddChild(bagHdrRow);
        var bagHdr = new Label { Text = "CARAVAN SATCHEL & STASH GRID (12 × 8)" };
        bagHdr.AddThemeColorOverride("font_color", UiDesignTokens.TextAccentGold);
        bagHdrRow.AddChild(bagHdr);

        var gridSplit = new HBoxContainer();
        gridSplit.AddThemeConstantOverride("separation", 10);
        gStack.AddChild(gridSplit);

        _bagGridCanvas = new Control { Name = "GridCellMatrix", CustomMinimumSize = new Vector2(432, 256) };
        _bagGridCanvas.Draw += OnDrawStashGridMatrix;
        gridSplit.AddChild(_bagGridCanvas);

        _bagItemList = new VBoxContainer { CustomMinimumSize = new Vector2(300, 256) };
        _bagItemList.AddThemeConstantOverride("separation", 6);
        gridSplit.AddChild(_bagItemList);

        // Overflow Buffer Safeguard Tray (`X=1120..1888, Y=864..980`)
        var overflowPanel = new PanelContainer { Name = "OverflowTray", Position = new Vector2(1120, 864), Size = new Vector2(768, 116) };
        overflowPanel.AddThemeStyleboxOverride("panel", UiDesignTokens.CreateOrnatePanelStyle(UiDesignTokens.SurfaceElevated, UiDesignTokens.BorderCrimson, 10));
        AddChild(overflowPanel);
        _overflowList = new VBoxContainer();
        _overflowList.AddThemeConstantOverride("separation", 4);
        overflowPanel.AddChild(_overflowList);
    }

    protected override void OnSessionBound(GameSessionController session)
    {
        _worldBackdrop.BindSession(session);
        _silhouetteCanvas.QueueRedraw();
        _bagGridCanvas.QueueRedraw();

        foreach (var c in _leftPaperDollCol.GetChildren()) c.QueueFree();
        foreach (var c in _rightPaperDollCol.GetChildren()) c.QueueFree();

        ItemSlot[] leftSlots = [ItemSlot.Helm, ItemSlot.Chest, ItemSlot.MainHand, ItemSlot.Gloves, ItemSlot.RingLeft];
        ItemSlot[] rightSlots = [ItemSlot.Amulet, ItemSlot.OffHand, ItemSlot.Quiver, ItemSlot.Boots, ItemSlot.RingRight];

        PopulateSlotColumn(_leftPaperDollCol, session, leftSlots);
        PopulateSlotColumn(_rightPaperDollCol, session, rightSlots);

        int totArm = session.Equipment.EquippedItems.Values.Sum(i => i.GetResolvedLocalStats().Armour);
        int totEs = session.Equipment.EquippedItems.Values.Sum(i => i.GetResolvedLocalStats().EnergyShield);
        float wepAvg = session.Equipment.GetEquippedWeaponAverageDamage();
        _gearSummaryLabel.Text = $"Wep {wepAvg:F0} | Arm {totArm} | ES {totEs}";

        foreach (var c in _bagItemList.GetChildren()) c.QueueFree();
        var bagLabel = new Label { Text = $"Carried Items ({session.Inventory.Items.Count}):", ClipText = true };
        bagLabel.AddThemeColorOverride("font_color", UiDesignTokens.TextMuted);
        _bagItemList.AddChild(bagLabel);
        foreach (var placed in session.Inventory.Items)
        {
            var capturedPlaced = placed;
            Color rCol = UiDesignTokens.GetRarityColor(capturedPlaced.Item.Rarity);
            var btn = new Button
            {
                Text = $"{capturedPlaced.Item.DisplayName} [{capturedPlaced.Item.BaseItem.Width}x{capturedPlaced.Item.BaseItem.Height}]",
                CustomMinimumSize = new Vector2(296, 46),
                ClipText = true,
                Alignment = HorizontalAlignment.Left,
                FocusMode = FocusModeEnum.None
            };
            string itemAssetId = capturedPlaced.Item.UniqueId ?? capturedPlaced.Item.BaseItem.Id;
            if (AssetRegistry.TryLoadTexture2D(itemAssetId, out var tex) && tex != null)
            {
                btn.Icon = tex;
                btn.ExpandIcon = true;
            }
            UiDesignTokens.ApplyBeveledButtonTheme(btn, rCol, UiDesignTokens.SurfaceElevated, rCol, padX: 5, padY: 2);
            btn.Pressed += () => RenderTooltip(session, capturedPlaced.Item);
            btn.GuiInput += ev =>
            {
                if (ev is InputEventMouseButton mb && mb.Pressed && mb.ButtonIndex == MouseButton.Right)
                {
                    session.EquipFromInventory(capturedPlaced.Item.InstanceId);
                    _selectedItem = null;
                    OnSessionBound(session);
                }
            };
            _bagItemList.AddChild(btn);
        }

        foreach (var c in _overflowList.GetChildren()) c.QueueFree();
        var ovHdr = new Label { Text = $"OVERFLOW SAFEGUARD TRAY ({session.Inventory.OverflowItems.Count} pending pickups) · LOOT FILTER: MAGIC+ ACTIVE" };
        ovHdr.AddThemeColorOverride("font_color", UiDesignTokens.TextAccentGold);
        _overflowList.AddChild(ovHdr);
        if (session.Inventory.OverflowItems.Count == 0)
        {
            _overflowList.AddChild(new Label { Text = "All picked loot safely stowed inside 12x8 Caravan Satchel." });
        }
        else
        {
            foreach (var ov in session.Inventory.OverflowItems.Take(2))
            {
                _overflowList.AddChild(new Label { Text = $"- {ov.DisplayName} (ilvl {ov.ItemLevel})", ClipText = true });
            }
        }

        if (_selectedItem != null &&
            !session.Inventory.Items.Any(p => p.Item.InstanceId == _selectedItem.InstanceId) &&
            !session.Inventory.OverflowItems.Any(o => o.InstanceId == _selectedItem.InstanceId) &&
            !session.Equipment.EquippedItems.Values.Any(e => e.InstanceId == _selectedItem.InstanceId))
        {
            _selectedItem = null;
        }
        _selectedItem ??= session.Inventory.Items.FirstOrDefault()?.Item ?? session.Equipment.EquippedItems.Values.FirstOrDefault();
        if (_selectedItem != null) RenderTooltip(session, _selectedItem);
    }

    private void PopulateSlotColumn(VBoxContainer col, GameSessionController session, ItemSlot[] slots)
    {
        foreach (ItemSlot slot in slots)
        {
            var equipped = session.Equipment.GetEquipped(slot);
            Color border = equipped != null ? UiDesignTokens.GetRarityColor(equipped.Rarity) : UiDesignTokens.BorderSubtle;
            Color textCol = equipped != null ? border : UiDesignTokens.TextMuted;
            string desc = equipped != null
                ? $"[{slot}] {equipped.Rarity} · ilvl {equipped.ItemLevel}\n{equipped.DisplayName}"
                : $"[{slot}]\n(Empty Slot)";
            var btn = new Button
            {
                Text = desc,
                Alignment = HorizontalAlignment.Left,
                CustomMinimumSize = new Vector2(232, 64),
                ClipText = true,
                FocusMode = FocusModeEnum.None
            };
            if (equipped != null && AssetRegistry.TryLoadTexture2D(equipped.UniqueId ?? equipped.BaseItem.Id, out var eqTex) && eqTex != null)
            {
                btn.Icon = eqTex;
                btn.ExpandIcon = true;
            }
            UiDesignTokens.ApplyBeveledButtonTheme(btn, border, UiDesignTokens.SurfaceCanvas, textCol, padX: 4, padY: 2);
            if (equipped != null)
            {
                ItemSlot capturedSlot = slot;
                var capturedItem = equipped;
                btn.Pressed += () => RenderTooltip(session, capturedItem);
                btn.GuiInput += ev =>
                {
                    if (ev is InputEventMouseButton mb && mb.Pressed && mb.ButtonIndex == MouseButton.Right)
                    {
                        session.UnequipToInventory(capturedSlot);
                        _selectedItem = null;
                        OnSessionBound(session);
                    }
                };
            }
            col.AddChild(btn);
        }
    }

    private void RenderTooltip(GameSessionController session, ItemInstance item)
    {
        _selectedItem = item;
        foreach (var c in _tooltipBox.GetChildren()) c.QueueFree();
        var equipped = _compareToggle.ButtonPressed ? session.Equipment.GetEquipped(item.BaseItem.Slot) : null;
        var model = TooltipBuilder.BuildItemTooltip(item, equipped, session.Player);
        Color rColor = UiDesignTokens.GetRarityColor(item.Rarity);

        var titleBanner = new PanelContainer();
        titleBanner.AddThemeStyleboxOverride("panel", UiDesignTokens.CreatePanelStyle(UiDesignTokens.SurfaceHeader, rColor, 3, 6));
        var t = new Label { Text = $"{model.Title}\n{model.RarityTag} {model.Subtitle}", ClipText = true };
        t.AddThemeColorOverride("font_color", rColor);
        titleBanner.AddChild(t);
        _tooltipBox.AddChild(titleBanner);

        var equippedEntry = session.Equipment.EquippedItems.FirstOrDefault(kv => kv.Value.InstanceId == item.InstanceId);
        bool isEquipped = equippedEntry.Value != null;
        bool inSatchel = !isEquipped && (session.Inventory.Items.Any(p => p.Item.InstanceId == item.InstanceId)
            || session.Inventory.OverflowItems.Any(o => o.InstanceId == item.InstanceId));
        if (isEquipped || inSatchel)
        {
            var actionBtn = new Button
            {
                Text = isEquipped ? "Unequip to Satchel [Right-Click]" : "Equip / Swap Item [Right-Click]",
                CustomMinimumSize = new Vector2(380, 32),
                ClipText = true,
                FocusMode = FocusModeEnum.None
            };
            UiDesignTokens.ApplyBeveledButtonTheme(
                actionBtn,
                isEquipped ? UiDesignTokens.BorderCrimson : UiDesignTokens.BeneficialTeal,
                UiDesignTokens.SurfaceCanvas,
                null,
                padX: 6,
                padY: 2);
            actionBtn.Pressed += () =>
            {
                if (isEquipped)
                {
                    session.UnequipToInventory(equippedEntry.Key);
                }
                else
                {
                    session.EquipFromInventory(item.InstanceId);
                }
                _selectedItem = null;
                OnSessionBound(session);
            };
            _tooltipBox.AddChild(actionBtn);
        }

        foreach (var line in model.Lines)
        {
            Color col = Color.FromHtml(line.ColorHex);
            var lbl = new Label { Text = line.Text, AutowrapMode = TextServer.AutowrapMode.Word };
            lbl.AddThemeColorOverride("font_color", col);
            _tooltipBox.AddChild(lbl);
        }

        if (model.CompareDiffLines.Count > 0)
        {
            var cmpHdr = new Label { Text = "─── COMPARED TO EQUIPPED ───" };
            cmpHdr.AddThemeColorOverride("font_color", UiDesignTokens.TextAccentGold);
            _tooltipBox.AddChild(cmpHdr);
            foreach (var diff in model.CompareDiffLines)
            {
                var dl = new Label { Text = diff.Text, AutowrapMode = TextServer.AutowrapMode.Word };
                dl.AddThemeColorOverride("font_color", Color.FromHtml(diff.ColorHex));
                _tooltipBox.AddChild(dl);
            }
        }

        if (!string.IsNullOrWhiteSpace(model.FlavorText))
        {
            var flv = new Label { Text = $"\"{model.FlavorText}\"", AutowrapMode = TextServer.AutowrapMode.Word };
            flv.AddThemeColorOverride("font_color", UiDesignTokens.RarityUnique);
            _tooltipBox.AddChild(flv);
        }
    }

    private void OnDrawPaperDollSilhouette()
    {
        var rect = new Rect2(Vector2.Zero, _silhouetteCanvas.Size);
        _silhouetteCanvas.DrawRect(rect, UiDesignTokens.SurfaceCanvas, true);
        _silhouetteCanvas.DrawRect(rect, UiDesignTokens.BorderSubtle, false, 1.5f);
        UiDesignTokens.DrawCornerBrackets(_silhouetteCanvas, rect, UiDesignTokens.BorderGold, 12f, 2f);

        var c = rect.Size * 0.5f;
        // Vitruvian brass circles
        _silhouetteCanvas.DrawArc(c, 108f, 0f, MathF.Tau, 48, UiDesignTokens.BorderSubtle with { A = 0.55f }, 1.5f);
        _silhouetteCanvas.DrawArc(c, 78f, 0f, MathF.Tau, 40, UiDesignTokens.BorderGold with { A = 0.45f }, 1.2f);

        // Stylized Dark-Fantasy Hero Silhouette (Helm -> Shoulders/Chest -> Gauntlets -> Greaves)
        Color armorFill = new(0.24f, 0.21f, 0.18f, 0.92f);
        Color armorRim = UiDesignTokens.BorderGold;
        _silhouetteCanvas.DrawCircle(new Vector2(c.X, c.Y - 92f), 20f, armorFill);
        _silhouetteCanvas.DrawArc(new Vector2(c.X, c.Y - 92f), 20f, 0f, MathF.Tau, 24, armorRim, 2.0f);

        Vector2[] torso =
        [
            new(c.X - 48f, c.Y - 64f), new(c.X + 48f, c.Y - 64f),
            new(c.X + 34f, c.Y + 26f), new(c.X - 34f, c.Y + 26f)
        ];
        _silhouetteCanvas.DrawColoredPolygon(torso, armorFill);
        for (int i = 0; i < 4; i++) _silhouetteCanvas.DrawLine(torso[i], torso[(i + 1) % 4], armorRim, 2.0f);

        // Left & Right Arms / Weapons + Boots lines
        _silhouetteCanvas.DrawLine(new Vector2(c.X - 48f, c.Y - 56f), new Vector2(c.X - 72f, c.Y + 12f), armorRim, 3.0f);
        _silhouetteCanvas.DrawLine(new Vector2(c.X + 48f, c.Y - 56f), new Vector2(c.X + 72f, c.Y + 12f), armorRim, 3.0f);
        _silhouetteCanvas.DrawLine(new Vector2(c.X - 18f, c.Y + 26f), new Vector2(c.X - 28f, c.Y + 114f), armorRim, 3.5f);
        _silhouetteCanvas.DrawLine(new Vector2(c.X + 18f, c.Y + 26f), new Vector2(c.X + 28f, c.Y + 114f), armorRim, 3.5f);

        // Equipped socket beacons
        var equipCount = Session?.Equipment.EquippedItems.Count ?? 0;
        var font = ThemeDB.FallbackFont;
        if (font != null)
        {
            _silhouetteCanvas.DrawString(font, new Vector2(14, rect.Size.Y - 12), $"Equipped: {equipCount}/10 Slots", HorizontalAlignment.Left, -1, 13, UiDesignTokens.TextMuted);
        }
    }

    private void OnDrawStashGridMatrix()
    {
        var rect = new Rect2(Vector2.Zero, _bagGridCanvas.Size);
        _bagGridCanvas.DrawRect(rect, UiDesignTokens.SurfaceCanvas, true);
        float cellW = rect.Size.X / RuntimeConfig.InventoryWidth;
        float cellH = rect.Size.Y / RuntimeConfig.InventoryHeight;

        for (int gx = 0; gx < RuntimeConfig.InventoryWidth; gx++)
        {
            for (int gy = 0; gy < RuntimeConfig.InventoryHeight; gy++)
            {
                var cell = new Rect2(gx * cellW + 1f, gy * cellH + 1f, cellW - 2f, cellH - 2f);
                _bagGridCanvas.DrawRect(cell, UiDesignTokens.SurfacePanel with { A = 0.85f }, true);
                _bagGridCanvas.DrawRect(cell, UiDesignTokens.BorderSubtle with { A = 0.50f }, false, 1.0f);
            }
        }

        if (Session == null) return;
        foreach (var placed in Session.Inventory.Items)
        {
            var r = new Rect2(
                placed.GridX * cellW + 2f,
                placed.GridY * cellH + 2f,
                placed.Item.BaseItem.Width * cellW - 4f,
                placed.Item.BaseItem.Height * cellH - 4f);
            Color rarityCol = UiDesignTokens.GetRarityColor(placed.Item.Rarity);
            _bagGridCanvas.DrawRect(r, rarityCol with { A = 0.25f }, true);
            _bagGridCanvas.DrawRect(r, rarityCol, false, 2.0f);
        }
        UiDesignTokens.DrawCornerBrackets(_bagGridCanvas, rect, UiDesignTokens.BorderGold, 8f, 1.5f);
    }
}
