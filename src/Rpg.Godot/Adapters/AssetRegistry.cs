using System.Buffers.Binary;
using System.Collections.Concurrent;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Godot;
using Rpg.Content;

namespace Rpg.Godot.Adapters;

public enum AssetCategory
{
    SkillIcon,
    SupportIcon,
    ItemIcon,
    UniqueIcon,
    CombatantSprite,
    Tileset,
    UiFrame,
    AudioSfx
}

public sealed record AssetSlotEntry(string AssetId, AssetCategory Category, string ResPath, string Notes = "");

public sealed record AssetManifest(string Version, IReadOnlyList<AssetSlotEntry> Entries);

/// <summary>
/// Drop-in asset lookup bridge (`res://assets/...`) with automatic procedural fallback when PNG/OGG assets
/// are not yet placed on disk. Safe in headless xUnit (`Engine.GetMainLoop() == null` guard prevents native interop crashes).
/// </summary>
public static class AssetRegistry
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter() }
    };

    private static readonly ConcurrentDictionary<string, Texture2D?> TextureCache = new(StringComparer.OrdinalIgnoreCase);
    private static readonly ConcurrentDictionary<string, AudioStream?> AudioCache = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Set automatically when a Godot scene node enters `_Ready()` so standalone xUnit tests never touch Godot native singletons.</summary>
    public static bool IsGodotRuntimeActive { get; private set; }

    public static void MarkGodotRuntimeActive() => IsGodotRuntimeActive = true;

    public static AssetManifest BuildCanonicalManifest(ContentRegistry catalog)
    {
        var entries = new List<AssetSlotEntry>();

        foreach (string id in catalog.Skills.Keys.OrderBy(k => k, StringComparer.Ordinal))
        {
            entries.Add(new AssetSlotEntry(id, AssetCategory.SkillIcon, $"res://assets/icons/skills/{id}.png", "64x64 Skill Icon"));
        }
        foreach (string id in catalog.Supports.Keys.OrderBy(k => k, StringComparer.Ordinal))
        {
            entries.Add(new AssetSlotEntry(id, AssetCategory.SupportIcon, $"res://assets/icons/supports/{id}.png", "48x48 Support Gem Icon"));
        }
        foreach (string id in catalog.BaseItems.Keys.OrderBy(k => k, StringComparer.Ordinal))
        {
            entries.Add(new AssetSlotEntry(id, AssetCategory.ItemIcon, $"res://assets/icons/items/{id}.png", "Grid/Paper-Doll Base Item Sprite"));
        }
        foreach (string id in catalog.UniqueItems.Keys.OrderBy(k => k, StringComparer.Ordinal))
        {
            entries.Add(new AssetSlotEntry(id, AssetCategory.UniqueIcon, $"res://assets/icons/uniques/{id}.png", "Unique Item Relic Artwork"));
        }

        entries.Add(new AssetSlotEntry("HERO_ASHWALKER", AssetCategory.CombatantSprite, "res://assets/sprites/combatants/HERO_ASHWALKER.png", "Player Ashwalker Sprite / Sheet"));
        foreach (string id in catalog.Monsters.Keys.Concat(catalog.CoreBossExtensions.Keys).Distinct(StringComparer.Ordinal).OrderBy(k => k, StringComparer.Ordinal))
        {
            entries.Add(new AssetSlotEntry(id, AssetCategory.CombatantSprite, $"res://assets/sprites/combatants/{id}.png", "Monster / Boss Sprite or Sheet"));
        }

        foreach (string areaId in new[] { "AR01", "AR02", "AR03", "AR04" })
        {
            entries.Add(new AssetSlotEntry(areaId, AssetCategory.Tileset, $"res://assets/tilesets/tileset_{areaId}.png", "Isometric 2:1 Floor/Prop Tileset"));
        }

        foreach (string uiId in new[] { "UI_FRAME_PANEL", "UI_FRAME_ORNATE", "UI_GLOBE_MASK", "UI_PAPERDOLL_BG" })
        {
            entries.Add(new AssetSlotEntry(uiId, AssetCategory.UiFrame, $"res://assets/ui/{uiId}.png", "Dark-Fantasy UI 9-Slice / Frame Texture"));
        }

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

    public static IReadOnlyList<AssetSlotEntry> BuildProceduralTilesetEntries()
    {
        var entries = new List<AssetSlotEntry>(ProceduralAreaTilesetIds.Length + ProceduralStructuralTileIds.Length);
        foreach (string areaId in ProceduralAreaTilesetIds)
        {
            entries.Add(new AssetSlotEntry(areaId, AssetCategory.Tileset, $"res://assets/tilesets/tileset_{areaId}.png", "Procedural Area Biome Floor Tileset"));
        }
        foreach (string tileId in ProceduralStructuralTileIds)
        {
            entries.Add(new AssetSlotEntry(tileId, AssetCategory.Tileset, $"res://assets/tilesets/tileset_{tileId}.png", "Procedural Structural Tile Texture"));
        }
        return entries;
    }

    public static string ResolveResPath(string assetId)
    {
        if (string.IsNullOrWhiteSpace(assetId)) return string.Empty;
        if (assetId.StartsWith("SKL", StringComparison.OrdinalIgnoreCase)) return $"res://assets/icons/skills/{assetId}.png";
        if (assetId.StartsWith("SUP", StringComparison.OrdinalIgnoreCase)) return $"res://assets/icons/supports/{assetId}.png";
        if (assetId.StartsWith("BASE", StringComparison.OrdinalIgnoreCase)) return $"res://assets/icons/items/{assetId}.png";
        if (assetId.StartsWith("UNI", StringComparison.OrdinalIgnoreCase)) return $"res://assets/icons/uniques/{assetId}.png";
        if (assetId.StartsWith("MON", StringComparison.OrdinalIgnoreCase) ||
            assetId.StartsWith("B", StringComparison.OrdinalIgnoreCase) ||
            assetId.StartsWith("SB", StringComparison.OrdinalIgnoreCase) ||
            assetId.Equals("HERO_ASHWALKER", StringComparison.OrdinalIgnoreCase))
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

    /// <summary>
    /// Safely resolves a Texture2D from `res://assets/...` when inside live Godot runtime;
    /// returns false cleanly in headless xUnit or when drop-in PNG files are not supplied yet.
    /// </summary>
    public static bool TryLoadTexture2D(string assetId, out Texture2D? texture)
    {
        texture = null;
        if (string.IsNullOrWhiteSpace(assetId) || !IsGodotRuntimeActive || Engine.GetMainLoop() == null)
            return false;

        if (TextureCache.TryGetValue(assetId, out var cached))
        {
            texture = cached;
            return texture != null;
        }

        string path = ResolveResPath(assetId);
        Texture2D? loaded = ResourceLoader.Exists(path) ? ResourceLoader.Load<Texture2D>(path) : null;
        if (loaded == null)
        {
            string globalPath = ProjectSettings.GlobalizePath(path);
            if (File.Exists(globalPath))
            {
                var img = Image.LoadFromFile(globalPath);
                if (img != null && !img.IsEmpty())
                {
                    loaded = ImageTexture.CreateFromImage(img);
                }
            }
        }

        TextureCache[assetId] = loaded;
        texture = loaded;
        return texture != null;
    }

    /// <summary>
    /// Safely resolves an AudioStream from `res://assets/audio/...` inside live Godot runtime.
    /// </summary>
    public static bool TryLoadAudioStream(string sfxId, out AudioStream? stream)
    {
        stream = null;
        if (string.IsNullOrWhiteSpace(sfxId) || !IsGodotRuntimeActive || Engine.GetMainLoop() == null)
            return false;

        if (AudioCache.TryGetValue(sfxId, out var cached))
        {
            stream = cached;
            return stream != null;
        }

        string path = ResolveResPath(sfxId);
        AudioStream? loaded = ResourceLoader.Exists(path) ? ResourceLoader.Load<AudioStream>(path) : null;
        if (loaded == null)
        {
            string globalPath = ProjectSettings.GlobalizePath(path);
            if (File.Exists(globalPath))
            {
                loaded = TryLoadWavFromFile(globalPath);
            }
        }

        AudioCache[sfxId] = loaded;
        stream = loaded;
        return stream != null;
    }

    private static AudioStreamWav? TryLoadWavFromFile(string filePath)
    {
        byte[] bytes = File.ReadAllBytes(filePath);
        if (bytes.Length < 44 ||
            Encoding.ASCII.GetString(bytes, 0, 4) != "RIFF" ||
            Encoding.ASCII.GetString(bytes, 8, 4) != "WAVE")
        {
            return null;
        }

        short audioFormat = 0;
        short channels = 1;
        int sampleRate = 22050;
        short bitsPerSample = 16;
        byte[]? pcmData = null;

        int pos = 12;
        while (pos + 8 <= bytes.Length)
        {
            string chunkId = Encoding.ASCII.GetString(bytes, pos, 4);
            int chunkSize = BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(pos + 4, 4));
            int payloadStart = pos + 8;
            if (chunkSize < 0 || payloadStart + chunkSize > bytes.Length) break;

            if (chunkId == "fmt " && chunkSize >= 16)
            {
                audioFormat = BinaryPrimitives.ReadInt16LittleEndian(bytes.AsSpan(payloadStart, 2));
                channels = BinaryPrimitives.ReadInt16LittleEndian(bytes.AsSpan(payloadStart + 2, 2));
                sampleRate = BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(payloadStart + 4, 4));
                bitsPerSample = BinaryPrimitives.ReadInt16LittleEndian(bytes.AsSpan(payloadStart + 14, 2));
            }
            else if (chunkId == "data")
            {
                pcmData = bytes.AsSpan(payloadStart, chunkSize).ToArray();
            }

            pos = payloadStart + chunkSize + (chunkSize & 1);
        }

        if (audioFormat != 1 || pcmData == null || (bitsPerSample != 8 && bitsPerSample != 16))
        {
            return null;
        }

        return new AudioStreamWav
        {
            Format = bitsPerSample == 8 ? AudioStreamWav.FormatEnum.Format8Bits : AudioStreamWav.FormatEnum.Format16Bits,
            MixRate = sampleRate,
            Stereo = channels >= 2,
            Data = pcmData
        };
    }

    public static void ClearCaches()
    {
        IsGodotRuntimeActive = false;
        TextureCache.Clear();
        AudioCache.Clear();
    }

    public static void ExportManifestToDirectory(ContentRegistry catalog, string assetsDir)
    {
        Directory.CreateDirectory(assetsDir);
        string[] folders =
        [
            "icons/skills", "icons/supports", "icons/items", "icons/uniques",
            "sprites/combatants", "tilesets", "ui", "audio"
        ];
        foreach (string sub in folders)
        {
            Directory.CreateDirectory(Path.Combine(assetsDir, sub));
        }

        var manifest = BuildCanonicalManifest(catalog);
        File.WriteAllText(Path.Combine(assetsDir, "asset_manifest.json"), JsonSerializer.Serialize(manifest, JsonOptions));

        var allTilesetEntries = manifest.Entries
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
            "Place PNG sprites/icons and OGG sound files matching `asset_manifest.json` IDs into the corresponding subdirectories.\n" +
            "When an image/audio file is absent, `AssetRegistry` transparently falls back to procedural canvas rendering without runtime errors.\n");
    }
}