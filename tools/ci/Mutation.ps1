# Mutates the lines a change adds or modifies in Chummer/*.cs and runs the test classes it changes.
# - runs under Windows PowerShell 5.1 and PowerShell 7
# - docs/BUILDING.md, "Mutation tests"

param(
    # The diff is taken against the merge base of this ref and HEAD.
    [string]$Base = 'origin/main',
    # Stryker builds the solution itself and finds no MSBuild on its own.
    [string]$MSBuildPath = $(Get-Command msbuild -ErrorAction Ignore | ForEach-Object Source),
    [string]$Output = 'mutation',
    # Markdown summary, e.g. $env:GITHUB_STEP_SUMMARY.
    [string]$Summary,
    # One part of the changed lines, index/total: run without a report of its own.
    [string]$Shard = '0/1',
    # Leaves a readable report when the run is killed. Opens a browser: Stryker's option does.
    [switch]$KeepPartial,
    # - read instead of running Stryker: a mutation-report.json or a folder of them
    # - a parent folder named *-<index>-of-<total>, as CI names its artifacts, tells the part
    [string]$FromReport
)

Set-StrictMode -Version 3.0
$ErrorActionPreference = 'Stop'

Import-Module (Join-Path $PSScriptRoot 'ChangedLines.psm1') -Force
Import-Module (Join-Path $PSScriptRoot 'StrykerProgress.psm1') -Force

$TestProject = 'tests/Chummer.GoldenMaster.Tests'
$MinutesFile = 'minutes.txt'
$TestedFile = 'tested.txt'
$Statuses = 'Killed', 'Survived', 'Timeout', 'CompileError', 'RuntimeError'

# - Stryker takes character positions in the text without its BOM, not line numbers
# - a span ends at the line break of its last line
function Get-Spans([string]$File, [int[]]$Lines) {
    $text = [IO.File]::ReadAllText((Resolve-Path -LiteralPath $File), [Text.Encoding]::UTF8)
    $starts = New-Object System.Collections.Generic.List[int]
    $starts.Add(0)
    for ($i = $text.IndexOf("`n"); $i -ge 0; $i = $text.IndexOf("`n", $i + 1)) {
        $starts.Add($i + 1)
    }
    # A final line break starts no further line.
    $lineCount = if ($text.EndsWith("`n")) { $starts.Count - 1 } else { $starts.Count }
    $starts.Add($text.Length + 1)
    $spans = foreach ($run in @(Get-Runs $Lines)) {
        if ($run[1] -gt $lineCount) {
            throw "$File has $lineCount lines, the diff names line $($run[1]): commit first."
        }
        $end = $starts[$run[1]] - 1
        if ($end -gt 0 -and $end -le $text.Length -and $text[$end - 1] -eq "`r") { $end-- }
        '{' + $starts[$run[0] - 1] + '..' + $end + '}'
    }
    -join $spans
}

function Write-Report([string[]]$Lines) {
    $Lines | ForEach-Object { Write-Host $_ }
    if ($Summary) { $Lines | Add-Content -LiteralPath $Summary -Encoding UTF8 }
}

# The mutants of a report. A run that was killed leaves only the HTML from before its first mutant.
# - the statuses then come from the lines of Format-StrykerLog
# - they cannot tell a timeout from a survivor
function Read-Report([string]$Path) {
    $text = [IO.File]::ReadAllText($Path, [Text.Encoding]::UTF8)
    $result = [pscustomobject]@{ Files = $null; Tested = 0; Pending = 0 }
    if ($Path -like '*.html') {
        $match = [regex]::Match($text, '(?m)^\s*app\.report = (.*);\s*$')
        if (-not $match.Success) { throw "$Path holds no report." }
        # Stryker splits the string at every "<".
        $text = $match.Groups[1].Value.Replace('<" + "', '<')
    }
    $result.Files = @(($text | ConvertFrom-Json).files.PSObject.Properties)
    if ($Path -notlike '*.html') { return $result }

    $statuses = @{}
    $log = Join-Path (Split-Path $Path) $TestedFile
    foreach ($line in @(Get-Content -LiteralPath $log -ErrorAction Ignore)) {
        if ($line -match 'left: (\d+): .*, (a|no) test failed$') {
            $statuses[$Matches[1]] = if ($Matches[2] -eq 'a') { 'Killed' } else { 'Survived' }
        }
    }
    foreach ($mutant in @($result.Files | ForEach-Object { $_.Value.mutants })) {
        if ($mutant.status -ne 'Pending') { continue }
        if ($statuses.ContainsKey([string]$mutant.id)) {
            $mutant.status = $statuses[[string]$mutant.id]
            $result.Tested++
        }
        else { $result.Pending++ }
    }
    $result
}

