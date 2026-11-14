using Godot;
using Rpg.Core.Items;
using Rpg.Core.Stats;

namespace Rpg.Godot.UI.Common;

/// <summary>
/// Centralized ARPG dark-fantasy UI design tokens (`17` §8, `22` §6.1, Z-Craft discipline).
/// Synthesizes weathered forged-iron, aged brass, gilded dark stone, and high-contrast semantic accents.
/// </summary>
public static class UiDesignTokens
{
    public const int BaseGridPx = 8;
    public const int MajorGridPx = 32;
    public const int MeterPx = 64;
    public const int SafeMarginPx = 24;

    // Forged-iron & warm obsidian surfaces
    public static readonly Color SurfaceCanvas = new(0.055f, 0.047f, 0.043f, 0.96f);   // #0E0C0B
    public static readonly Color SurfacePanel = new(0.090f, 0.078f, 0.067f, 0.95f);    // #171411
    public static readonly Color SurfaceElevated = new(0.137f, 0.114f, 0.094f, 0.97f); // #231D18
    public static readonly Color SurfaceHeader = new(0.184f, 0.141f, 0.106f, 0.98f);   // #2F241B
    public static readonly Color SurfaceButtonHover = new(0.220f, 0.173f, 0.125f, 0.98f);
    public static readonly Color SurfaceButtonPressed = new(0.270f, 0.210f, 0.140f, 1.0f);
    public static readonly Color BorderSubtle = new(0.310f, 0.259f, 0.204f, 0.90f);    // #4F4234 weathered bronze
    public static readonly Color BorderGold = new(0.784f, 0.635f, 0.310f, 0.96f);      // #C8A24F aged brass
    public static readonly Color BorderCrimson = new(0.620f, 0.180f, 0.157f, 0.95f);   // #9E2E28 blood wax seal

    // Typography tokens
    public static readonly Color TextPrimary = new(0.929f, 0.906f, 0.859f, 1.0f);      // Warm parchment ivory
    public static readonly Color TextMuted = new(0.620f, 0.580f, 0.525f, 1.0f);        // Tarnished silver-tan
    public static readonly Color TextAccentGold = new(0.910f, 0.765f, 0.416f, 1.0f);   // Antique brass gold
    public static readonly Color DevotionSkyBg = new(0.027f, 0.035f, 0.063f, 0.98f);   // #070910 Celestial devotion sky

    // Semantic Combat & Resource tokens (`17` §8 / `22` §6.1)
    public static readonly Color ResourceHealth = new(0.690f, 0.157f, 0.165f, 1.0f);
    public static readonly Color ResourceMana = new(0.157f, 0.388f, 0.710f, 1.0f);
    public static readonly Color ResourceEnergyShield = new(0.220f, 0.610f, 0.740f, 1.0f);
    public static readonly Color TelegraphDanger = new(0.851f, 0.290f, 0.165f, 1.0f);
    public static readonly Color BeneficialTeal = new(0.180f, 0.690f, 0.540f, 1.0f);
    public static readonly Color InteractableGold = new(0.953f, 0.875f, 0.590f, 1.0f);
    public static readonly Color DamageDotViolet = new(0.678f, 0.420f, 0.882f, 1.0f);

    // Environment & Tileset Palettes (`22` §3 Registry)
    public static (Color Floor, Color Wall, Color Accent, Color Mote) GetTilesetPalette(string tileset)
        => tileset switch
        {
            "fields" => (new(0.145f, 0.137f, 0.129f, 1f), new(0.24f, 0.21f, 0.19f, 1f), new(0.85f, 0.36f, 0.16f, 1f), new(0.68f, 0.62f, 0.56f, 0.40f)),
            "crypt" => (new(0.082f, 0.102f, 0.145f, 1f), new(0.15f, 0.19f, 0.25f, 1f), new(0.18f, 0.52f, 0.34f, 1f), new(0.28f, 0.62f, 0.44f, 0.38f)),
            "keep" => (new(0.165f, 0.173f, 0.196f, 1f), new(0.28f, 0.27f, 0.29f, 1f), new(0.22f, 0.64f, 0.72f, 1f), new(0.75f, 0.24f, 0.22f, 0.45f)),
            "hub" => (new(0.220f, 0.184f, 0.137f, 1f), new(0.34f, 0.28f, 0.20f, 1f), new(0.94f, 0.76f, 0.32f, 1f), new(0.98f, 0.82f, 0.42f, 0.42f)),
            "caldera" => (new(0.157f, 0.114f, 0.102f, 1f), new(0.26f, 0.18f, 0.15f, 1f), new(0.96f, 0.48f, 0.18f, 1f), new(0.98f, 0.65f, 0.25f, 0.45f)),
            _ => (new(0.145f, 0.137f, 0.129f, 1f), new(0.24f, 0.22f, 0.21f, 1f), new(0.85f, 0.36f, 0.16f, 1f), new(0.70f, 0.70f, 0.72f, 0.35f))
        };

    // Rarity colors (`17` §7)
    public static readonly Color RarityCommon = new(0.880f, 0.870f, 0.840f, 1.0f);
    public static readonly Color RarityMagic = new(0.350f, 0.580f, 1.000f, 1.0f);
    public static readonly Color RarityRare = new(0.960f, 0.800f, 0.300f, 1.0f);
    public static readonly Color RarityUnique = new(0.920f, 0.490f, 0.160f, 1.0f);

    public static Color GetRarityColor(ItemRarity rarity) => rarity switch
    {
        ItemRarity.Magic => RarityMagic,
        ItemRarity.Rare => RarityRare,
        ItemRarity.Unique => RarityUnique,
        _ => RarityCommon
    };

