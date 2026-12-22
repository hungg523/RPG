#requires -Version 7.0
<#
.SYNOPSIS
    Zero-dependency architecture guard for the RPG solution (W1-A3).

.DESCRIPTION
    Enforces two classes of rules against the source tree:

      * Hard-zero rules (src/Rpg.Core/**): these must ALWAYS be 0.
          - godot-in-core             : no "Godot" leakage into pure C# core (D-T04 golden rule)
          - unseeded-random-in-core   : no "new Random(" (use SeededRng, D-T03 determinism)
          - wallclock-in-core         : no "DateTime.Now" / "DateTime.UtcNow" (game clock only)
          - async-in-combat-core      : no "async " inside Combat/Skills/AI/Status/Modifiers (D-T02)

      * Ratcheted budget rules (src/Rpg.Content/**): the current count may not EXCEED the
        recorded baseline. Growth is what trips the guard, so new debt is caught while
        pay-down is encouraged (re-run with -UpdateBaseline to ratchet the budget down).
          - hardcoded-vi-strings  : lines carrying Vietnamese diacritics in content code

    Comment-only lines (leading //, /* or *) never count toward any rule.

.PARAMETER UpdateBaseline
    Recompute every count from the working tree and overwrite tools/arch-baseline.json.

.PARAMETER VerboseOutput
    Emit per-file findings and the exact matched lines.

.EXAMPLE
    pwsh -File tools/arch-guard.ps1
    pwsh -File tools/arch-guard.ps1 -UpdateBaseline
#>
[CmdletBinding()]
param(
    [switch]$UpdateBaseline,
    [switch]$VerboseOutput
)

$ErrorActionPreference = 'Stop'

$root         = Split-Path -Parent $PSScriptRoot
$coreRoot     = Join-Path $root 'src/Rpg.Core'
$contentRoot  = Join-Path $root 'src/Rpg.Content'
$apiRoot      = Join-Path $root 'src/Rpg.Api'
$baselinePath = Join-Path $PSScriptRoot 'arch-baseline.json'

# Comment-only line detector (shared by every rule).
$commentOnlyPattern = '^\s*(//|/\*|\*)'

# Vietnamese diacritic characters. Built from explicit code points (no literal non-ASCII in
# this source file, no "\u" tokens that any preprocessor could rewrite) into a single .NET
# regex character class. Ranges covered:
#   00C0-00FF  Latin-1 Supplement   (grave/acute/tilde base vowels, etc.)
#   0102/03 0110/11 01A0/01 01AF/B0  Latin Extended-A  (Ă ă, Đ đ, Ơ ơ, Ư ư)
#   1EA0-1EFF  Latin Extended Additional  (Vietnamese-specific precomposed block)
$viDiacriticPattern = '[' +
    [char]0x00C0 + '-' + [char]0x00FF +
    [char]0x0102 + [char]0x0103 +
    [char]0x0110 + [char]0x0111 +
    [char]0x01A0 + [char]0x01A1 +
    [char]0x01AF + [char]0x01B0 +
    [char]0x1EA0 + '-' + [char]0x1EFF + ']'

function Get-SourceFiles {
    param([string]$BasePath)
    if (-not (Test-Path -LiteralPath $BasePath)) { return @() }
    return @(Get-ChildItem -LiteralPath $BasePath -Recurse -Filter '*.cs' -File |
        Where-Object { $_.FullName -notmatch '[\\/](bin|obj)[\\/]' })
}

function Read-Lines {
    param([string]$Path)
    return @(Get-Content -LiteralPath $Path -Encoding UTF8)
}

# ---------------------------------------------------------------------------
# Rule definitions. Each returns an array of findings (PSCustomObject with
# Rule / File / LineNo / Text).
# ---------------------------------------------------------------------------

function Find-CorePattern {
    param([string]$RuleName, [string]$Regex)
    $hits = @()
    foreach ($f in Get-SourceFiles $coreRoot) {
        $lines = Read-Lines $f.FullName
        for ($i = 0; $i -lt $lines.Count; $i++) {
            $line = $lines[$i]
            if ($line -match $commentOnlyPattern) { continue }
            if ($line -match $Regex) {
                $hits += [pscustomobject]@{
                    Rule   = $RuleName
                    File   = $f.FullName
                    LineNo = $i + 1
                    Text   = $line.Trim()
                }
            }
        }
    }
    return $hits
}

function Find-AsyncInCombatCore {
    $subfolders = @('Combat', 'Skills', 'AI', 'Status', 'Modifiers')
    $hits = @()
    foreach ($f in Get-SourceFiles $coreRoot) {
        $rel = $f.FullName.Substring($coreRoot.Length).TrimStart('\', '/')
        $inCombat = $false
        foreach ($sub in $subfolders) {
            if ($rel -match ('^' + [regex]::Escape($sub) + '[\\/]')) { $inCombat = $true; break }
        }
        if (-not $inCombat) { continue }

        $lines = Read-Lines $f.FullName
        for ($i = 0; $i -lt $lines.Count; $i++) {
            $line = $lines[$i]
            if ($line -match $commentOnlyPattern) { continue }
            if ($line -match '\basync\s+') {
                $hits += [pscustomobject]@{
                    Rule   = 'async-in-combat-core'
                    File   = $f.FullName
                    LineNo = $i + 1
                    Text   = $line.Trim()
                }
            }
        }
    }
    return $hits
}

function Measure-HardcodedViStrings {
    $count = 0
    foreach ($f in Get-SourceFiles $contentRoot) {
        $lines = Read-Lines $f.FullName
        for ($i = 0; $i -lt $lines.Count; $i++) {
            $line = $lines[$i]
            if ($line -match $commentOnlyPattern) { continue }   # exclude VietnameseLocale comment-only lines
            if ($line -match $viDiacriticPattern) { $count++ }
        }
    }
    return $count
}

# ---------------------------------------------------------------------------
# Evaluate
# ---------------------------------------------------------------------------

function Find-ApiEnsureCreated {
    $hits = @()
    foreach ($f in Get-SourceFiles $apiRoot) {
        if ($f.FullName -match '[\\/]Migrations[\\/]') { continue }
        $lines = Read-Lines $f.FullName
        for ($i = 0; $i -lt $lines.Count; $i++) {
            $line = $lines[$i]
            if ($line -match $commentOnlyPattern) { continue }
            if ($line -match '\bEnsureCreated(Async)?\s*\(') {
                $hits += [pscustomobject]@{
                    Rule   = 'ensurecreated-in-api'
                    File   = $f.FullName
                    LineNo = $i + 1
                    Text   = $line.Trim()
                }
            }
        }
    }
    return $hits
}

$hardZeroFindings = @(
    Find-CorePattern -RuleName 'godot-in-core'           -Regex '\bGodot\b'
    Find-CorePattern -RuleName 'unseeded-random-in-core' -Regex '(new\s+Random\s*\(|Random\.Shared)'
    Find-CorePattern -RuleName 'wallclock-in-core'       -Regex '\bDateTime(Offset)?\.(Utc)?Now\b'
    Find-AsyncInCombatCore
    Find-ApiEnsureCreated
)

$hardZeroCounts = [ordered]@{
    'godot-in-core'           = @($hardZeroFindings | Where-Object { $_.Rule -eq 'godot-in-core' }).Count
    'unseeded-random-in-core' = @($hardZeroFindings | Where-Object { $_.Rule -eq 'unseeded-random-in-core' }).Count
    'wallclock-in-core'       = @($hardZeroFindings | Where-Object { $_.Rule -eq 'wallclock-in-core' }).Count
    'async-in-combat-core'    = @($hardZeroFindings | Where-Object { $_.Rule -eq 'async-in-combat-core' }).Count
    'ensurecreated-in-api'    = @($hardZeroFindings | Where-Object { $_.Rule -eq 'ensurecreated-in-api' }).Count
}

$viCount       = Measure-HardcodedViStrings
$currentBudget = [ordered]@{ 'hardcoded-vi-strings' = $viCount }

if ($VerboseOutput) {
    Write-Host '== Hard-zero findings =='
    if ($hardZeroFindings.Count -eq 0) { Write-Host '  (none)' }
    foreach ($h in $hardZeroFindings) {
        $rel = $h.File
        if ($rel.StartsWith($root)) { $rel = $rel.Substring($root.Length).TrimStart('\', '/') }
        Write-Host ("  [{0}] {1}:{2}  {3}" -f $h.Rule, $rel, $h.LineNo, $h.Text)
    }
    Write-Host ''
}

# --- Update-baseline mode: persist current counts and exit 0 ---
if ($UpdateBaseline) {
    $baseline = [ordered]@{
        hardZero = $hardZeroCounts
        budget   = $currentBudget
    }
    $json = $baseline | ConvertTo-Json -Depth 5
    Set-Content -LiteralPath $baselinePath -Value $json -Encoding UTF8
    Write-Host "[arch-guard] Baseline written -> $baselinePath"
    foreach ($k in $hardZeroCounts.Keys) { Write-Host ("  {0} = {1}" -f $k, $hardZeroCounts[$k]) }
    Write-Host ("  hardcoded-vi-strings (budget) = {0}" -f $viCount)
    exit 0
}

# --- Enforce mode ---
$failures = [System.Collections.Generic.List[string]]::new()

# Hard-zero rules must be 0 regardless of the recorded baseline.
foreach ($k in $hardZeroCounts.Keys) {
    if ($hardZeroCounts[$k] -gt 0) {
        $failures.Add("hard-zero rule '$k' found $($hardZeroCounts[$k]) violation(s)")
    }
}

# Budget rules require a baseline and must not exceed it.
if (-not (Test-Path -LiteralPath $baselinePath)) {
    $failures.Add("baseline file not found: $baselinePath (run with -UpdateBaseline)")
}
else {
    $baseline      = Get-Content -LiteralPath $baselinePath -Raw -Encoding UTF8 | ConvertFrom-Json
    $budgetBaseline = $baseline.budget
    foreach ($name in $currentBudget.Keys) {
        $limit = $budgetBaseline.$name
        if ($null -eq $limit) {
            $failures.Add("budget rule '$name' missing from baseline")
            continue
        }
        $cur = $currentBudget[$name]
        if ($VerboseOutput) {
            Write-Host ("budget '{0}': current={1} baseline={2}" -f $name, $cur, $limit)
        }
        if ($cur -gt [int]$limit) {
            $failures.Add("budget rule '$name' regressed: $cur > baseline $limit")
        }
    }
}

if ($failures.Count -gt 0) {
    Write-Host '[arch-guard] FAILED' -ForegroundColor Red
    foreach ($f in $failures) { Write-Host "  - $f" -ForegroundColor Red }
    exit 1
}

Write-Host '[arch-guard] PASSED' -ForegroundColor Green
Write-Host ("  hard-zero: all clear | hardcoded-vi-strings: {0}" -f $viCount)
exit 0
