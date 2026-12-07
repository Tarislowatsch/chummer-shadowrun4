# Reports the coverage of the executable lines a change adds or modifies in Chummer/*.cs.
# - runs under Windows PowerShell 5.1 and PowerShell 7
# - docs/BUILDING.md, "Diff coverage"

param(
    # Cobertura reports of every test run of the change.
    [Parameter(Mandatory)]
    [string[]]$Report,
    # The diff is taken against the merge base of this ref and HEAD.
    [string]$Base = 'origin/main',
    [double]$LineTarget = 95,
    [double]$BranchTarget = 80,
    # Markdown summary, e.g. $env:GITHUB_STEP_SUMMARY.
    [string]$Summary
)

Set-StrictMode -Version 3.0
$ErrorActionPreference = 'Stop'

# Added line numbers per repo-relative path, from the hunk headers of a zero-context diff.
function Get-ChangedLines([string]$Base) {
    $diff = & git diff --unified=0 --no-color --no-ext-diff "$Base...HEAD" -- 'Chummer/*.cs'
    if ($LASTEXITCODE) { throw "git diff against $Base failed." }
    $changed = [ordered]@{}
    $file = $null
    foreach ($line in $diff) {
        if ($line -match '^\+\+\+ (?:b/(.+)|/dev/null)$') {
            $file = $Matches[1]
        }
        elseif ($file -and $line -match '^@@ -\S+ \+(\d+)(?:,(\d+))? @@') {
            $start = [int]$Matches[1]
            $count = if ($Matches[2]) { [int]$Matches[2] } else { 1 }
            if (-not $changed.Contains($file)) { $changed[$file] = New-Object System.Collections.Generic.HashSet[int] }
            for ($n = $start; $n -lt $start + $count; $n++) { [void]$changed[$file].Add($n) }
        }
    }
    $changed
}