    public static Color GetDamageTypeColor(DamageType dt) => dt switch
    {
        DamageType.Fire => new(0.94f, 0.42f, 0.18f, 1f),
        DamageType.Cold => new(0.35f, 0.75f, 0.96f, 1f),
        DamageType.Lightning => new(0.95f, 0.85f, 0.28f, 1f),
        DamageType.Acid => new(0.30f, 0.80f, 0.40f, 1f),
        DamageType.Chaos => new(0.68f, 0.42f, 0.90f, 1f),
        _ => new(0.80f, 0.76f, 0.70f, 1f)
    };

    public static StyleBoxFlat CreatePanelStyle(Color? bg = null, Color? border = null, int cornerRadius = 3, int pad = 10)
    {
        return new StyleBoxFlat
        {
            BgColor = bg ?? SurfacePanel,
            BorderColor = border ?? BorderSubtle,
            BorderWidthBottom = 2,
            BorderWidthLeft = 2,
            BorderWidthRight = 2,
            BorderWidthTop = 2,
            CornerRadiusTopLeft = cornerRadius,
            CornerRadiusTopRight = cornerRadius,
            CornerRadiusBottomLeft = cornerRadius,
            CornerRadiusBottomRight = cornerRadius,
            ContentMarginBottom = pad,
            ContentMarginLeft = pad,
            ContentMarginRight = pad,
            ContentMarginTop = pad,
            ShadowColor = new Color(0f, 0f, 0f, 0.45f),
            ShadowSize = 2
        };
    }

    public static StyleBoxFlat CreateOrnatePanelStyle(Color? bg = null, Color? border = null, int pad = 10)
    {
        var style = CreatePanelStyle(bg ?? SurfaceElevated, border ?? BorderGold, cornerRadius: 3, pad: pad);
        style.BorderWidthTop = 3;
        return style;
    }

    public static StyleBoxFlat CreateButtonStyle(Color? border = null, Color? bg = null, int padX = 10, int padY = 5)
    {
        return new StyleBoxFlat
        {
            BgColor = bg ?? SurfaceHeader,
            BorderColor = border ?? BorderSubtle,
            BorderWidthBottom = 2,
            BorderWidthLeft = 1,
            BorderWidthRight = 1,
            BorderWidthTop = 1,
            CornerRadiusTopLeft = 2,
            CornerRadiusTopRight = 2,
            CornerRadiusBottomLeft = 2,
            CornerRadiusBottomRight = 2,
            ContentMarginLeft = padX,
            ContentMarginRight = padX,
            ContentMarginTop = padY,
            ContentMarginBottom = padY
        };
    }

    public static void ApplyBeveledButtonTheme(Button btn, Color? border = null, Color? bg = null, Color? textColor = null, int padX = 10, int padY = 5)
    {
        btn.AddThemeStyleboxOverride("normal", CreateButtonStyle(border ?? BorderSubtle, bg ?? SurfaceHeader, padX, padY));
        btn.AddThemeStyleboxOverride("hover", CreateButtonStyle(border ?? BorderGold, SurfaceButtonHover, padX, padY));
        btn.AddThemeStyleboxOverride("pressed", CreateButtonStyle(BorderGold, SurfaceButtonPressed, padX, padY));
        btn.AddThemeStyleboxOverride("disabled", CreateButtonStyle(BorderSubtle with { A = 0.45f }, SurfaceCanvas, padX, padY));
        btn.AddThemeColorOverride("font_color", textColor ?? TextPrimary);
        btn.AddThemeColorOverride("font_hover_color", TextAccentGold);
        btn.AddThemeColorOverride("font_pressed_color", InteractableGold);
        btn.AddThemeColorOverride("font_disabled_color", TextMuted with { A = 0.55f });
    }

    public static void ApplyResourceBarStyle(ProgressBar bar, Color fill, Color? border = null)
    {
        bar.ShowPercentage = false;
        bar.AddThemeStyleboxOverride("background", CreatePanelStyle(SurfaceCanvas, border ?? BorderSubtle, 2, 1));
        bar.AddThemeStyleboxOverride("fill", new StyleBoxFlat
        {
            BgColor = fill,
            BorderColor = fill.Lightened(0.25f),
            BorderWidthTop = 1,
            CornerRadiusTopLeft = 1,
            CornerRadiusTopRight = 1,
            CornerRadiusBottomLeft = 1,
            CornerRadiusBottomRight = 1
        });
    }

    public static void DrawCornerBrackets(CanvasItem canvas, Rect2 rect, Color color, float arm = 10f, float thickness = 2f)
    {
        float x0 = rect.Position.X;
        float y0 = rect.Position.Y;
        float x1 = x0 + rect.Size.X;
        float y1 = y0 + rect.Size.Y;

        canvas.DrawLine(new Vector2(x0, y0), new Vector2(x0 + arm, y0), color, thickness);
        canvas.DrawLine(new Vector2(x0, y0), new Vector2(x0, y0 + arm), color, thickness);

        canvas.DrawLine(new Vector2(x1, y0), new Vector2(x1 - arm, y0), color, thickness);
        canvas.DrawLine(new Vector2(x1, y0), new Vector2(x1, y0 + arm), color, thickness);

        canvas.DrawLine(new Vector2(x0, y1), new Vector2(x0 + arm, y1), color, thickness);
        canvas.DrawLine(new Vector2(x0, y1), new Vector2(x0, y1 - arm), color, thickness);

        canvas.DrawLine(new Vector2(x1, y1), new Vector2(x1 - arm, y1), color, thickness);
        canvas.DrawLine(new Vector2(x1, y1), new Vector2(x1, y1 - arm), color, thickness);
    }
}
