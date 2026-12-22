using System.Buffers.Binary;
using System.IO.Compression;
using Rpg.Content;

namespace Rpg.Godot.Adapters;

/// <summary>
/// Deterministic offline generator for all canonical visual PNGs (80) and PCM WAV SFX (8)
/// listed in <see cref="AssetRegistry.BuildCanonicalManifest"/>. Produces dark-fantasy procedural
/// textures with valid zlib-compressed RGBA PNG chunks and 16-bit mono 22050Hz RIFF audio cues.
/// </summary>
public static class ProceduralAssetExporter
{
    private const int SampleRate = 22050;
    private static readonly uint[] Crc32Table = BuildCrc32Table();

    public static void ExportAllAssets(ContentRegistry catalog, string assetsDir, bool overwriteExisting = true)
    {
        var manifest = AssetRegistry.BuildCanonicalManifest(catalog);
        foreach (var entry in manifest.Entries)
        {
            string relative = entry.ResPath.StartsWith("res://assets/", StringComparison.OrdinalIgnoreCase)
                ? entry.ResPath["res://assets/".Length..].Replace('/', Path.DirectorySeparatorChar)
                : entry.AssetId;
            string fullPath = Path.Combine(assetsDir, relative);
            if (!overwriteExisting && File.Exists(fullPath)) continue;
            string? dir = Path.GetDirectoryName(fullPath);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

            if (entry.Category == AssetCategory.AudioSfx)
            {
                WriteSynthesizedWav(fullPath, entry.AssetId);
            }
            else
            {
                int size = entry.Category switch
                {
                    AssetCategory.SupportIcon => 48,
                    AssetCategory.CombatantSprite => 96,
                    AssetCategory.UiFrame => 128,
                    AssetCategory.Tileset => 128,
                    _ => 64
                };
                byte[] rgba = RenderCategoryPixels(entry.AssetId, entry.Category, size);
                WriteRgbaPng(fullPath, size, size, rgba);
            }
        }
    }

    public static void ExportProceduralTilesets(string assetsDir, bool overwriteExisting = true)
    {
        foreach (var entry in AssetRegistry.BuildProceduralTilesetEntries())
        {
            string relative = entry.ResPath.StartsWith("res://assets/", StringComparison.OrdinalIgnoreCase)
                ? entry.ResPath["res://assets/".Length..].Replace('/', Path.DirectorySeparatorChar)
                : entry.AssetId;
            string fullPath = Path.Combine(assetsDir, relative);
            if (!overwriteExisting && File.Exists(fullPath)) continue;
            string? dir = Path.GetDirectoryName(fullPath);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

            byte[] rgba = RenderCategoryPixels(entry.AssetId, AssetCategory.Tileset, 128);
            WriteRgbaPng(fullPath, 128, 128, rgba);
        }
    }

