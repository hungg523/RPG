using System.Text.Json;

namespace Rpg.Content;

public sealed record ContentPackManifest(
    string PackId,
    string ContentVersion,
    string Kind,
    IReadOnlyList<string> Dependencies,
    IReadOnlyList<string> IdPrefixes,
    IReadOnlyList<string> LocaleDomains);

public sealed record ContentPackValidationResult(bool Passed, IReadOnlyList<string> Errors, IReadOnlyList<string> Warnings);

public static class ContentPackLoader
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    public static IReadOnlyList<ContentPackManifest> LoadFromDirectory(string packsDir)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(packsDir);
        return Directory.EnumerateFiles(packsDir, "*.json", SearchOption.TopDirectoryOnly)
            .Order(StringComparer.Ordinal)
            .Select(path => JsonSerializer.Deserialize<ContentPackManifest>(File.ReadAllText(path), JsonOptions)
                ?? throw new InvalidDataException($"Pack manifest '{path}' is empty."))
            .ToArray();
    }

    public static IReadOnlyDictionary<string, string> LoadLocaleDirectory(string localeDir)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(localeDir);
        var merged = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var path in Directory.EnumerateFiles(localeDir, "*.json", SearchOption.TopDirectoryOnly).Order(StringComparer.Ordinal))
        {
            var values = JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(path), JsonOptions)
                ?? throw new InvalidDataException($"Locale file '{path}' is empty.");
            foreach (var (key, value) in values)
            {
                if (!merged.TryAdd(key, value))
                    throw new InvalidDataException($"Duplicate locale key '{key}' in '{path}'.");
            }
        }
        return merged;
    }
}

public static class ContentPackValidator
{
    public static ContentPackValidationResult ValidatePacks(
        IReadOnlyList<ContentPackManifest> packs,
        string? packsRootDir = null,
        IReadOnlyDictionary<string, IReadOnlyCollection<string>>? ownedIdsByPack = null)
    {
        var errors = new List<string>();
        var packById = new Dictionary<string, ContentPackManifest>(StringComparer.Ordinal);
        foreach (var pack in packs)
        {
            if (string.IsNullOrWhiteSpace(pack.PackId)) errors.Add("PackId must be non-empty.");
            else if (!packById.TryAdd(pack.PackId, pack)) errors.Add($"Duplicate PackId '{pack.PackId}'.");
            if (string.IsNullOrWhiteSpace(pack.ContentVersion)) errors.Add($"Pack '{pack.PackId}' ContentVersion must be non-empty.");
        }

        foreach (var pack in packs)
            foreach (var dependency in pack.Dependencies)
                if (!packById.ContainsKey(dependency)) errors.Add($"Pack '{pack.PackId}' declares missing dependency '{dependency}'.");

        var state = new Dictionary<string, int>(StringComparer.Ordinal);
        bool Visit(string id)
        {
            if (state.TryGetValue(id, out var current)) return current != 1;
            state[id] = 1;
            foreach (var dependency in packById[id].Dependencies)
                if (packById.ContainsKey(dependency) && !Visit(dependency)) return false;
            state[id] = 2;
            return true;
        }
        foreach (var id in packById.Keys)
            if (!Visit(id)) { errors.Add($"Dependency cycle detected at pack '{id}'."); break; }

        if (!string.IsNullOrWhiteSpace(packsRootDir) && Directory.Exists(packsRootDir) &&
            Directory.EnumerateFiles(packsRootDir, "*.cs", SearchOption.AllDirectories).Any())
            errors.Add("Pack data directories must not contain C# source files (D-G05).");

        if (ownedIdsByPack is not null)
        {
            var owners = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var (packId, ids) in ownedIdsByPack)
                foreach (var id in ids)
                    if (owners.TryGetValue(id, out var owner)) errors.Add($"Content ID '{id}' is claimed by both '{owner}' and '{packId}'.");
                    else owners[id] = packId;
        }
        return new ContentPackValidationResult(errors.Count == 0, errors, []);
    }

    public static ContentPackValidationResult ValidateLocaleParity(
        IReadOnlyDictionary<string, string> enStrings,
        IReadOnlyDictionary<string, string> viStrings,
        IEnumerable<string>? requiredKeys = null)
    {
        var errors = new List<string>();
        var enKeys = enStrings.Keys.ToHashSet(StringComparer.Ordinal);
        var viKeys = viStrings.Keys.ToHashSet(StringComparer.Ordinal);
        foreach (var key in enKeys.Except(viKeys, StringComparer.Ordinal)) errors.Add($"Missing Vietnamese locale key '{key}'.");
        foreach (var key in viKeys.Except(enKeys, StringComparer.Ordinal)) errors.Add($"Missing English locale key '{key}'.");
        if (requiredKeys is not null)
            foreach (var key in requiredKeys.Distinct(StringComparer.Ordinal))
            {
                if (!enKeys.Contains(key)) errors.Add($"Missing required English locale key '{key}'.");
                if (!viKeys.Contains(key)) errors.Add($"Missing required Vietnamese locale key '{key}'.");
            }
        return new ContentPackValidationResult(errors.Count == 0, errors, []);
    }
}
