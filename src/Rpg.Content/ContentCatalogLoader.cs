using System.Text.Json;
using Rpg.Core.Common;

namespace Rpg.Content;

public sealed record EconomyRulesPack
{
    public string SchemaVersion { get; init; } = "1.0.0";
    public string PrimaryCurrencyId { get; init; } = "CUR_FLAME_CRYSTAL";
    public Dictionary<string, long> SubunitLadder { get; init; } = new(StringComparer.Ordinal)
    {
        ["CUR_FLAME_DUST"] = 1,
        ["CUR_FLAME_SAND"] = 10,
        ["CUR_FLAME_CRYSTAL"] = 100,
        ["CUR_SOVEREIGN_CORE"] = 10000
    };
    public int MarketBurnFeePercent { get; init; } = 3;
    public double SalvageYieldRatioCap { get; init; } = 0.65;
    public int MythicComponentMinAreaLevel { get; init; } = 12;

    public static EconomyRulesPack CreateDefault() => new();
}

/// <summary>
/// Authoritative runtime catalog loader: resolves `data/`, loads JSON collections + unified EN/VI locales,
/// validates L1-L4 with strictSliceCounts=false, and freezes the registry immutable.
/// </summary>
public static class ContentCatalogLoader
{
    private static readonly object CacheGate = new();
    private static ContentRegistry? _cachedDefault;

    public static string? ResolveDataDirectory(string? configuredPath = null)
    {
        if (!string.IsNullOrWhiteSpace(configuredPath))
        {
            string full = Path.GetFullPath(configuredPath);
            if (Directory.Exists(full)) return full;
        }

        foreach (string start in new[] { Directory.GetCurrentDirectory(), AppContext.BaseDirectory })
        {
            if (string.IsNullOrWhiteSpace(start)) continue;
            var dir = new DirectoryInfo(start);
            for (int i = 0; i < 8 && dir != null; i++, dir = dir.Parent)
            {
                string candidate = Path.Combine(dir.FullName, "data");
                if (Directory.Exists(candidate) && File.Exists(Path.Combine(candidate, "packs", "core.json")))
                    return candidate;
            }
        }
        return null;
    }

    public static ContentRegistry LoadRuntimeCatalog(string? configuredDataDir = null, bool validate = true, bool freeze = true)
    {
        string? dataDir = ResolveDataDirectory(configuredDataDir);
        ContentRegistry reg;
        if (dataDir != null)
        {
            reg = ContentJsonSerializer.LoadFromDirectory(dataDir);
        }
        else
        {
            reg = SliceCatalogFactory.CreateSliceCatalog();
        }

        if (validate)
        {
            var report = ContentValidator.Validate(reg, strictSliceCounts: false);
            if (!report.Passed)
            {
                throw new InvalidOperationException(
                    $"Content catalog validation failed ({report.Errors.Count} errors): {string.Join(" | ", report.Errors.Take(10))}");
            }
        }

        if (freeze) reg.Freeze();
        return reg;
    }

    public static ContentRegistry GetOrLoadDefaultRuntimeCatalog()
    {
        if (_cachedDefault != null) return _cachedDefault;
        lock (CacheGate)
        {
            _cachedDefault ??= LoadRuntimeCatalog(validate: false, freeze: true);
            return _cachedDefault;
        }
    }

    public static void ResetCachedDefault()
    {
        lock (CacheGate) _cachedDefault = null;
    }

    public static bool TryLoadLocalesFromDataDirectory(string? dataDir = null)
    {
        string? resolved = ResolveDataDirectory(dataDir);
        if (resolved == null) return false;

        bool loadedAny = false;
        loadedAny |= LoadLocalePair(Path.Combine(resolved, "locales", "en.json"), Path.Combine(resolved, "locales", "vi.json"));
        if (!loadedAny)
        {
            loadedAny |= LoadLocalePair(Path.Combine(resolved, "locale_en.json"), Path.Combine(resolved, "locale_vi.json"));
        }
        return loadedAny;
    }

    private static bool LoadLocalePair(string enPath, string viPath)
    {
        bool loaded = false;
        var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        if (File.Exists(enPath))
        {
            var en = JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(enPath), opts);
            if (en != null && en.Count > 0)
            {
                Loc.RegisterLocaleRange("en", en);
                loaded = true;
            }
        }
        if (File.Exists(viPath))
        {
            var vi = JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(viPath), opts);
            if (vi != null && vi.Count > 0)
            {
                Loc.RegisterLocaleRange("vi", vi);
                loaded = true;
            }
        }
        return loaded;
    }
}