    private static byte[] RenderCategoryPixels(string assetId, AssetCategory category, int size)
    {
        uint seed = HashId(assetId);
        byte[] buf = new byte[size * size * 4];
        (byte rA, byte gA, byte bA) = PickAccent(seed, category);
        (byte rBg, byte gBg, byte bBg) = (17, 19, 25);
        float half = (size - 1) * 0.5f;
        float normR = half * 0.85f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                int idx = (y * size + x) * 4;
                float dx = x - half;
                float dy = y - half;
                float dist = MathF.Sqrt(dx * dx + dy * dy);
                float vig = Math.Clamp(1.0f - dist / (size * 0.82f), 0.25f, 1.0f);
                byte r = (byte)(rBg * vig);
                byte g = (byte)(gBg * vig);
                byte b = (byte)(bBg * vig);
                byte a = 255;

                bool border = x < 2 || y < 2 || x >= size - 2 || y >= size - 2;
                if (border)
                {
                    (r, g, b) = (166, 129, 68);
                }
                else if (category == AssetCategory.UiFrame)
                {
                    bool inner = x < 8 || y < 8 || x >= size - 8 || y >= size - 8;
                    if (inner) (r, g, b) = (74, 58, 38);
                    else a = (byte)(assetId == "UI_GLOBE_MASK" && dist > normR ? 0 : 210);
                }
                else if (category == AssetCategory.Tileset)
                {
                    int tileX = (x + (int)(seed & 7)) / 16;
                    int tileY = (y + (int)((seed >> 4) & 7)) / 16;
                    bool mortar = x % 16 == 0 || y % 16 == 0;
                    float n = ((tileX * 37 + tileY * 19 + (int)seed) & 15) / 15f;
                    r = mortar ? (byte)22 : (byte)Math.Clamp(rA * (0.28f + 0.16f * n), 18, 120);
                    g = mortar ? (byte)22 : (byte)Math.Clamp(gA * (0.28f + 0.16f * n), 18, 120);
                    b = mortar ? (byte)28 : (byte)Math.Clamp(bA * (0.28f + 0.16f * n), 22, 130);
                }
                else if (category == AssetCategory.SupportIcon)
                {
                    float manh = MathF.Abs(dx) + MathF.Abs(dy);
                    if (manh < normR * 0.78f)
                    {
                        float f = 1.0f - manh / (normR * 0.9f);
                        r = (byte)Math.Clamp(rA * (0.5f + f * 0.65f), 0, 255);
                        g = (byte)Math.Clamp(gA * (0.5f + f * 0.65f), 0, 255);
                        b = (byte)Math.Clamp(bA * (0.5f + f * 0.65f), 0, 255);
                    }
                }
                else
                {
                    float wave = MathF.Sin((dx * 0.18f) + (seed % 7)) * MathF.Cos((dy * 0.18f) - ((seed >> 3) % 5));
                    float shapeMask = dist < normR * (0.68f + 0.12f * wave) ? 1f : 0f;
                    if (shapeMask > 0f)
                    {
                        float glow = Math.Clamp(1.1f - dist / normR, 0.25f, 1.0f);
                        r = (byte)Math.Clamp(rA * glow + 24, 0, 255);
                        g = (byte)Math.Clamp(gA * glow + 20, 0, 255);
                        b = (byte)Math.Clamp(bA * glow + 18, 0, 255);
                    }
                    if (category == AssetCategory.CombatantSprite &&
                        MathF.Abs(dy + size * 0.12f) < 3f &&
                        (MathF.Abs(dx - 6f) < 2.5f || MathF.Abs(dx + 6f) < 2.5f))
                    {
                        (r, g, b) = assetId == "HERO_ASHWALKER" ? ((byte)230, (byte)195, (byte)110) : ((byte)235, (byte)75, (byte)65);
                    }
                }

                buf[idx] = r;
                buf[idx + 1] = g;
                buf[idx + 2] = b;
                buf[idx + 3] = a;
            }
        }
        return buf;
    }

    private static (byte R, byte G, byte B) PickAccent(uint seed, AssetCategory cat) => cat switch
    {
        AssetCategory.SkillIcon => ((byte)(145 + (seed % 90)), (byte)(65 + ((seed >> 4) % 90)), (byte)(50 + ((seed >> 8) % 85))),
        AssetCategory.SupportIcon => ((byte)(60 + (seed % 110)), (byte)(120 + ((seed >> 3) % 110)), (byte)(140 + ((seed >> 6) % 105))),
        AssetCategory.UniqueIcon => ((byte)214, (byte)146, (byte)58),
        AssetCategory.CombatantSprite => ((byte)(130 + (seed % 85)), (byte)(85 + ((seed >> 5) % 80)), (byte)(75 + ((seed >> 9) % 75))),
        _ => ((byte)(110 + (seed % 80)), (byte)(100 + ((seed >> 4) % 75)), (byte)(95 + ((seed >> 8) % 75)))
    };

    private static uint HashId(string id)
    {
        uint h = 2166136261u;
        foreach (char c in id) h = (h ^ c) * 16777619u;
        return h;
    }

    private static void WriteRgbaPng(string path, int width, int height, byte[] rgba)
    {
        byte[] raw = new byte[height * (width * 4 + 1)];
        int stride = width * 4;
        for (int y = 0; y < height; y++)
        {
            int dstRow = y * (stride + 1);
            raw[dstRow] = 0; // Filter None
            Buffer.BlockCopy(rgba, y * stride, raw, dstRow + 1, stride);
        }

        byte[] compressed;
        using (var ms = new MemoryStream())
        {
            using (var zlib = new ZLibStream(ms, CompressionLevel.Optimal, leaveOpen: true))
            {
                zlib.Write(raw, 0, raw.Length);
            }
            compressed = ms.ToArray();
        }

        using var outMs = new MemoryStream();
        outMs.Write([137, 80, 78, 71, 13, 10, 26, 10]);

        Span<byte> ihdr = stackalloc byte[13];
        BinaryPrimitives.WriteInt32BigEndian(ihdr[0..4], width);
        BinaryPrimitives.WriteInt32BigEndian(ihdr[4..8], height);
        ihdr[8] = 8;  // bit depth
        ihdr[9] = 6;  // RGBA
        ihdr[10] = 0; // compression
        ihdr[11] = 0; // filter
        ihdr[12] = 0; // interlace
        WriteChunk(outMs, "IHDR", ihdr);
        WriteChunk(outMs, "IDAT", compressed);
        WriteChunk(outMs, "IEND", []);

        File.WriteAllBytes(path, outMs.ToArray());
    }

    private static void WriteChunk(Stream dst, string type, ReadOnlySpan<byte> data)
    {
        Span<byte> lenBuf = stackalloc byte[4];
        BinaryPrimitives.WriteInt32BigEndian(lenBuf, data.Length);
        dst.Write(lenBuf);

        Span<byte> tag = [(byte)type[0], (byte)type[1], (byte)type[2], (byte)type[3]];
        dst.Write(tag);
        dst.Write(data);

        uint crc = UpdateCrc32(0xFFFFFFFFu, tag);
        crc = UpdateCrc32(crc, data) ^ 0xFFFFFFFFu;
        BinaryPrimitives.WriteUInt32BigEndian(lenBuf, crc);
        dst.Write(lenBuf);
    }

    private static uint[] BuildCrc32Table()
    {
        var table = new uint[256];
        for (uint n = 0; n < 256; n++)
        {
            uint c = n;
            for (int k = 0; k < 8; k++)
                c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1;
            table[n] = c;
        }
        return table;
    }

    private static uint UpdateCrc32(uint crc, ReadOnlySpan<byte> bytes)
    {
        foreach (byte b in bytes)
            crc = Crc32Table[(crc ^ b) & 0xFF] ^ (crc >> 8);
        return crc;
    }

    private static void WriteSynthesizedWav(string path, string sfxId)
    {
        (float dur, float f0, float f1, float noiseMix) = sfxId switch
        {
            "SFX_HIT_PHYS" => (0.14f, 185f, 52f, 0.35f),
            "SFX_HIT_CRIT" => (0.24f, 660f, 1320f, 0.18f),
            "SFX_SKILL_CAST" => (0.22f, 280f, 640f, 0.08f),
            "SFX_LOOT_DROP" => (0.28f, 1046f, 1568f, 0.02f),
            "SFX_LOOT_PICKUP" => (0.14f, 784f, 1174f, 0.04f),
            "SFX_EQUIP" => (0.16f, 330f, 880f, 0.15f),
            "SFX_BOSS_PHASE" => (0.55f, 92f, 138f, 0.10f),
            _ => (0.48f, 523f, 1046f, 0.02f)
        };

        int sampleCount = Math.Max(1, (int)(SampleRate * dur));
        int dataBytes = sampleCount * 2;
        byte[] wav = new byte[44 + dataBytes];
        System.Text.Encoding.ASCII.GetBytes("RIFF", wav.AsSpan(0, 4));
        BinaryPrimitives.WriteInt32LittleEndian(wav.AsSpan(4, 4), 36 + dataBytes);
        System.Text.Encoding.ASCII.GetBytes("WAVEfmt ", wav.AsSpan(8, 8));
        BinaryPrimitives.WriteInt32LittleEndian(wav.AsSpan(16, 4), 16);
        BinaryPrimitives.WriteInt16LittleEndian(wav.AsSpan(20, 2), 1); // PCM
        BinaryPrimitives.WriteInt16LittleEndian(wav.AsSpan(22, 2), 1); // Mono
        BinaryPrimitives.WriteInt32LittleEndian(wav.AsSpan(24, 4), SampleRate);
        BinaryPrimitives.WriteInt32LittleEndian(wav.AsSpan(28, 4), SampleRate * 2);
        BinaryPrimitives.WriteInt16LittleEndian(wav.AsSpan(32, 2), 2);
        BinaryPrimitives.WriteInt16LittleEndian(wav.AsSpan(34, 2), 16);
        System.Text.Encoding.ASCII.GetBytes("data", wav.AsSpan(36, 4));
        BinaryPrimitives.WriteInt32LittleEndian(wav.AsSpan(40, 4), dataBytes);

        uint rng = HashId(sfxId);
        double phase = 0.0;
        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleCount;
            float env = MathF.Sin(MathF.PI * MathF.Min(1f, t * 8f)) * (1f - t);
            float freq = f0 + (f1 - f0) * t;
            phase += 2.0 * Math.PI * freq / SampleRate;
            rng = rng * 1664525u + 1013904223u;
            float white = ((rng >> 16) / 32768f) - 1f;
            float tone = (float)Math.Sin(phase) + 0.35f * (float)Math.Sin(phase * 2.0);
            float sig = (tone * (1f - noiseMix) + white * noiseMix) * env * 0.45f;
            short pcm = (short)Math.Clamp(sig * short.MaxValue, short.MinValue, short.MaxValue);
            BinaryPrimitives.WriteInt16LittleEndian(wav.AsSpan(44 + i * 2, 2), pcm);
        }

        File.WriteAllBytes(path, wav);
    }
}
