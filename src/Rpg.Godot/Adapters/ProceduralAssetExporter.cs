using Rpg.Content;
using CoreAssets = Rpg.Content.Assets;

namespace Rpg.Godot.Adapters;

/// <summary>Thin forwarding shim to pure .NET <see cref="CoreAssets.ProceduralAssetExporter"/>.</summary>
public static class ProceduralAssetExporter
{
    public static void ExportAllAssets(ContentRegistry catalog, string assetsDir, bool overwriteExisting = false)
        => CoreAssets.ProceduralAssetExporter.ExportAllAssets(catalog, assetsDir, overwriteExisting);

    public static void ExportProceduralTilesets(string assetsDir, bool overwriteExisting = false)
        => CoreAssets.ProceduralAssetExporter.ExportProceduralTilesets(assetsDir, overwriteExisting);
}
