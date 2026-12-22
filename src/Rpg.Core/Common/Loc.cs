using System.Collections.Concurrent;

namespace Rpg.Core.Common;

/// <summary>
/// Localization key wrapper (`17` §10, `24` N-10 / K-12).
/// Thread-safe and fallback-safe: never returns blank; falls back to the key string itself when unregistered.
/// </summary>
public static class Loc
{
    private static readonly ConcurrentDictionary<string, ConcurrentDictionary<string, string>> _locales = new(StringComparer.OrdinalIgnoreCase);

    public static string CurrentLocale { get; private set; } = "en";

    public static void SetLocale(string? locale)
    {
        CurrentLocale = string.IsNullOrWhiteSpace(locale)
            ? "en"
            : locale.Trim().ToLowerInvariant();
    }

    public static void Register(string key, string display)
        => RegisterLocale("en", key, display);

    public static void RegisterLocale(string locale, string key, string display)
    {
        if (string.IsNullOrWhiteSpace(key)) return;
        string normalized = string.IsNullOrWhiteSpace(locale) ? "en" : locale.Trim().ToLowerInvariant();
        var map = _locales.GetOrAdd(normalized, _ => new ConcurrentDictionary<string, string>(StringComparer.Ordinal));
        map[key] = display;
    }

    public static void RegisterRange(IEnumerable<KeyValuePair<string, string>> pairs)
        => RegisterLocaleRange("en", pairs);

    public static void RegisterLocaleRange(string locale, IEnumerable<KeyValuePair<string, string>> pairs)
    {
        foreach (var pair in pairs)
        {
            RegisterLocale(locale, pair.Key, pair.Value);
        }
    }

    public static string Key(string? key) => Get(key, CurrentLocale);

    public static string Get(string? key, string? locale)
    {
        if (string.IsNullOrWhiteSpace(key)) return "loc.missing";
        string normalized = string.IsNullOrWhiteSpace(locale) ? "en" : locale.Trim().ToLowerInvariant();
        if (_locales.TryGetValue(normalized, out var activeMap) &&
            activeMap.TryGetValue(key, out var localized) &&
            !string.IsNullOrEmpty(localized))
        {
            return localized;
        }
        if (!normalized.Equals("en", StringComparison.OrdinalIgnoreCase) &&
            _locales.TryGetValue("en", out var fallbackMap) &&
            fallbackMap.TryGetValue(key, out var fallback) &&
            !string.IsNullOrEmpty(fallback))
        {
            return fallback;
        }
        return key;
    }

    public static IReadOnlyDictionary<string, string> SnapshotLocale(string locale)
    {
        string normalized = string.IsNullOrWhiteSpace(locale) ? "en" : locale.Trim().ToLowerInvariant();
        return _locales.TryGetValue(normalized, out var map)
            ? new Dictionary<string, string>(map, StringComparer.Ordinal)
            : new Dictionary<string, string>(StringComparer.Ordinal);
    }

    public static IReadOnlyDictionary<string, string> SnapshotAll()
        => SnapshotLocale("en");

    public static void Clear()
    {
        _locales.Clear();
        CurrentLocale = "en";
    }
}
