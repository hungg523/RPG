using System.Text.Json;
using System.Text.Json.Serialization;

namespace Rpg.Content.Assets;

public enum AssetCategory
{
    SkillIcon,
    SupportIcon,
    ItemIcon,
    UniqueIcon,
    ComponentIcon,
    CurrencyIcon,
    CombatantSprite,
    NpcSprite,
    PortraitSprite,
    PropSprite,
    SpriteSheet,
    Tileset,
    UiFrame,
    AudioSfx
}

public sealed record AssetSlotEntry(string AssetId, AssetCategory Category, string ResPath, string Notes = "");

public sealed record AssetManifest(string Version, IReadOnlyList<AssetSlotEntry> Entries);

/// <summary>
/// Pure .NET asset manifest builder and path resolver decoupled from Godot runtime types.
/// Always invokes <see cref="ProceduralAssetExporter"/> with <c>overwriteExisting: false</c>
/// so curated artwork under <c>assets/</c> is never overwritten by procedural fallbacks.
/// </summary>
public static class AssetManifestBuilder
{
    public static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter() }
    };

    public static readonly string[] ProceduralAreaTilesetIds =
    [
        "AR05", "AR06", "AR07", "AR08", "AR09",
        "AR10", "AR11", "AR12", "AR13", "AR14"
    ];

    public static readonly string[] ProceduralStructuralTileIds =
    [
        "TILE_FLOOR_ALT_FIELDS", "TILE_FLOOR_ALT_CRYPT", "TILE_FLOOR_ALT_KEEP",
        "TILE_WALL_STONE", "TILE_WALL_BRICK", "TILE_SECRET_WALL",
        "TILE_BRIDGE", "TILE_WATER", "TILE_BOSS_DOOR", "TILE_SHRINE"
    ];

    private static readonly string[] ExtraHeroCombatantIds =
    [
        "HERO_ARCANIST", "HERO_ASHWALKER_FEMALE", "HERO_ASHWALKER_MALE",
        "HERO_ASSASSIN", "HERO_VANGUARD"
    ];

    private static readonly string[] ExtraNpcSpriteIds =
    [
        "NPC_ASSAYER", "NPC_CORVIN", "NPC_ODVAR", "NPC_ROOK", "NPC_SMITH"
    ];

    private static readonly string[] PropSpriteIds =
    [
        "PROP_CRUCIBLE", "PROP_FLAME_VEIN", "PROP_PORTAL_LOCKED", "PROP_PORTAL_OPEN",
        "PROP_RESONANCE_DIAL", "PROP_SHRINE", "PROP_SPIRE_GATE", "PROP_STASH_CHEST",
        "PROP_TREASURE", "PROP_WAYPOINT", "PROP_WELLSPRING"
    ];

    private static readonly string[] HeroSheetIds =
    [
        "HERO_ARCANIST_SHEET", "HERO_ASHWALKER_FEMALE_SHEET", "HERO_ASHWALKER_MALE_SHEET",
        "HERO_ASSASSIN_SHEET", "HERO_VANGUARD_SHEET"
    ];

    private static readonly string[] CurrencyIconIds =
    [
        "Alchemy", "Alteration", "Chaos", "Exalted", "FlameCrystal",
        "FlameDust", "FlameSand", "Regal", "SovereignFlameCore", "Transmutation"
    ];

    private static readonly string[] ExtraUiAssetRelPaths =
    [
        "icons/ui/FLASK_LIFE.png",
        "icons/ui/FLASK_MANA.png",
        "ui/UI_WORLD_ATLAS_MAP.png"
    ];

    /// <summary>Builds the original 88-entry canonical manifest preserved for procedural fallback tests.</summary>
    public static AssetManifest BuildCanonicalManifest(ContentRegistry catalog)
    {
        var entries = new List<AssetSlotEntry>(88);

        foreach (string id in catalog.Skills.Keys.OrderBy(k => k, StringComparer.Ordinal))
            entries.Add(new AssetSlotEntry(id, AssetCategory.SkillIcon, $"res://assets/icons/skills/{id}.png", "64x64 Skill Icon"));
        foreach (string id in catalog.Supports.Keys.OrderBy(k => k, StringComparer.Ordinal))
            entries.Add(new AssetSlotEntry(id, AssetCategory.SupportIcon, $"res://assets/icons/supports/{id}.png", "48x48 Support Gem Icon"));
        foreach (string id in catalog.BaseItems.Keys.OrderBy(k => k, StringComparer.Ordinal))
            entries.Add(new AssetSlotEntry(id, AssetCategory.ItemIcon, $"res://assets/icons/items/{id}.png", "Grid/Paper-Doll Base Item Sprite"));
        foreach (string id in catalog.UniqueItems.Keys.OrderBy(k => k, StringComparer.Ordinal))
            entries.Add(new AssetSlotEntry(id, AssetCategory.UniqueIcon, $"res://assets/icons/uniques/{id}.png", "Unique Item Relic Artwork"));

        entries.Add(new AssetSlotEntry("HERO_ASHWALKER", AssetCategory.CombatantSprite, "res://assets/sprites/combatants/HERO_ASHWALKER.png", "Player Ashwalker Sprite / Sheet"));
        foreach (string id in catalog.Monsters.Keys.Distinct(StringComparer.Ordinal).OrderBy(k => k, StringComparer.Ordinal))
            entries.Add(new AssetSlotEntry(id, AssetCategory.CombatantSprite, $"res://assets/sprites/combatants/{id}.png", "Monster / Boss Sprite or Sheet"));

        foreach (string areaId in new[] { "AR01", "AR02", "AR03", "AR04" })
            entries.Add(new AssetSlotEntry(areaId, AssetCategory.Tileset, $"res://assets/tilesets/tileset_{areaId}.png", "Isometric 2:1 Floor/Prop Tileset"));

        foreach (string uiId in new[] { "UI_FRAME_PANEL", "UI_FRAME_ORNATE", "UI_GLOBE_MASK", "UI_PAPERDOLL_BG" })
            entries.Add(new AssetSlotEntry(uiId, AssetCategory.UiFrame, $"res://assets/ui/{uiId}.png", "Dark-Fantasy UI 9-Slice / Frame Texture"));

        foreach (string sfxId in new[]
        {
            "SFX_HIT_PHYS", "SFX_HIT_CRIT", "SFX_SKILL_CAST", "SFX_LOOT_DROP",
            "SFX_LOOT_PICKUP", "SFX_EQUIP", "SFX_BOSS_PHASE", "SFX_LEVEL_UP"
        })
        {
            entries.Add(new AssetSlotEntry(sfxId, AssetCategory.AudioSfx, $"res://assets/audio/{sfxId}.wav", "Gameplay Audio Effect (.wav PCM)"));
        }

        return new AssetManifest("1.0", entries);
    }

    /// <summary>Builds the complete asset manifest covering every shipped asset directory.</summary>
    public static AssetManifest BuildFullAssetManifest(ContentRegistry catalog)
    {
        var entries = BuildCanonicalManifest(catalog).Entries.ToList();
        var seen = new HashSet<string>(entries.Select(e => e.ResPath), StringComparer.OrdinalIgnoreCase);

        void AddUnique(string id, AssetCategory category, string resPath, string notes)
        {
            if (seen.Add(resPath))
                entries.Add(new AssetSlotEntry(id, category, resPath, notes));
        }

        foreach (string id in catalog.Components.Keys.OrderBy(k => k, StringComparer.Ordinal))
            AddUnique(id, AssetCategory.ComponentIcon, $"res://assets/icons/components/{id}.png", "Socketable Component Icon");
        foreach (string cur in CurrencyIconIds)
            AddUnique(cur, AssetCategory.CurrencyIcon, $"res://assets/icons/currencies/{cur}.png", "Currency Icon");
        foreach (string hero in ExtraHeroCombatantIds)
            AddUnique(hero, AssetCategory.CombatantSprite, $"res://assets/sprites/combatants/{hero}.png", "Playable Archetype Sprite");
        foreach (string npc in ExtraNpcSpriteIds)
            AddUnique(npc, AssetCategory.NpcSprite, $"res://assets/sprites/npcs/{npc}.png", "Hub/Story NPC Sprite");
        foreach (string monId in catalog.Monsters.Keys.Distinct(StringComparer.Ordinal).OrderBy(k => k, StringComparer.Ordinal))
            AddUnique($"PORTRAIT_{monId}", AssetCategory.PortraitSprite, $"res://assets/sprites/portraits/{monId}.png", "Enemy Portrait");
        foreach (string prop in PropSpriteIds)
            AddUnique(prop, AssetCategory.PropSprite, $"res://assets/sprites/props/{prop}.png", "Interactive World Prop Sprite");
        foreach (string sheet in HeroSheetIds)
            AddUnique(sheet, AssetCategory.SpriteSheet, $"res://assets/sprites/sheets/{sheet}.png", "Hero Directional Sprite Sheet");
        foreach (var tile in BuildProceduralTilesetEntries())
            AddUnique(tile.AssetId, tile.Category, tile.ResPath, tile.Notes);
        foreach (string rel in ExtraUiAssetRelPaths)
            AddUnique(Path.GetFileNameWithoutExtension(rel), AssetCategory.UiFrame, $"res://assets/{rel}", "UI Artwork / Atlas");

        return new AssetManifest("2.0", entries);
    }

    public static IReadOnlyList<AssetSlotEntry> BuildProceduralTilesetEntries()
    {
        var entries = new List<AssetSlotEntry>(ProceduralAreaTilesetIds.Length + ProceduralStructuralTileIds.Length);
        foreach (string areaId in ProceduralAreaTilesetIds)
            entries.Add(new AssetSlotEntry(areaId, AssetCategory.Tileset, $"res://assets/tilesets/tileset_{areaId}.png", "Procedural Area Biome Floor Tileset"));
        foreach (string tileId in ProceduralStructuralTileIds)
            entries.Add(new AssetSlotEntry(tileId, AssetCategory.Tileset, $"res://assets/tilesets/tileset_{tileId}.png", "Procedural Structural Tile Texture"));
        return entries;
    }

    public static string ResolveResPath(string assetId)
    {
        if (string.IsNullOrWhiteSpace(assetId)) return string.Empty;
        if (assetId.StartsWith("SKL", StringComparison.OrdinalIgnoreCase)) return $"res://assets/icons/skills/{assetId}.png";
        if (assetId.StartsWith("SUP", StringComparison.OrdinalIgnoreCase)) return $"res://assets/icons/supports/{assetId}.png";
        if (assetId.StartsWith("BASE", StringComparison.OrdinalIgnoreCase)) return $"res://assets/icons/items/{assetId}.png";
        if (assetId.StartsWith("UNI", StringComparison.OrdinalIgnoreCase)) return $"res://assets/icons/uniques/{assetId}.png";
        if (assetId.StartsWith("CMP", StringComparison.OrdinalIgnoreCase)) return $"res://assets/icons/components/{assetId}.png";
        if (assetId.StartsWith("NPC_", StringComparison.OrdinalIgnoreCase)) return $"res://assets/sprites/npcs/{assetId}.png";
        if (assetId.StartsWith("PROP_", StringComparison.OrdinalIgnoreCase)) return $"res://assets/sprites/props/{assetId}.png";
        if (assetId.StartsWith("MON", StringComparison.OrdinalIgnoreCase) ||
            assetId.StartsWith("B", StringComparison.OrdinalIgnoreCase) ||
            assetId.StartsWith("SB", StringComparison.OrdinalIgnoreCase) ||
            assetId.StartsWith("HERO_", StringComparison.OrdinalIgnoreCase))
        {
            return $"res://assets/sprites/combatants/{assetId}.png";
        }
        if (assetId.StartsWith("AR", StringComparison.OrdinalIgnoreCase) ||
            assetId.StartsWith("TILE_", StringComparison.OrdinalIgnoreCase))
        {
            return $"res://assets/tilesets/tileset_{assetId}.png";
        }
        if (assetId.StartsWith("UI_", StringComparison.OrdinalIgnoreCase)) return $"res://assets/ui/{assetId}.png";
        if (assetId.StartsWith("SFX_", StringComparison.OrdinalIgnoreCase)) return $"res://assets/audio/{assetId}.wav";
        return $"res://assets/{assetId}.png";
    }

    public static void ExportManifestToDirectory(ContentRegistry catalog, string assetsDir)
    {
        Directory.CreateDirectory(assetsDir);
        string[] folders =
        [
            "icons/skills", "icons/supports", "icons/items", "icons/uniques",
            "icons/components", "icons/currencies", "icons/ui",
            "sprites/combatants", "sprites/npcs", "sprites/portraits", "sprites/props", "sprites/sheets",
            "tilesets", "ui", "audio"
        ];
        foreach (string sub in folders)
            Directory.CreateDirectory(Path.Combine(assetsDir, sub));

        var canonical = BuildCanonicalManifest(catalog);
        var fullManifest = BuildFullAssetManifest(catalog);
        File.WriteAllText(Path.Combine(assetsDir, "asset_manifest.json"), JsonSerializer.Serialize(fullManifest, JsonOptions));

        var allTilesetEntries = canonical.Entries
            .Where(e => e.Category == AssetCategory.Tileset)
            .Concat(BuildProceduralTilesetEntries())
            .ToList();
        var tilesetManifest = new AssetManifest("1.0-tilesets", allTilesetEntries);
        File.WriteAllText(Path.Combine(assetsDir, "tilesets", "tileset_manifest.json"), JsonSerializer.Serialize(tilesetManifest, JsonOptions));

        ProceduralAssetExporter.ExportAllAssets(catalog, assetsDir, overwriteExisting: false);
        ProceduralAssetExporter.ExportProceduralTilesets(assetsDir, overwriteExisting: false);
        File.WriteAllText(
            Path.Combine(assetsDir, "README_ASSETS.md"),
            "# Drop-In Asset Pipeline\n\n" +
            "Place PNG sprites/icons and WAV sound files matching `asset_manifest.json` IDs into the corresponding subdirectories.\n" +
            "Procedural exports default to `overwriteExisting: false` so curated original artwork is never overwritten.\n");
    }
}
