using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Rpg.Content;
using Rpg.Core.Combat;
using Rpg.Core.Common;
using Rpg.Core.Events;
using Rpg.Core.Modifiers;
using Rpg.Core.Stats;
using Rpg.Core.Status;

namespace Rpg.Simulator;

/// <summary>Per-scenario latency fingerprint for the 60 Hz combat tick (<c>D-T09</c>: &lt; 1 ms).</summary>
public sealed record PerfProbeMetric(string ScenarioId, double P50TickMs, double P95TickMs, string LogicSha256);

/// <summary>Full perf-probe snapshot: deterministic logic fingerprints + measured tick latency.</summary>
public sealed record PerfProbeReport(
    ulong Seed,
    int Iterations,
    string OverallLogicSha256,
    double OverallP95TickMs,
    bool LatencyPassed,
    IReadOnlyList<PerfProbeMetric> Metrics);

/// <summary>
/// Headless perf probe (<c>D-T09</c>): runs the deterministic balance sim a pinned number of
/// times, fingerprints the byte-identical logic output with SHA-256, and measures genuine
/// per-tick combat/modifier latency against the &lt; 1 ms budget. Baselines can be persisted and
/// diffed so logic drift or latency regressions fail the gate.
/// </summary>
public static class PerfProbeRunner
{
    private const int TickLoopLength = 600;

    // Modifier types that StatCalculator / ModifierEngine aggregate every tick, so the tight
    // loop below exercises the real combat-core cost rather than a trivial no-op.
    private static readonly ModifierType[] ProbeModifierTypes =
    [
        ModifierType.Health, ModifierType.Mana, ModifierType.EnergyShield,
        ModifierType.Strength, ModifierType.Dexterity, ModifierType.Intelligence,
        ModifierType.PhysicalResistance, ModifierType.FireResistance, ModifierType.ColdResistance,
        ModifierType.LightningResistance, ModifierType.AcidResistance, ModifierType.ChaosResistance,
        ModifierType.CriticalChance, ModifierType.CriticalMultiplier, ModifierType.DamageMultiplier,
        ModifierType.AttackSpeed, ModifierType.Evasion, ModifierType.Accuracy
    ];

    private static readonly JsonSerializerOptions IndentedJson = new() { WriteIndented = true };

    public static PerfProbeReport Run(ContentRegistry catalog, ulong seed = 42UL, int iterations = 3, double maxTickMsBudget = 1.0)
    {
        if (iterations < 1) iterations = 1;

        // One warm-up pass so first-touch JIT cost never contaminates the measured tick latency.
        BalanceBenchmarkRunner.RunAll(catalog, seed);

        // Determinism is the whole point: every iteration must produce an identical report,
        // so we fingerprint the final (== every) run's deterministic JSON.
        SimulationReport report = null!;
        for (int i = 0; i < iterations; i++)
        {
            report = BalanceBenchmarkRunner.RunAll(catalog, seed);
        }

        string overallSha = Sha16(report.ToDeterministicJson());

        // Representative combat/modifier tick latency, pooled across `iterations` batches.
        IReadOnlyList<double> samples = MeasureCombatTickLatency(catalog, seed, iterations * TickLoopLength);
        double[] sorted = samples.ToArray();
        Array.Sort(sorted);
        double p50 = Math.Round(Percentile(sorted, 50.0), 4);
        double p95 = Math.Round(Percentile(sorted, 95.0), 4);

        var metrics = new List<PerfProbeMetric>(report.Scenarios.Count);
        foreach (var s in report.Scenarios)
        {
            metrics.Add(new PerfProbeMetric(s.ScenarioId, p50, p95, Sha16(ScenarioFingerprint(s))));
        }

        return new PerfProbeReport(
            Seed: seed,
            Iterations: iterations,
            OverallLogicSha256: overallSha,
            OverallP95TickMs: p95,
            LatencyPassed: p95 < maxTickMsBudget,
            Metrics: metrics);
    }

    public static void SaveBaseline(string path, PerfProbeReport report)
    {
        string? dir = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
        File.WriteAllText(path, JsonSerializer.Serialize(report, IndentedJson));
    }

