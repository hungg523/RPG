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
    private Label _eqHdr = null!;
    private Label _bagHdr = null!;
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
        var tipScroll = new ScrollContainer
        {
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled
        };
        tipStack.AddChild(tipScroll);
        _tooltipBox = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        _tooltipBox.AddThemeConstantOverride("separation", 4);
        tipScroll.AddChild(_tooltipBox);

        // Right-Docked Paper-Doll Equipment Panel (`X=1120..1888, Y=84..520`)
        var equipPanel = new PanelContainer { Name = "EquipmentSlotsPanel", Position = new Vector2(1120, 84), Size = new Vector2(768, 436) };
        equipPanel.AddThemeStyleboxOverride("panel", UiDesignTokens.CreateOrnatePanelStyle(UiDesignTokens.SurfacePanel, UiDesignTokens.BorderGold, 10));
        AddChild(equipPanel);
        var eqOuter = new VBoxContainer();
        eqOuter.AddThemeConstantOverride("separation", 8);
        equipPanel.AddChild(eqOuter);
        _eqHdr = new Label { Text = "PAPER-DOLL EQUIPMENT (10 SLOTS) — SET I / II" };
        _eqHdr.AddThemeColorOverride("font_color", UiDesignTokens.TextAccentGold);
        eqOuter.AddChild(_eqHdr);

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
        _bagHdr = new Label { Text = "CARAVAN SATCHEL & STASH GRID (12 × 8)" };
        _bagHdr.AddThemeColorOverride("font_color", UiDesignTokens.TextAccentGold);
        bagHdrRow.AddChild(_bagHdr);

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
        _eqHdr.Text = Loc.Key("loc.ui.inv.paperdoll");
        _bagHdr.Text = Loc.Key("loc.ui.inv.satchel");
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
                Text = string.Empty,
                CustomMinimumSize = new Vector2(296, 46),
                ClipText = true,
                Alignment = HorizontalAlignment.Left,
                FocusMode = FocusModeEnum.None
            };
            UiDesignTokens.ApplyBeveledButtonTheme(btn, rCol, UiDesignTokens.SurfaceElevated, rCol, padX: 5, padY: 2);
            string itemAssetId = capturedPlaced.Item.UniqueId ?? capturedPlaced.Item.BaseItem.Id;
            Texture2D? itemTex = AssetRegistry.TryLoadTexture2D(itemAssetId, out var tex) ? tex : null;
            AddButtonIconAndText(btn, itemTex, $"{capturedPlaced.Item.DisplayName} [{capturedPlaced.Item.BaseItem.Width}x{capturedPlaced.Item.BaseItem.Height}]", rCol, 28, 12, wrap: true);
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
            var btn = new Button
            {
                Text = equipped == null ? $"[{slot}]\n(Empty Slot)" : string.Empty,
                Alignment = HorizontalAlignment.Left,
                CustomMinimumSize = new Vector2(232, 64),
                ClipText = true,
                FocusMode = FocusModeEnum.None
            };
            UiDesignTokens.ApplyBeveledButtonTheme(btn, border, UiDesignTokens.SurfaceCanvas, textCol, padX: 4, padY: 2);
            if (equipped != null)
            {
                Texture2D? eqTex = AssetRegistry.TryLoadTexture2D(equipped.UniqueId ?? equipped.BaseItem.Id, out var loadedTex) ? loadedTex : null;
                AddButtonIconAndText(btn, eqTex, $"[{slot}] {equipped.Rarity} · ilvl {equipped.ItemLevel}\n{equipped.DisplayName}", textCol, 26, 11, wrap: true);
            }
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

    private static void AddButtonIconAndText(Button btn, Texture2D? tex, string text, Color color, int iconSide, int fontSize, bool wrap)
    {
        var row = new HBoxContainer { Position = new Vector2(6, 4), Size = btn.CustomMinimumSize - new Vector2(12, 8), MouseFilter = MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", 6);
        if (tex != null)
            row.AddChild(new TextureRect { Texture = tex, CustomMinimumSize = new Vector2(iconSide, iconSide), SizeFlagsVertical = SizeFlags.ShrinkCenter, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, MouseFilter = MouseFilterEnum.Ignore });
        var lbl = new Label
        {
            Text = text,
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            SizeFlagsVertical = SizeFlags.ExpandFill,
            VerticalAlignment = VerticalAlignment.Center,
            AutowrapMode = wrap ? TextServer.AutowrapMode.Word : TextServer.AutowrapMode.Off,
            ClipText = true,
            MouseFilter = MouseFilterEnum.Ignore
        };
        lbl.AddThemeFontSizeOverride("font_size", fontSize);
        lbl.AddThemeColorOverride("font_color", color);
        row.AddChild(lbl);
        btn.AddChild(row);
    }
}
