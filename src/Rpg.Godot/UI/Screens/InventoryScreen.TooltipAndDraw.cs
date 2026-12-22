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

        if (isEquipped || inSatchel)
        {
            RenderHybridCraftingBench(session, item);
        }
    }

    private void RenderHybridCraftingBench(GameSessionController session, ItemInstance item)
    {
        var benchHdr = new Label { Text = "─── POE CURRENCY & GD COMPONENT BENCH ───" };
        benchHdr.AddThemeColorOverride("font_color", UiDesignTokens.TextAccentGold);
        _tooltipBox.AddChild(benchHdr);

        var orbGrid = new GridContainer { Columns = 2 };
        orbGrid.AddThemeConstantOverride("h_separation", 6);
        orbGrid.AddThemeConstantOverride("v_separation", 4);
        _tooltipBox.AddChild(orbGrid);

        (CurrencyOrbType Orb, string Label)[] orbs =
        [
            (CurrencyOrbType.Transmutation, "Transmute"),
            (CurrencyOrbType.Alteration, "Alter"),
            (CurrencyOrbType.Regal, "Regal"),
            (CurrencyOrbType.Alchemy, "Alch"),
            (CurrencyOrbType.Chaos, "Chaos"),
            (CurrencyOrbType.Exalted, "Exalt")
        ];

        foreach (var (orb, shortLabel) in orbs)
        {
            int count = session.CurrencyStash.GetValueOrDefault(orb, 0);
            var (canApply, _) = HybridCraftingAndComponentSystem.CanApplyOrb(item, orb);
            var btn = new Button
            {
                Text = $"{shortLabel} ({count})",
                Disabled = count <= 0 || !canApply,
                CustomMinimumSize = new Vector2(186, 28),
                ClipText = true,
                FocusMode = FocusModeEnum.None
            };
            UiDesignTokens.ApplyBeveledButtonTheme(
                btn,
                btn.Disabled ? UiDesignTokens.BorderSubtle : UiDesignTokens.TextAccentGold,
                UiDesignTokens.SurfaceCanvas,
                null,
                padX: 4,
                padY: 2);
            var capturedOrb = orb;
            btn.Pressed += () =>
            {
                session.CraftItemWithOrb(item.InstanceId, capturedOrb);
                OnSessionBound(session);
            };
            orbGrid.AddChild(btn);
        }

        var matchingComponents = session.Catalog.Components.Values
            .Where(cmp => HybridCraftingAndComponentSystem.CanAttachComponent(item, cmp))
            .ToList();

        var cmpHdr = new Label { Text = $"GD Components ({item.BaseItem.Slot}):" };
        cmpHdr.AddThemeColorOverride("font_color", UiDesignTokens.BeneficialTeal);
        _tooltipBox.AddChild(cmpHdr);

        if (matchingComponents.Count == 0)
        {
            var noneLbl = new Label { Text = "No components extracted for this slot." };
            noneLbl.AddThemeColorOverride("font_color", UiDesignTokens.TextMuted);
            _tooltipBox.AddChild(noneLbl);
            return;
        }

        var cmpGrid = new GridContainer { Columns = 2 };
        cmpGrid.AddThemeConstantOverride("h_separation", 6);
        cmpGrid.AddThemeConstantOverride("v_separation", 4);
        _tooltipBox.AddChild(cmpGrid);

        foreach (var cmp in matchingComponents)
        {
            int stock = session.ComponentStash.GetValueOrDefault(cmp.Id, 0);
            bool alreadyAttached = string.Equals(item.AttachedComponentId, cmp.Id, StringComparison.Ordinal);
            var cBtn = new Button
            {
                Text = $"{cmp.Name} ({stock})",
                Disabled = stock <= 0 || alreadyAttached,
                CustomMinimumSize = new Vector2(186, 28),
                ClipText = true,
                FocusMode = FocusModeEnum.None
            };
            UiDesignTokens.ApplyBeveledButtonTheme(
                cBtn,
                cBtn.Disabled ? UiDesignTokens.BorderSubtle : UiDesignTokens.BeneficialTeal,
                UiDesignTokens.SurfaceCanvas,
                null,
                padX: 4,
                padY: 2);
            string capturedCmpId = cmp.Id;
            cBtn.Pressed += () =>
            {
                session.AttachComponentToItem(item.InstanceId, capturedCmpId);
                OnSessionBound(session);
            };
            cmpGrid.AddChild(cBtn);
        }
    }

    private void OnDrawPaperDollSilhouette()
    {
        var rect = new Rect2(Vector2.Zero, _silhouetteCanvas.Size);
        _silhouetteCanvas.DrawRect(rect, UiDesignTokens.SurfaceCanvas, true);
        if (AssetRegistry.TryLoadTexture2D("UI_PAPERDOLL_BG", out var bgTex) && bgTex != null)
        {
            _silhouetteCanvas.DrawTextureRect(bgTex, rect, false, new Color(1f, 1f, 1f, 0.38f));
        }
        _silhouetteCanvas.DrawRect(rect, UiDesignTokens.BorderSubtle, false, 1.5f);
        UiDesignTokens.DrawCornerBrackets(_silhouetteCanvas, rect, UiDesignTokens.BorderGold, 12f, 2f);

        var c = rect.Size * 0.5f;
        // Runic Pedestal & Vitruvian Brass Constellation
        _silhouetteCanvas.DrawArc(c, 112f, 0f, MathF.Tau, 48, UiDesignTokens.BorderSubtle with { A = 0.65f }, 1.6f);
        _silhouetteCanvas.DrawArc(c, 86f, 0f, MathF.Tau, 40, UiDesignTokens.BorderGold with { A = 0.60f }, 1.4f);
        for (int s = 0; s < 8; s++)
        {
            float ang = s * MathF.Tau / 8f;
            var dir = new Vector2(MathF.Cos(ang), MathF.Sin(ang));
            _silhouetteCanvas.DrawLine(c + dir * 86f, c + dir * 112f, UiDesignTokens.BorderGold with { A = 0.55f }, 1.5f);
        }

        Color archCol = (Session?.ActiveBuildArchetype ?? "ARCANIST") switch
        {
            "ASSASSIN" => UiDesignTokens.DamageDotViolet,
            "VANGUARD" => UiDesignTokens.ResourceHealth,
            _ => UiDesignTokens.BeneficialTeal
        };
        _silhouetteCanvas.DrawCircle(c, 68f, archCol with { A = 0.18f });
        _silhouetteCanvas.DrawArc(c, 72f, 0f, MathF.Tau, 8, UiDesignTokens.BorderGold, 2.2f);

        if (AssetRegistry.TryLoadTexture2D("HERO_ASHWALKER", out var heroTex) && heroTex != null)
        {
            _silhouetteCanvas.DrawTextureRect(heroTex, new Rect2(c - new Vector2(56, 56), new Vector2(112, 112)), false);
        }

        var equipCount = Session?.Equipment.EquippedItems.Count ?? 0;
        var font = ThemeDB.FallbackFont;
        if (font != null)
        {
            string archLabel = $"{Session?.ActiveBuildArchetype ?? "ASHWALKER"} · Lv.{Session?.Progression.Level ?? 1}";
            _silhouetteCanvas.DrawString(font, new Vector2(12, 24), archLabel, HorizontalAlignment.Center, (int)(rect.Size.X - 24f), 13, UiDesignTokens.TextAccentGold);
            _silhouetteCanvas.DrawString(font, new Vector2(12, rect.Size.Y - 12), $"Equipped: {equipCount}/10 Slots", HorizontalAlignment.Center, (int)(rect.Size.X - 24f), 13, UiDesignTokens.TextMuted);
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
            _bagGridCanvas.DrawRect(r, rarityCol with { A = 0.22f }, true);
            _bagGridCanvas.DrawLine(r.Position + new Vector2(2f, r.Size.Y - 2f), r.Position + new Vector2(r.Size.X - 2f, 2f), rarityCol with { A = 0.14f }, 2.0f);
            string itemAssetId = placed.Item.UniqueId ?? placed.Item.BaseItem.Id;
            if (AssetRegistry.TryLoadTexture2D(itemAssetId, out var cellTex) && cellTex != null)
            {
                float side = Math.Min(r.Size.X, r.Size.Y) - 6f;
                var iconRect = new Rect2(r.Position + (r.Size - new Vector2(side, side)) * 0.5f, new Vector2(side, side));
                _bagGridCanvas.DrawTextureRect(cellTex, iconRect, false);
            }
            _bagGridCanvas.DrawRect(r, rarityCol, false, 2.0f);
        }
        UiDesignTokens.DrawCornerBrackets(_bagGridCanvas, rect, UiDesignTokens.BorderGold, 8f, 1.5f);
    }
}