    public static (bool Passed, IReadOnlyList<string> Diffs) CompareBaseline(
        string path,
        PerfProbeReport current,
        double latencyToleranceRatio = 0.5,
        double floorMs = 0.25)
    {
        if (!File.Exists(path))
        {
            return (false, new[] { $"Baseline file not found: {path}" });
        }

        PerfProbeReport? baseline;
        try
        {
            baseline = JsonSerializer.Deserialize<PerfProbeReport>(File.ReadAllText(path));
        }
        catch (Exception ex)
        {
            return (false, new[] { $"Baseline is unreadable: {path} ({ex.Message})" });
        }

        if (baseline is null)
        {
            return (false, new[] { $"Baseline deserialized to null: {path}" });
        }

        var diffs = new List<string>();

        if (!string.Equals(baseline.OverallLogicSha256, current.OverallLogicSha256, StringComparison.Ordinal))
        {
            diffs.Add($"OverallLogicSha256 mismatch: baseline={baseline.OverallLogicSha256} current={current.OverallLogicSha256}");
        }

        var baselineByScenario = new Dictionary<string, PerfProbeMetric>(StringComparer.Ordinal);
        foreach (var m in baseline.Metrics) baselineByScenario[m.ScenarioId] = m;

        foreach (var m in current.Metrics)
        {
            if (!baselineByScenario.TryGetValue(m.ScenarioId, out var bm))
            {
                diffs.Add($"Scenario '{m.ScenarioId}' missing from baseline fingerprints");
                continue;
            }

            if (!string.Equals(bm.LogicSha256, m.LogicSha256, StringComparison.Ordinal))
            {
                diffs.Add($"Scenario '{m.ScenarioId}' LogicSha256 mismatch: baseline={bm.LogicSha256} current={m.LogicSha256}");
            }

            double ceiling = Math.Max(floorMs, bm.P95TickMs * (1.0 + latencyToleranceRatio));
            if (m.P95TickMs > ceiling)
            {
                diffs.Add($"Scenario '{m.ScenarioId}' P95 tick latency regressed: {m.P95TickMs.ToString(CultureInfo.InvariantCulture)}ms > {ceiling.ToString("F4", CultureInfo.InvariantCulture)}ms");
            }
        }

        if (!current.LatencyPassed)
        {
            diffs.Add($"Overall latency gate failed: OverallP95TickMs={current.OverallP95TickMs.ToString(CultureInfo.InvariantCulture)}ms");
        }

        return (diffs.Count == 0, diffs);
    }

    /// <summary>
    /// Runs a tight, deterministic combat/modifier step loop and returns one elapsed-ms sample
    /// per tick. Each iteration re-arms a DoT (so <see cref="DoTManager.Tick"/> always has live
    /// work) and recomputes a modifier-heavy combatant (the core per-tick aggregation cost).
    /// </summary>
    private static IReadOnlyList<double> MeasureCombatTickLatency(ContentRegistry catalog, ulong seed, int sampleTarget)
    {
        if (sampleTarget < 1) sampleTarget = 1;

        var rng = new SeededRng(seed == 0 ? 1UL : seed);

        var player = new Combatant("ProbePlayer", CombatantKind.Player, 40);
        for (int m = 0; m < 40; m++)
        {
            player.AddTemporaryModifier(new Modifier
            {
                Id = $"PROBE_MOD_{m}",
                Type = ProbeModifierTypes[m % ProbeModifierTypes.Length],
                Mode = (ModifierMode)(m % 5),
                AppliesTo = "All",
                Value = 0.01f * m
            });
        }
        player.RestoreFullResources();

        var target = new Combatant("ProbeTarget", CombatantKind.EliteMonster, 40);
        target.RestoreFullResources();

        var clock = new GameClock();
        var events = new EventBus(clock);
        var dots = new DoTManager();
        var map = new Dictionary<Guid, Combatant> { [player.Id] = player, [target.Id] = target };

        StatusEffectDefinition? dotDef = null;
        foreach (var def in catalog.StatusEffects.Values)
        {
            if (def.Category == StatusCategory.DamageOverTime) { dotDef = def; break; }
        }

        double dt = RuntimeConfig.FixedTickDelta;
        var samples = new List<double>(sampleTarget);

        while (samples.Count < sampleTarget)
        {
            if (!target.IsAlive) target.RestoreFullResources();
            if (dotDef is not null)
            {
                dots.ApplyStatus(dotDef, player, target, snapshottedDps: 250f, gameClockSeconds: clock.ElapsedSeconds, durationOverrideSeconds: 8f);
            }

            for (int t = 0; t < TickLoopLength && samples.Count < sampleTarget; t++)
            {
                var sw = Stopwatch.StartNew();
                clock.Advance(dt);
                player.RecomputeStats();
                rng.NextFloat();
                dots.Tick(dt, map, events);
                sw.Stop();
                samples.Add(sw.Elapsed.TotalMilliseconds);
            }
        }

        return samples;
    }

    private static string ScenarioFingerprint(ScenarioBenchmarkResult s) => string.Join('|',
        s.ScenarioId,
        s.TtkSeconds.ToString("R", CultureInfo.InvariantCulture),
        s.EffectiveDps.ToString("R", CultureInfo.InvariantCulture),
        s.DotSharePercent.ToString("R", CultureInfo.InvariantCulture),
        s.PeakConcurrentDots.ToString(CultureInfo.InvariantCulture),
        s.PlayerEhp.ToString("R", CultureInfo.InvariantCulture),
        s.Passed ? "1" : "0");

    private static double Percentile(double[] sorted, double p)
    {
        if (sorted.Length == 0) return 0.0;
        double rank = Math.Ceiling(p / 100.0 * sorted.Length);
        int idx = (int)Math.Clamp(rank - 1.0, 0, sorted.Length - 1);
        return sorted[idx];
    }

    /// <summary>Lowercase SHA-256 hex, first 16 chars — a stable cross-run fingerprint token.</summary>
    private static string Sha16(string input)
    {
        using SHA256 sha = SHA256.Create();
        byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(input));
        var hex = new StringBuilder(hash.Length * 2);
        for (int i = 0; i < hash.Length; i++) hex.Append(hash[i].ToString("x2"));
        return hex.ToString(0, 16);
    }
}
