using Godot;
using Rpg.Core.Common;
using Rpg.Core.Items;
using Rpg.Godot.Adapters;
using Rpg.Godot.UI.Common;

namespace Rpg.Godot.UI.Screens;

public partial class InventoryScreen : UiScreenBase
{
    public override string ScreenId => "Inventory";
    public event Action? CloseRequested;

    private VBoxContainer _equipList = null!;
    private GridContainer _bagGrid = null!;
    private VBoxContainer _overflowList = null!;
    private VBoxContainer _tooltipBox = null!;
    private CheckBox _compareToggle = null!;

    protected override void BuildScreenUi()
    {
        var bg = new ColorRect { Color = new Color(0.03f, 0.035f, 0.045f, 0.88f) };
        bg.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(bg);

        var equipPanel = new PanelContainer { Name = "EquipmentSlotsPanel", Position = new Vector2(80, 120), Size = new Vector2(620, 820) };
        equipPanel.AddThemeStyleboxOverride("panel", UiDesignTokens.CreatePanelStyle());
        AddChild(equipPanel);
        _equipList = new VBoxContainer();
        equipPanel.AddChild(_equipList);

        var gridPanel = new PanelContainer { Name = "InventoryGridPanel", Position = new Vector2(740, 120), Size = new Vector2(740, 620) };
        gridPanel.AddThemeStyleboxOverride("panel", UiDesignTokens.CreatePanelStyle());
        AddChild(gridPanel);
        var gStack = new VBoxContainer();
        gridPanel.AddChild(gStack);
        gStack.AddChild(new Label { Text = "INVENTORY (12 × 8 Grid)" });
        _bagGrid = new GridContainer { Columns = RuntimeConfig.InventoryWidth };
        gStack.AddChild(_bagGrid);

        var overflowPanel = new PanelContainer { Name = "OverflowTray", Position = new Vector2(740, 760), Size = new Vector2(740, 180) };
        overflowPanel.AddThemeStyleboxOverride("panel", UiDesignTokens.CreatePanelStyle(UiDesignTokens.SurfaceElevated, UiDesignTokens.TelegraphDanger));
        AddChild(overflowPanel);
        _overflowList = new VBoxContainer();
        overflowPanel.AddChild(_overflowList);

        var tipPanel = new PanelContainer { Name = "TooltipPreviewPanel", Position = new Vector2(1500, 120), Size = new Vector2(380, 560) };
        tipPanel.AddThemeStyleboxOverride("panel", UiDesignTokens.CreatePanelStyle(UiDesignTokens.SurfaceElevated, UiDesignTokens.BorderGold));
        AddChild(tipPanel);
        var tipStack = new VBoxContainer();
        tipPanel.AddChild(tipStack);
        _compareToggle = new CheckBox { Text = "Compare with Equipped (Alt)", ButtonPressed = true };
        tipStack.AddChild(_compareToggle);
        _tooltipBox = new VBoxContainer();
        tipStack.AddChild(_tooltipBox);

        var closeBtn = new Button { Text = "Close [ESC / I]", Position = new Vector2(80, 64), Size = new Vector2(160, 40) };
        closeBtn.Pressed += () => CloseRequested?.Invoke();
        AddChild(closeBtn);
    }

    protected override void OnSessionBound(GameSessionController session)
    {
        foreach (var c in _equipList.GetChildren()) c.QueueFree();
        _equipList.AddChild(new Label { Text = "EQUIPPED GEAR (10 Canonical Slots)" });
        foreach (ItemSlot slot in Enum.GetValues<ItemSlot>())
        {
            var equipped = session.Equipment.GetEquipped(slot);
            string desc = equipped != null ? $"{slot}: {equipped.DisplayName} [{equipped.Rarity}]" : $"{slot}: (Empty)";
            var btn = new Button { Text = desc, Alignment = HorizontalAlignment.Left };
            if (equipped != null)
            {
                btn.Pressed += () => RenderTooltip(session, equipped);
            }
            _equipList.AddChild(btn);
        }

        foreach (var c in _bagGrid.GetChildren()) c.QueueFree();
        foreach (var placed in session.Inventory.Items)
        {
            var btn = new Button
            {
                Text = $"{placed.Item.DisplayName}\n[{placed.Item.BaseItem.Width}x{placed.Item.BaseItem.Height}]",
                CustomMinimumSize = new Vector2(112, 54)
            };
            btn.Pressed += () => RenderTooltip(session, placed.Item);
            _bagGrid.AddChild(btn);
        }

        foreach (var c in _overflowList.GetChildren()) c.QueueFree();
        _overflowList.AddChild(new Label { Text = $"Overflow Buffer ({session.Inventory.OverflowItems.Count} pending pickups):" });
        foreach (var ov in session.Inventory.OverflowItems)
        {
            _overflowList.AddChild(new Label { Text = $"- {ov.DisplayName} (ilvl {ov.ItemLevel})" });
        }

        var firstItem = session.Inventory.Items.FirstOrDefault()?.Item ?? session.Equipment.EquippedItems.Values.FirstOrDefault();
        if (firstItem != null) RenderTooltip(session, firstItem);
    }

    private void RenderTooltip(GameSessionController session, ItemInstance item)
    {
        foreach (var c in _tooltipBox.GetChildren()) c.QueueFree();
        var equipped = _compareToggle.ButtonPressed ? session.Equipment.GetEquipped(item.BaseItem.Slot) : null;
        var model = TooltipBuilder.BuildItemTooltip(item, equipped, session.Player);

        var t = new Label { Text = model.Title };
        t.AddThemeColorOverride("font_color", UiDesignTokens.TextAccentGold);
        _tooltipBox.AddChild(t);
        _tooltipBox.AddChild(new Label { Text = model.Subtitle });

        foreach (var line in model.Lines)
        {
            _tooltipBox.AddChild(new Label { Text = line.Text });
        }

        if (model.CompareDiffLines.Count > 0)
        {
            _tooltipBox.AddChild(new Label { Text = "--- Stat Compare ---" });
            foreach (var diff in model.CompareDiffLines)
            {
                _tooltipBox.AddChild(new Label { Text = diff.Text });
            }
        }
    }
}