function Get-Count([hashtable]$Counts, [string]$Status) {
    if ($Counts.ContainsKey($Status)) { $Counts[$Status] } else { 0 }
}

$changed = Get-ChangedLines $Base 'Chummer/*.cs'
if (-not $changed.Count) {
    Write-Report '## Mutation tests', '', 'The change adds or modifies no line in `Chummer/*.cs`.'
    return
}

# A test class is named like its file.
$classes = @(foreach ($file in (Get-ChangedLines $Base "$TestProject/*Tests.cs").Keys) {
    [IO.Path]::GetFileNameWithoutExtension($file)
})
if (-not $classes) {
    Write-Report '## Mutation tests', '',
        "The change modifies ``Chummer/*.cs`` but no test class in ``$TestProject``: no tests run."
    Write-Host '::warning title=Mutation tests::No changed test class for the changed lines.'
    return
}

# Report file per part.
$reports = @{}
if ($FromReport) {
    $count = 1
    # The JSON comes last: it replaces the HTML of the same part.
    foreach ($file in @(Get-ChildItem -Path $FromReport -Recurse -File -Filter 'mutation-report.*' |
        Where-Object Extension -in '.html', '.json' | Sort-Object Extension)) {
        $index = 0
        if ($file.Directory.Name -match '-(\d+)-of-(\d+)$') {
            $index = [int]$Matches[1]
            $count = [int]$Matches[2]
        }
        $reports[$index] = $file.FullName
    }
    $parts = @(Split-ChangedLines $changed $count)
}
else {
    $index, $count = $Shard -split '/' | ForEach-Object { [int]$_ }
    $parts = @(Split-ChangedLines $changed $count)
    $mine = $parts[$index].Lines
    if (-not $mine.Count) {
        Write-Host "Nothing left for part $Shard."
        return
    }

    if (-not $MSBuildPath) { throw 'No MSBuild found: pass -MSBuildPath.' }

    $root = (& git rev-parse --show-toplevel).Trim()
    # A report left from an earlier run must not be read as this one's.
    Remove-Item -LiteralPath $Output -Recurse -Force -ErrorAction Ignore
    $outputDir = (New-Item -ItemType Directory -Force $Output).FullName
    $config = @{
        'stryker-config' = [ordered]@{
            'solution'          = Join-Path $root 'ChummerCS.sln'
            'project'           = 'Chummer.csproj'
            'test-projects'     = @(
                Join-Path $root "$TestProject/Chummer.GoldenMaster.Tests.csproj")
            'configuration'     = 'Debug'
            'target-framework'  = 'net48'
            'mutate'            = @(foreach ($file in $mine.Keys) {
                '**/' + $file + (Get-Spans $file @($mine[$file]))
            })
            # The dots keep SpiritControlTests from matching SpiritControlTestsOld.
            'test-case-filter'  = ($classes |
                ForEach-Object { "FullyQualifiedName~.$_." }) -join '|'
            # perTest measures the whole golden master first: 19 min for any number of mutants.
            'coverage-analysis' = 'off'
            # Two test runs at once share data/: they kill each other's mutants.
            'concurrency'       = 1
            'reporters'         = @('json', 'html')
            # Format-StrykerLog needs it.
            'verbosity'         = 'debug'
        }
    }
    $configFile = Join-Path $outputDir 'stryker-config.json'
    [IO.File]::WriteAllText($configFile, ($config | ConvertTo-Json -Depth 5))

    & dotnet tool restore
    if ($LASTEXITCODE) { throw 'dotnet tool restore failed.' }

    # --msbuild-path is refused in the config file.
    $watch = [Diagnostics.Stopwatch]::StartNew()
    $rawLog = Join-Path $outputDir 'stryker.log'
    $testedLog = Join-Path (New-Item -ItemType Directory -Force (Join-Path $outputDir 'reports')).FullName $TestedFile
    $partial = @(if ($KeepPartial) { '--open-report:html' })
    & dotnet tool run dotnet-stryker --config-file $configFile --msbuild-path $MSBuildPath `
        --output $outputDir --skip-version-check @partial | Tee-Object -FilePath $rawLog | Format-StrykerLog |
        ForEach-Object {
            # Closed after every line: the run can be killed at any time.
            if ($_ -like 'Mutant * of *') { [IO.File]::AppendAllText($testedLog, "$_`n") }
            $_
        } | Out-Host
    if ($LASTEXITCODE) {
        # The filter may have hidden the reason.
        Write-Host "The last lines of Stryker's unfiltered log:"
        Get-Content -LiteralPath $rawLog -Tail 50 -ErrorAction Ignore | Write-Host
        throw "Stryker failed with exit code $LASTEXITCODE."
    }
    # Beside the report, so that it reaches the summary with it.
    [IO.File]::WriteAllText((Join-Path $outputDir "reports/$MinutesFile"), [string][int]$watch.Elapsed.TotalMinutes)

    # The parts are reported together, see -FromReport.
    if ($count -gt 1) { return }
    $reports[0] = Join-Path $outputDir 'reports/mutation-report.json'
}

