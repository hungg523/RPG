using System.Buffers.Binary;
using System.Collections.Concurrent;
using System.Text;
using Godot;
using Rpg.Content;
using CoreAssets = Rpg.Content.Assets;

namespace Rpg.Godot.Adapters;

public enum AssetCategory
{
    SkillIcon = CoreAssets.AssetCategory.SkillIcon,
    SupportIcon = CoreAssets.AssetCategory.SupportIcon,
    ItemIcon = CoreAssets.AssetCategory.ItemIcon,
    UniqueIcon = CoreAssets.AssetCategory.UniqueIcon,
    ComponentIcon = CoreAssets.AssetCategory.ComponentIcon,
    CurrencyIcon = CoreAssets.AssetCategory.CurrencyIcon,
    CombatantSprite = CoreAssets.AssetCategory.CombatantSprite,
    NpcSprite = CoreAssets.AssetCategory.NpcSprite,
    PortraitSprite = CoreAssets.AssetCategory.PortraitSprite,
    PropSprite = CoreAssets.AssetCategory.PropSprite,
    SpriteSheet = CoreAssets.AssetCategory.SpriteSheet,
    Tileset = CoreAssets.AssetCategory.Tileset,
    UiFrame = CoreAssets.AssetCategory.UiFrame,
    AudioSfx = CoreAssets.AssetCategory.AudioSfx
}

public sealed record AssetSlotEntry(string AssetId, AssetCategory Category, string ResPath, string Notes = "");

public sealed record AssetManifest(string Version, IReadOnlyList<AssetSlotEntry> Entries);

/// <summary>
/// Thin Godot runtime shim delegating manifest generation and disk export to pure .NET
/// <see cref="CoreAssets.AssetManifestBuilder"/>. Safe in headless xUnit.
/// </summary>
public static class AssetRegistry
{
    private static readonly ConcurrentDictionary<string, Texture2D?> TextureCache = new(StringComparer.OrdinalIgnoreCase);
    private static readonly ConcurrentDictionary<string, AudioStream?> AudioCache = new(StringComparer.OrdinalIgnoreCase);

    public static bool IsGodotRuntimeActive { get; private set; }

    public static void MarkGodotRuntimeActive() => IsGodotRuntimeActive = true;

    public static string[] ProceduralAreaTilesetIds => CoreAssets.AssetManifestBuilder.ProceduralAreaTilesetIds;
    public static string[] ProceduralStructuralTileIds => CoreAssets.AssetManifestBuilder.ProceduralStructuralTileIds;

    public static AssetManifest BuildCanonicalManifest(ContentRegistry catalog)
        => Wrap(CoreAssets.AssetManifestBuilder.BuildCanonicalManifest(catalog));

    public static IReadOnlyList<AssetSlotEntry> BuildProceduralTilesetEntries()
        => CoreAssets.AssetManifestBuilder.BuildProceduralTilesetEntries()
            .Select(e => new AssetSlotEntry(e.AssetId, (AssetCategory)e.Category, e.ResPath, e.Notes))
            .ToList();

    public static string ResolveResPath(string assetId)
        => CoreAssets.AssetManifestBuilder.ResolveResPath(assetId);

    public static void ExportManifestToDirectory(ContentRegistry catalog, string assetsDir)
        => CoreAssets.AssetManifestBuilder.ExportManifestToDirectory(catalog, assetsDir);

    private static AssetManifest Wrap(CoreAssets.AssetManifest src)
        => new(src.Version, src.Entries.Select(e => new AssetSlotEntry(e.AssetId, (AssetCategory)e.Category, e.ResPath, e.Notes)).ToList());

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
                    loaded = ImageTexture.CreateFromImage(img);
            }
        }

        TextureCache[assetId] = loaded;
        texture = loaded;
        return texture != null;
    }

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
                loaded = TryLoadWavFromFile(globalPath);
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
            return null;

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
}
