using System.Text.Json;
using Xunit;
using System.Text.RegularExpressions;
using Rpg.Content;

namespace Rpg.Tests;

public sealed class ArchitectureBoundaryAndPackTests
{
    private static string FindRepoRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
            if (File.Exists(Path.Combine(directory.FullName, "Rpg.sln"))) return directory.FullName;
        throw new DirectoryNotFoundException("Could not locate Rpg.sln.");
    }

    private static IEnumerable<string> SourceFiles(string root) => Directory.EnumerateFiles(root, "*.cs", SearchOption.AllDirectories)
        .Where(path => !path.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar).Any(part => part is "bin" or "obj"));

    private static string WithoutComments(string source) => Regex.Replace(source, @"(?m)//.*$|/\*[\s\S]*?\*/", string.Empty);

    [Fact]
    public void RpgCore_HasZeroGodotReferences()
    {
        var root = FindRepoRoot();
        var files = SourceFiles(Path.Combine(root, "src", "Rpg.Core")).Append(Path.Combine(root, "src", "Rpg.Core", "Rpg.Core.csproj"));
        Assert.DoesNotContain(files, path => Regex.IsMatch(WithoutComments(File.ReadAllText(path)), @"\bGodot\b"));
    }

    [Fact]
    public void RpgCore_HasZeroUnseededRandomOrWallClock()
    {
        var files = SourceFiles(Path.Combine(FindRepoRoot(), "src", "Rpg.Core"));
        Assert.DoesNotContain(files, path =>
        {
            var source = WithoutComments(File.ReadAllText(path));
            return Regex.IsMatch(source, @"new\s+Random\s*\(") || Regex.IsMatch(source, @"DateTime\.(Utc)?Now");
        });
    }

    [Fact]
    public void ContentPack_CoreManifest_LoadsAndValidates()
    {
        var root = FindRepoRoot();
        var packs = ContentPackLoader.LoadFromDirectory(Path.Combine(root, "data", "packs"));
        Assert.Contains(packs, pack => pack.PackId == "core");
        Assert.True(ContentPackValidator.ValidatePacks(packs).Passed);
    }

    [Fact]
    public void ContentPack_RejectsCSharpFilesAndDuplicateIds()
    {
        var temp = Path.Combine(Path.GetTempPath(), $"rpg-packs-{Guid.NewGuid():N}");
        Directory.CreateDirectory(temp);
        try
        {
            File.WriteAllText(Path.Combine(temp, "Bad.cs"), "class Bad {}");
            var packs = new[] { new ContentPackManifest("a", "1", "dlc", [], [], []), new ContentPackManifest("b", "1", "dlc", [], [], []) };
            Assert.False(ContentPackValidator.ValidatePacks(packs, temp).Passed);
            var duplicateIds = new Dictionary<string, IReadOnlyCollection<string>>
            {
                ["a"] = new[] { "SKL001" }, ["b"] = new[] { "SKL001" }
            };
            Assert.False(ContentPackValidator.ValidatePacks(packs, ownedIdsByPack: duplicateIds).Passed);
            var cycle = new[] { packs[0] with { Dependencies = ["b"] }, packs[1] with { Dependencies = ["a"] } };
            Assert.False(ContentPackValidator.ValidatePacks(cycle).Passed);
        }
        finally { Directory.Delete(temp, recursive: true); }
    }

    [Fact]
    public void LocaleParity_CoreJsonFiles_HaveMatchingEnAndViKeys()
    {
        var data = Path.Combine(FindRepoRoot(), "data");
        var en = JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(Path.Combine(data, "locale_en.json")))!;
        var vi = JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(Path.Combine(data, "locale_vi.json")))!;
        Assert.True(ContentPackValidator.ValidateLocaleParity(en, vi).Passed);
    }

    [Fact]
    public void LocaleParity_ReportsMissingKeys()
    {
        var result = ContentPackValidator.ValidateLocaleParity(new Dictionary<string, string> { ["present"] = "yes" }, new Dictionary<string, string>());
        Assert.False(result.Passed);
        Assert.Contains(result.Errors, error => error.Contains("present", StringComparison.Ordinal));
    }
}