$counts = @{}
$survivors = @()
$tested = @{}
$inReport = @{}
$untested = @()
$cut = @()
$times = @()
for ($index = 0; $index -lt $count; $index++) {
    $lines = $parts[$index].Lines
    if (-not $reports.ContainsKey($index)) {
        $untested += @(foreach ($file in $lines.Keys) { "| ``$file`` | $(Format-Ranges $lines[$file]) |" })
        continue
    }
    $minutes = Join-Path (Split-Path $reports[$index]) $MinutesFile
    if (Test-Path -LiteralPath $minutes) { $times += "part $index $(Get-Content -LiteralPath $minutes) min" }
    $report = Read-Report $reports[$index]
    if ($report.Pending) {
        $cut += "- part ${index}: $($report.Tested) of $($report.Tested + $report.Pending) mutants tested"
    }
    foreach ($entry in $report.Files) {
        $path = $entry.Name.Replace('\', '/')
        $file = $lines.Keys |
            Where-Object { $path.EndsWith('/' + $_, [StringComparison]::OrdinalIgnoreCase) } |
            Select-Object -First 1
        if (-not $file) { continue }
        # - line numbers from another commit would point at other code
        # - without a mutant there are none, and Stryker may leave the source out
        if ($FromReport -and @($entry.Value.mutants).Count) {
            $source = [IO.File]::ReadAllText((Resolve-Path -LiteralPath $file), [Text.Encoding]::UTF8)
            if (($source -replace "`r`n", "`n") -cne ($entry.Value.source -replace "`r`n", "`n")) {
                throw "$file differs from the report's source: " +
                    'check out the commit the report was made on.'
            }
        }
        $inReport["$index $file"] = $true
        # - Stryker places a mutant only if it lies wholly inside a span
        # - safe mode marks whole methods as compile errors, in every part
        $mutants = @($entry.Value.mutants | Where-Object {
            $_.status -ne 'Ignored' -and $lines[$file].Contains([int]$_.location.start.line)
        })
        foreach ($mutant in $mutants) {
            if (-not $counts.ContainsKey($file)) { $counts[$file] = @{} }
            $counts[$file][$mutant.status] = 1 + (Get-Count $counts[$file] $mutant.status)
            # - only a mutant a test ran against counts
            # - only its first line: a block mutant spans a whole body
            if ($mutant.status -in 'Killed', 'Survived', 'Timeout') {
                if (-not $tested.ContainsKey($file)) {
                    $tested[$file] = New-Object 'System.Collections.Generic.HashSet[int]'
                }
                [void]$tested[$file].Add([int]$mutant.location.start.line)
            }
            if ($mutant.status -ne 'Survived') { continue }
            $replacement = ''
            if ($mutant.PSObject.Properties['replacement']) {
                $replacement = ($mutant.replacement -replace '\s+', ' ').Trim() -replace '\|', '\|'
            }
            $line = [int]$mutant.location.start.line
            $survivors += [pscustomobject]@{
                File = $file
                Line = $line
                Row  = "| ``$file`` | $line | $($mutant.mutatorName) | ``$replacement`` |"
            }
        }
    }
}
$survivors = @($survivors | Sort-Object File, Line | ForEach-Object Row)

$rows = @(foreach ($file in $changed.Keys) {
    if (-not $counts.ContainsKey($file)) { continue }
    $total = ($counts[$file].Values | Measure-Object -Sum).Sum
    $cells = foreach ($status in $Statuses) { Get-Count $counts[$file] $status }
    $other = $total - ($cells | Measure-Object -Sum).Sum
    "| ``$file`` | $total | $($cells -join ' | ') | $other |"
})

$unmutated = @(foreach ($file in @($changed.Keys | Sort-Object)) {
    $text = [IO.File]::ReadAllLines((Resolve-Path -LiteralPath $file), [Text.Encoding]::UTF8)
    $unhit = @()
    $missing = $false
    foreach ($index in $reports.Keys) {
        $lines = $parts[$index].Lines
        if (-not $lines.Contains($file)) { continue }
        # A file outside the report cannot be matched to the report's lines.
        if ($FromReport -and -not $inReport.ContainsKey("$index $file")) {
            $missing = $true
            continue
        }
        $unhit += @($lines[$file] | Where-Object {
            (Test-Mutable $text[$_ - 1]) -and
                -not ($tested.ContainsKey($file) -and $tested[$file].Contains([int]$_))
        })
    }
    if ($missing) { "| ``$file`` | not in the report, check every changed line |" }
    elseif ($unhit) { "| ``$file`` | $(Format-Ranges $unhit) |" }
})

$names = ($classes | ForEach-Object { '`' + $_ + '`' }) -join ', '
$md = @('## Mutation tests', '', "Changed lines in ``Chummer/*.cs`` against $names.", '')
if ($times) { $md += "Duration: $($times -join ', ').", '' }
if ($untested) {
    $md += 'Not tested, their part ended without a report:', ''
    $md += '| File | Lines |'
    $md += '|---|---|'
    $md += $untested
    $md += ''
}
if ($cut) {
    $md += 'Ended early, the mutants not reached count as other and a timeout as survived:', ''
    $md += $cut
    $md += ''
}
if (-not $rows -and -not $untested) {
    $md += 'Stryker placed no mutant on the changed lines.'
}
elseif ($rows) {
    $columns = @('File', 'Mutants') + $Statuses + 'Other'
    $md += '| ' + ($columns -join ' | ') + ' |'
    $md += '|' + ('---|' * $columns.Count)
    $md += $rows
    if ($survivors) {
        $md += '', 'Survivors, each to be checked by hand:', ''
        $md += '| File | Line | Mutator | Replacement |'
        $md += '|---|---|---|---|'
        $md += $survivors
    }
}
if ($unmutated) {
    $md += '', 'Changed lines without a tested mutant, each to be checked by hand:', ''
    $md += '| File | Lines |'
    $md += '|---|---|'
    $md += $unmutated
}
Write-Report $md
if ($untested) {
    Write-Host '::warning title=Mutation tests::A part ended without a report.'
}
if ($cut) {
    Write-Host '::warning title=Mutation tests::A part ended before its last mutant.'
}
# Report only: a survivor warns, it does not fail the run.
if ($survivors) {
    Write-Host "::warning title=Mutation tests::$($survivors.Count) mutants survived."
}
