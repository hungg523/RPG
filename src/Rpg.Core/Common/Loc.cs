using System.Collections.Concurrent;

namespace Rpg.Core.Common;

/// <summary>
/// Localization key wrapper (`17` §10, `24` N-10 / K-12).
/// Thread-safe and fallback-safe: never returns blank; falls back to the key string itself when unregistered.
/// </summary>
public static class Loc
{
    private static readonly ConcurrentDictionary<string, string> _entries = new(StringComparer.Ordinal);

    public static void Register(string key, string display)
    {
        if (!string.IsNullOrWhiteSpace(key))
        {
            _entries[key] = display;
        }
    }

    public static void RegisterRange(IEnumerable<KeyValuePair<string, string>> pairs)
    {
        foreach (var pair in pairs)
        {
            Register(pair.Key, pair.Value);
        }
    }

    public static string Key(string? key)
    {
        if (string.IsNullOrWhiteSpace(key)) return "loc.missing";
        return _entries.TryGetValue(key, out var value) && !string.IsNullOrEmpty(value) ? value : key;
    }

    public static IReadOnlyDictionary<string, string> SnapshotAll()
        => new Dictionary<string, string>(_entries, StringComparer.Ordinal);

    public static void Clear() => _entries.Clear();
}
