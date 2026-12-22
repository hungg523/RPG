using Rpg.Content;
using Rpg.Godot.Adapters;
using Rpg.Godot.UI.Common;
using Rpg.Simulator;

static int PrintHelp()
{
    Console.WriteLine("Rpg.Simulator CLI — Deterministic Content Exporter, L1-L4 Validator, Balance Sim & UI Layout Exporter");
    Console.WriteLine("Flags:");
    Console.WriteLine("  --export-data         Export JSON schemas (`schemas/`) and canonical Slice data (`data/`)");
    Console.WriteLine("  --validate            Run L1 Schema, L2 CrossRef, L3 Semantic & L4 Lint validation");
    Console.WriteLine("  --sim                 Run 60Hz deterministic balance benchmarks (`report.json`)");
    Console.WriteLine("  --perf-probe          Run deterministic SHA-256 logic fingerprint & tick latency probe");
    Console.WriteLine("  --record              Save perf-probe baseline (`tests/perf-baseline.json`)");
    Console.WriteLine("  --compare             Compare perf-probe run against saved baseline");
    Console.WriteLine("  --export-ui-layouts   Export all 10 UI layout manifests (`screenshots/layouts/`)");
    return 0;
}

if (args.Contains("--help") || args.Contains("-h")) return PrintHelp();

bool runAll = args.Length == 0;
bool doExportData = runAll || args.Contains("--export-data");
bool doValidate = runAll || args.Contains("--validate");
bool doSim = runAll || args.Contains("--sim");
bool doPerfProbe = args.Contains("--perf-probe");
bool doRecord = args.Contains("--record");
bool doCompare = args.Contains("--compare");
bool doExportUi = runAll || args.Contains("--export-ui-layouts");

string repoRoot = Directory.GetCurrentDirectory();
if (!File.Exists(Path.Combine(repoRoot, "Rpg.sln")))
{
    string? dir = AppContext.BaseDirectory;
    while (!string.IsNullOrEmpty(dir) && !File.Exists(Path.Combine(dir, "Rpg.sln")))
    {
        dir = Path.GetDirectoryName(dir);
    }
    if (!string.IsNullOrEmpty(dir)) repoRoot = dir;
}

var catalog = SliceCatalogFactory.CreateSliceCatalog();
int exitCode = 0;

if (doExportData)
{
    string schemasDir = Path.Combine(repoRoot, "schemas");
    string dataDir = Path.Combine(repoRoot, "data");
    string assetsDir = Path.Combine(repoRoot, "assets");
    ContentJsonSerializer.ExportSchemasToDirectory(schemasDir);
    ContentJsonSerializer.ExportCatalogToDirectory(catalog, dataDir);
    AssetRegistry.ExportManifestToDirectory(catalog, assetsDir);
    Console.WriteLine($"[ExportData] Wrote schemas -> {schemasDir}");
    Console.WriteLine($"[ExportData] Wrote slice catalog -> {dataDir}");
    Console.WriteLine($"[ExportData] Wrote asset manifest -> {assetsDir}");
}

if (doValidate)
{
    string dataDir = Path.Combine(repoRoot, "data");
    var toValidate = Directory.Exists(dataDir) ? ContentJsonSerializer.LoadFromDirectory(dataDir) : catalog;
    var report = ContentValidator.Validate(toValidate, strictSliceCounts: true);
    Console.WriteLine($"[Validate] L1={report.L1SchemaPassed} L2={report.L2CrossRefPassed} L3={report.L3SemanticPassed} L4={report.L4LintPassed} Passed={report.Passed}");
    foreach (var w in report.Warnings) Console.WriteLine($"  WARN: {w}");
    foreach (var e in report.Errors) Console.WriteLine($"  ERR : {e}");
    if (!report.Passed) exitCode = 1;
}

if (doSim)
{
    var simReport = BalanceBenchmarkRunner.RunAll(catalog, seed: 42UL);
    string reportPath = Path.Combine(repoRoot, "report.json");
    File.WriteAllText(reportPath, simReport.ToDeterministicJson());
    Console.WriteLine($"[Sim] {simReport.SummaryText}");
    foreach (var s in simReport.Scenarios)
    {
        Console.WriteLine($"  - [{(s.Passed ? "PASS" : "FAIL")}] {s.ScenarioId} ({s.Archetype}): TTK={s.TtkSeconds}s DPS={s.EffectiveDps} DoT%={s.DotSharePercent}% Peaks={s.PeakConcurrentDots} EHP={s.PlayerEhp} ({s.Notes})");
    }
    if (!simReport.AllBenchmarksPassed) exitCode = 1;
}

if (doPerfProbe)
{
    var probeReport = PerfProbeRunner.Run(catalog, seed: 42UL, iterations: 3, maxTickMsBudget: 1.0);
    string baselinePath = Path.Combine(repoRoot, "tests", "perf-baseline.json");
    Console.WriteLine($"[PerfProbe] SHA256={probeReport.OverallLogicSha256} P95TickMs={probeReport.OverallP95TickMs:F4}ms LatencyPassed={probeReport.LatencyPassed}");
    if (!probeReport.LatencyPassed) exitCode = 1;
    if (doRecord)
    {
        PerfProbeRunner.SaveBaseline(baselinePath, probeReport);
        Console.WriteLine($"[PerfProbe] Recorded baseline -> {baselinePath}");
    }
    if (doCompare)
    {
        var (passed, diffs) = PerfProbeRunner.CompareBaseline(baselinePath, probeReport);
        Console.WriteLine($"[PerfProbe] Compare Passed={passed}");
        foreach (var d in diffs) Console.WriteLine($"  DIFF: {d}");
        if (!passed) exitCode = 1;
    }
}

if (doExportUi)
{
    string uiOutDir = Path.Combine(repoRoot, "screenshots", "layouts");
    UiLayoutCatalog.ExportAllLayoutsToDirectory(uiOutDir, 100f);
    UiLayoutCatalog.ExportAllLayoutsToDirectory(Path.Combine(uiOutDir, "scale_80"), 80f);
    UiLayoutCatalog.ExportAllLayoutsToDirectory(Path.Combine(uiOutDir, "scale_120"), 120f);

    string guidePath = Path.Combine(repoRoot, "screenshots", "README_UI_CAPTURE.md");
    File.WriteAllText(guidePath,
        "# UI Screenshot & Alignment Inspector Guide\n\n" +
        "Every `.tscn` scene in `src/Rpg.Godot/UI/` has a pre-embedded `ScreenshotHelper` overlay (`UiScreenshotHelper.cs` + `ui_screenshot_helper.gd`).\n\n" +
        "## Hotkeys (Runtime or Godot Editor `F6` Single Screen)\n" +
        "- `F11`: Toggle 8/32/64px grid overlay + 24px safe-margin border + hovered Control `Rect` inspector.\n" +
        "- `F12`: Auto-hide dev toolbar and save clean `1920x1080` PNG screenshot into `res://screenshots/`.\n" +
        "- `Shift + F12`: Capture clean PNG + cropped panel PNGs + live `.layout.json` node rect tree.\n" +
        "- `Ctrl + Shift + F12`: In `ScreenPreviewGallery.tscn`, batch-capture all 10 screens across 80% / 100% / 120% UI scales.\n");
    Console.WriteLine($"[ExportUiLayouts] Exported 10 canonical layout manifests (100% / 80% / 120%) -> {uiOutDir}");
}

return exitCode;
