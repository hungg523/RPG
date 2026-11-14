using Godot;
using Rpg.Core.Common;
using Rpg.Core.Items;
using Rpg.Godot.Adapters;
using Rpg.Godot.UI.Common;
using Rpg.Godot.World;

namespace Rpg.Godot.UI.Screens;

public partial class InventoryScreen : UiScreenBase
{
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
        if (AssetRegistry.TryLoadTexture2D("UI_PAPERDOLL_BG", out var bgTex) && bgTex != null)
        {
            _silhouetteCanvas.DrawTextureRect(bgTex, rect, false, new Color(1f, 1f, 1f, 0.28f));
        }
        _silhouetteCanvas.DrawRect(rect, UiDesignTokens.BorderSubtle, false, 1.5f);
        UiDesignTokens.DrawCornerBrackets(_silhouetteCanvas, rect, UiDesignTokens.BorderGold, 12f, 2f);

        var c = rect.Size * 0.5f;
        // Vitruvian brass circles
        _silhouetteCanvas.DrawArc(c, 108f, 0f, MathF.Tau, 48, UiDesignTokens.BorderSubtle with { A = 0.55f }, 1.5f);
        _silhouetteCanvas.DrawArc(c, 78f, 0f, MathF.Tau, 40, UiDesignTokens.BorderGold with { A = 0.45f }, 1.2f);

        if (AssetRegistry.TryLoadTexture2D("HERO_ASHWALKER", out var heroTex) && heroTex != null)
        {
            _silhouetteCanvas.DrawTextureRect(heroTex, new Rect2(c - new Vector2(44, 44), new Vector2(88, 88)), false);
        }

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
            string itemAssetId = placed.Item.UniqueId ?? placed.Item.BaseItem.Id;
            if (AssetRegistry.TryLoadTexture2D(itemAssetId, out var cellTex) && cellTex != null)
            {
                _bagGridCanvas.DrawTextureRect(cellTex, r.Grow(-4f), false);
            }
            _bagGridCanvas.DrawRect(r, rarityCol, false, 2.0f);
        }
        UiDesignTokens.DrawCornerBrackets(_bagGridCanvas, rect, UiDesignTokens.BorderGold, 8f, 1.5f);
    }
}
