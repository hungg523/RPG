using Godot;

namespace Rpg.Godot.UI.Common;

/// <summary>
/// Centralized ARPG enterprise UI design tokens (`17` §8, `22` §6.1, Z-Craft anti-slop discipline).
/// No screen script may hardcode arbitrary colors outside these tokens.
/// </summary>
public static class UiDesignTokens
{
    public const int BaseGridPx = 8;
    public const int MajorGridPx = 32;
    public const int MeterPx = 64;
    public const int SafeMarginPx = 24;

    // Neutral dark stone / obsidian surfaces
    public static readonly Color SurfaceCanvas = new(0.067f, 0.075f, 0.090f, 0.96f);
    public static readonly Color SurfacePanel = new(0.102f, 0.114f, 0.137f, 0.95f);
    public static readonly Color SurfaceElevated = new(0.141f, 0.157f, 0.184f, 0.98f);
    public static readonly Color BorderSubtle = new(0.243f, 0.271f, 0.314f, 0.85f);
    public static readonly Color BorderGold = new(0.769f, 0.620f, 0.318f, 0.90f);

    // Typography tokens
    public static readonly Color TextPrimary = new(0.925f, 0.933f, 0.949f, 1.0f);
    public static readonly Color TextMuted = new(0.608f, 0.639f, 0.690f, 1.0f);
    public static readonly Color TextAccentGold = new(0.898f, 0.753f, 0.431f, 1.0f);

    // Semantic Combat & Resource tokens (`17` §8 / `22` §6.1)
    public static readonly Color ResourceHealth = new(0.690f, 0.173f, 0.180f, 1.0f);
    public static readonly Color ResourceMana = new(0.165f, 0.388f, 0.678f, 1.0f);
    public static readonly Color ResourceEnergyShield = new(0.220f, 0.561f, 0.620f, 1.0f);
    public static readonly Color TelegraphDanger = new(0.851f, 0.306f, 0.157f, 1.0f);
    public static readonly Color BeneficialTeal = new(0.180f, 0.671f, 0.522f, 1.0f);
    public static readonly Color InteractableGold = new(0.953f, 0.890f, 0.651f, 1.0f);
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
    public static readonly Color RarityCommon = new(0.902f, 0.902f, 0.902f, 1.0f);
    public static readonly Color RarityMagic = new(0.294f, 0.545f, 1.000f, 1.0f);
    public static readonly Color RarityRare = new(0.949f, 0.788f, 0.298f, 1.0f);
    public static readonly Color RarityUnique = new(0.902f, 0.494f, 0.133f, 1.0f);

    public static StyleBoxFlat CreatePanelStyle(Color? bg = null, Color? border = null, int cornerRadius = 4, int pad = 12)
    {
        return new StyleBoxFlat
        {
            BgColor = bg ?? SurfacePanel,
            BorderColor = border ?? BorderSubtle,
            BorderWidthBottom = 1,
            BorderWidthLeft = 1,
            BorderWidthRight = 1,
            BorderWidthTop = 1,
            CornerRadiusTopLeft = cornerRadius,
            CornerRadiusTopRight = cornerRadius,
            CornerRadiusBottomLeft = cornerRadius,
            CornerRadiusBottomRight = cornerRadius,
            ContentMarginBottom = pad,
            ContentMarginLeft = pad,
            ContentMarginRight = pad,
            ContentMarginTop = pad
        };
    }
}
