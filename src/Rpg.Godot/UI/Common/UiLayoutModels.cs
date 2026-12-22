using CoreAssets = Rpg.Content.Assets;

namespace Rpg.Godot.UI.Common;

public sealed record UiRectDto(float X, float Y, float Width, float Height);

public sealed record UiWidgetLayoutDto(
    string Name,
    string Path,
    string ControlType,
    UiRectDto Rect,
    bool Visible,
    string RoleNote = "");

public sealed record UiScreenLayoutManifest
{
    public string ScreenId { get; init; } = string.Empty;
    public string ScreenTitle { get; init; } = string.Empty;
    public string ScenePath { get; init; } = string.Empty;
    public int ReferenceWidth { get; init; } = 1920;
    public int ReferenceHeight { get; init; } = 1080;
    public float UiScalePercent { get; init; } = 100f;
    public string ScreenshotScriptPath { get; init; } = "res://src/Rpg.Godot/UI/Common/ui_screenshot_helper.gd";
    public List<UiWidgetLayoutDto> Panels { get; init; } = [];
}

/// <summary>Thin forwarding shim to pure .NET <see cref="CoreAssets.UiLayoutCatalog"/>.</summary>
public static class UiLayoutCatalog
{
    public static string[] CanonicalScreenIds => CoreAssets.UiLayoutCatalog.CanonicalScreenIds;

    public static List<UiScreenLayoutManifest> BuildAllCanonicalManifests(float uiScalePercent = 100f)
        => CoreAssets.UiLayoutCatalog.BuildAllCanonicalManifests(uiScalePercent).Select(Wrap).ToList();

    public static UiScreenLayoutManifest BuildCanonicalManifest(string screenId, float uiScalePercent = 100f)
        => Wrap(CoreAssets.UiLayoutCatalog.BuildCanonicalManifest(screenId, uiScalePercent));

    public static void ExportAllLayoutsToDirectory(string outputDir, float uiScalePercent = 100f)
        => CoreAssets.UiLayoutCatalog.ExportAllLayoutsToDirectory(outputDir, uiScalePercent);

    private static UiScreenLayoutManifest Wrap(CoreAssets.UiScreenLayoutManifest src) => new()
    {
        ScreenId = src.ScreenId,
        ScreenTitle = src.ScreenTitle,
        ScenePath = src.ScenePath,
        ReferenceWidth = src.ReferenceWidth,
        ReferenceHeight = src.ReferenceHeight,
        UiScalePercent = src.UiScalePercent,
        ScreenshotScriptPath = src.ScreenshotScriptPath,
        Panels = src.Panels.Select(p => new UiWidgetLayoutDto(
            p.Name, p.Path, p.ControlType,
            new UiRectDto(p.Rect.X, p.Rect.Y, p.Rect.Width, p.Rect.Height),
            p.Visible, p.RoleNote)).ToList()
    };
}
