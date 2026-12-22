using Rpg.Content;
using Rpg.Simulator;
using Xunit;

namespace Rpg.Tests;

public sealed class PerfProbeTests
{
    [Fact]
    public void Run_SameSeed_ProducesIdenticalLogicFingerprints()
    {
        var catalog = SliceCatalogFactory.CreateSliceCatalog();

        var a = PerfProbeRunner.Run(catalog, seed: 42UL, iterations: 2);
        var b = PerfProbeRunner.Run(catalog, seed: 42UL, iterations: 2);

        Assert.Equal(a.OverallLogicSha256, b.OverallLogicSha256);
        Assert.NotEmpty(a.OverallLogicSha256);
        Assert.Equal(a.Metrics.Count, b.Metrics.Count);
        foreach (var pair in a.Metrics.Zip(b.Metrics))
        {
            Assert.Equal(pair.First.ScenarioId, pair.Second.ScenarioId);
            Assert.Equal(pair.First.LogicSha256, pair.Second.LogicSha256);
        }
    }

    [Fact]
    public void CompareBaseline_PassesOnMatchingRun_AndFailsWhenFingerprintTampered()
    {
        var catalog = SliceCatalogFactory.CreateSliceCatalog();
        var report = PerfProbeRunner.Run(catalog, seed: 42UL, iterations: 1);

        string path = Path.Combine(Path.GetTempPath(), $"perfprobe_{Guid.NewGuid():N}.json");
        try
        {
            PerfProbeRunner.SaveBaseline(path, report);

            var matching = PerfProbeRunner.CompareBaseline(path, report);
            Assert.True(matching.Passed, string.Join(" | ", matching.Diffs));

            // Tamper the stored overall fingerprint and re-persist; the current run must now differ.
            var tampered = report with { OverallLogicSha256 = "0000000000000000" };
            PerfProbeRunner.SaveBaseline(path, tampered);

            var mismatched = PerfProbeRunner.CompareBaseline(path, report);
            Assert.False(mismatched.Passed);
            Assert.Contains(mismatched.Diffs, d => d.Contains("OverallLogicSha256 mismatch", StringComparison.Ordinal));
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }

    [Fact]
    public void CompareBaseline_MissingFile_Fails()
    {
        var catalog = SliceCatalogFactory.CreateSliceCatalog();
        var report = PerfProbeRunner.Run(catalog, seed: 42UL, iterations: 1);

        string missing = Path.Combine(Path.GetTempPath(), $"perfprobe_absent_{Guid.NewGuid():N}.json");
        Assert.False(File.Exists(missing));

        var result = PerfProbeRunner.CompareBaseline(missing, report);
        Assert.False(result.Passed);
        Assert.Contains(result.Diffs, d => d.Contains("Baseline file not found", StringComparison.Ordinal));
    }

    [Fact]
    public void Run_CombatTickP95_IsUnderOneMillisecond()
    {
        var catalog = SliceCatalogFactory.CreateSliceCatalog();
        var report = PerfProbeRunner.Run(catalog, seed: 42UL, iterations: 2);

        Assert.True(report.OverallP95TickMs < 1.0, $"D-T09 violated: P95 tick latency = {report.OverallP95TickMs}ms (target < 1.0ms)");
        Assert.True(report.LatencyPassed);
    }

    [Fact]
    public void CompareBaseline_MatchesCommittedRepoPerfBaseline()
    {
        string? dir = AppContext.BaseDirectory;
        while (!string.IsNullOrEmpty(dir) && !File.Exists(Path.Combine(dir, "Rpg.sln")))
        {
            dir = Path.GetDirectoryName(dir);
        }
        Assert.NotNull(dir);
        string baselinePath = Path.Combine(dir!, "tests", "perf-baseline.json");
        var catalog = ContentCatalogLoader.LoadRuntimeCatalog(Path.Combine(dir!, "data"), validate: false, freeze: true);
        var report = PerfProbeRunner.Run(catalog, seed: 42UL, iterations: 2);

        var (passed, diffs) = PerfProbeRunner.CompareBaseline(baselinePath, report);
        Assert.True(passed, string.Join(" | ", diffs));
    }
}