# - several reports of one commit: per method and line the best one counts
# - Cobertura does not say which branch ran: the result is a lower bound
function Get-LineCoverage([xml[]]$Reports, [string]$File) {
    $suffix = '/' + $File.ToLowerInvariant()
    $best = @{}
    foreach ($cobertura in $Reports) {
        foreach ($class in $cobertura.SelectNodes('//class')) {
            if (-not $class.filename.Replace('\', '/').ToLowerInvariant().EndsWith($suffix)) { continue }
            # The class repeats its methods' lines in a <lines> of its own.
            foreach ($method in $class.SelectNodes('methods/method')) {
                foreach ($node in $method.SelectNodes('lines/line')) {
                    $key = "$($class.name)|$($method.name)|$($method.signature)|$($node.number)"
                    $hit = [int]$node.hits -gt 0
                    $covered, $valid = 0, 0
                    if ($node.GetAttribute('condition-coverage') -match '\((\d+)/(\d+)\)') {
                        $covered, $valid = [int]$Matches[1], [int]$Matches[2]
                    }
                    $old = $best[$key]
                    if (-not $old -or $covered -gt $old.Covered -or ($hit -and -not $old.Hit)) {
                        $best[$key] = [pscustomobject]@{
                            Number  = [int]$node.number
                            Hit     = $hit -or ($old -and $old.Hit)
                            Covered = [Math]::Max($covered, $(if ($old) { $old.Covered } else { 0 }))
                            Valid   = $valid
                        }
                    }
                }
            }
        }
    }
    # A line in several methods, e.g. a lambda and its host, has distinct branches: they add up.
    $lines = @{}
    foreach ($entry in $best.Values) {
        if (-not $lines.ContainsKey($entry.Number)) {
            $lines[$entry.Number] = [pscustomobject]@{ Hit = $false; Covered = 0; Valid = 0 }
        }
        $line = $lines[$entry.Number]
        $line.Hit = $line.Hit -or $entry.Hit
        $line.Covered += $entry.Covered
        $line.Valid += $entry.Valid
    }
    $lines
}

# 3, 4, 5, 9 -> "3-5, 9"
function Format-Ranges([int[]]$Numbers) {
    $ranges = @()
    $sorted = @($Numbers | Sort-Object)
    for ($i = 0; $i -lt $sorted.Count; $i++) {
        $start = $sorted[$i]
        while ($i + 1 -lt $sorted.Count -and $sorted[$i + 1] -eq $sorted[$i] + 1) { $i++ }
        $ranges += if ($sorted[$i] -eq $start) { "$start" } else { "$start-$($sorted[$i])" }
    }
    $ranges -join ', '
}

function Format-Rate([int]$Covered, [int]$Valid) {
    if ($Valid -eq 0) { return 'n/a' }
    Format-Invariant '{0:0.0} % ({1}/{2})' (100.0 * $Covered / $Valid), $Covered, $Valid
}

function Format-Invariant([string]$Format, [object[]]$Arguments) {
    [string]::Format([Globalization.CultureInfo]::InvariantCulture, $Format, $Arguments)
}

$reports = foreach ($path in $Report) { [xml](Get-Content -LiteralPath $path -Raw -Encoding UTF8) }
$changed = Get-ChangedLines $Base

$rows = @()
$totals = @{ Lines = 0; Hit = 0; Covered = 0; Valid = 0 }
foreach ($file in $changed.Keys) {
    $coverage = Get-LineCoverage $reports $file
    # Lines missing from the report are not executable: blank, comment, declaration.
    $executable = @($changed[$file] | Where-Object { $coverage.ContainsKey($_) })
    if (-not $executable) { continue }
    $missed = @($executable | Where-Object { -not $coverage[$_].Hit })
    $partial = @($executable | Where-Object { $coverage[$_].Hit -and $coverage[$_].Covered -lt $coverage[$_].Valid })
    $covered = ($executable | ForEach-Object { $coverage[$_].Covered } | Measure-Object -Sum).Sum
    $valid = ($executable | ForEach-Object { $coverage[$_].Valid } | Measure-Object -Sum).Sum
    $totals.Lines += $executable.Count
    $totals.Hit += $executable.Count - $missed.Count
    $totals.Covered += $covered
    $totals.Valid += $valid
    $rows += [pscustomobject]@{
        File     = $file
        Lines    = Format-Rate ($executable.Count - $missed.Count) $executable.Count
        Branches = Format-Rate $covered $valid
        Missed   = Format-Ranges $missed
        Partial  = Format-Ranges $partial
    }
}

$verdicts = @()
if ($totals.Lines) {
    $lineRate = 100.0 * $totals.Hit / $totals.Lines
    if ($lineRate -lt $LineTarget) { $verdicts += Format-Invariant 'line coverage {0:0.0} % is below {1} %' $lineRate, $LineTarget }
}
if ($totals.Valid) {
    $branchRate = 100.0 * $totals.Covered / $totals.Valid
    if ($branchRate -lt $BranchTarget) { $verdicts += Format-Invariant 'branch coverage {0:0.0} % is below {1} %' $branchRate, $BranchTarget }
}

$md = @('## Diff coverage', '')
if (-not $totals.Lines) {
    $md += 'The change adds or modifies no executable line in `Chummer/*.cs`.'
}
else {
    $md += Format-Invariant 'Changed executable lines in `Chummer/*.cs`, target {0} % of lines and {1} % of branches.' $LineTarget, $BranchTarget
    $md += ''
    $md += '| File | Lines | Branches | Not run | Branches missed |'
    $md += '|---|---|---|---|---|'
    foreach ($row in $rows) {
        $md += "| ``$($row.File)`` | $($row.Lines) | $($row.Branches) | $($row.Missed) | $($row.Partial) |"
    }
    $md += "| **Total** | **$(Format-Rate $totals.Hit $totals.Lines)** | **$(Format-Rate $totals.Covered $totals.Valid)** | | |"
    $md += ''
    $md += if ($verdicts) { "Below target: $($verdicts -join ', ')." } else { 'Both targets met.' }
}

$md | ForEach-Object { Write-Host $_ }
if ($Summary) { $md | Add-Content -LiteralPath $Summary -Encoding UTF8 }
# Report only: a miss warns, it does not fail the run.
foreach ($verdict in $verdicts) { Write-Host "::warning title=Diff coverage::$verdict" }
