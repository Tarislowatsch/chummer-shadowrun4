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
    # A finished mutation-report.json, e.g. from a run's artifact: read instead of running Stryker.
    [string]$FromReport
)

Set-StrictMode -Version 3.0
$ErrorActionPreference = 'Stop'

Import-Module (Join-Path $PSScriptRoot 'ChangedLines.psm1') -Force

$TestProject = 'tests/Chummer.GoldenMaster.Tests'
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
if (-not $classes -and -not $FromReport) {
    Write-Report '## Mutation tests', '',
        "The change modifies ``Chummer/*.cs`` but no test class in ``$TestProject``: no tests run."
    Write-Host '::warning title=Mutation tests::No changed test class for the changed lines.'
    return
}

if ($FromReport) {
    $reportFile = $FromReport
}
else {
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
            'mutate'            = @(foreach ($file in $changed.Keys) {
                '**/' + $file + (Get-Spans $file @($changed[$file]))
            })
            # The dots keep SpiritControlTests from matching SpiritControlTestsOld.
            'test-case-filter'  = ($classes |
                ForEach-Object { "FullyQualifiedName~.$_." }) -join '|'
            # perTest measures the whole golden master first: 19 min for any number of mutants.
            'coverage-analysis' = 'off'
            # Two test runs at once share data/: they kill each other's mutants.
            'concurrency'       = 1
            'reporters'         = @('progress', 'json', 'html')
        }
    }
    $configFile = Join-Path $outputDir 'stryker-config.json'
    [IO.File]::WriteAllText($configFile, ($config | ConvertTo-Json -Depth 5))

    & dotnet tool restore
    if ($LASTEXITCODE) { throw 'dotnet tool restore failed.' }

    # --msbuild-path is refused in the config file.
    & dotnet tool run dotnet-stryker --config-file $configFile --msbuild-path $MSBuildPath `
        --output $outputDir --skip-version-check
    if ($LASTEXITCODE) { throw "Stryker failed with exit code $LASTEXITCODE." }

    $reportFile = Join-Path $outputDir 'reports/mutation-report.json'
}
$report = Get-Content -LiteralPath $reportFile -Raw -Encoding UTF8 | ConvertFrom-Json
$rows = @()
$survivors = @()
$tested = @{}
$inReport = @{}
foreach ($entry in $report.files.PSObject.Properties) {
    $path = $entry.Name.Replace('\', '/')
    $file = $changed.Keys |
        Where-Object { $path.EndsWith('/' + $_, [StringComparison]::OrdinalIgnoreCase) } |
        Select-Object -First 1
    if (-not $file) { continue }
    # Line numbers from another commit would point at other code.
    if ($FromReport) {
        $source = [IO.File]::ReadAllText((Resolve-Path -LiteralPath $file), [Text.Encoding]::UTF8)
        if (($source -replace "`r`n", "`n") -cne ($entry.Value.source -replace "`r`n", "`n")) {
            throw "$file differs from the report's source: " +
                'check out the commit the report was made on.'
        }
    }
    $inReport[$file] = $true
    # - Stryker places a mutant only if it lies wholly inside a span
    # - safe mode marks whole methods as compile errors, changed or not
    $mutants = @($entry.Value.mutants | Where-Object {
        $_.status -ne 'Ignored' -and $changed[$file].Contains([int]$_.location.start.line)
    })
    if (-not $mutants) { continue }
    $counts = @{}
    foreach ($mutant in $mutants) {
        $counts[$mutant.status] = 1 + (Get-Count $counts $mutant.status)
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
        $line = $mutant.location.start.line
        $survivors += "| ``$file`` | $line | $($mutant.mutatorName) | ``$replacement`` |"
    }
    $cells = foreach ($status in $Statuses) { Get-Count $counts $status }
    $other = $mutants.Count - ($cells | Measure-Object -Sum).Sum
    $rows += "| ``$file`` | $($mutants.Count) | $($cells -join ' | ') | $other |"
}

# Why lines go unmutated: docs/BUILDING.md, "Lines without a mutant".
$nothingToMutate = '^\s*(' + (@(
    '',
    '(//|#).*',
    '/\*([^*]|\*(?!/))*(\*/)?',
    '(\[([^\]"]|"[^"]*")*\]\s*)+',
    '[{}();,\s]+',
    '\}?\s*(else|try|finally|do|catch(\s*\([^)]*\))?)\s*\{?'
) -join '|') + ')\s*$'
$unmutated = @(foreach ($file in @($changed.Keys | Sort-Object)) {
    # A file outside the report cannot be matched to the report's lines.
    if ($FromReport -and -not $inReport.ContainsKey($file)) {
        "| ``$file`` | not in the report, check every changed line |"
        continue
    }
    $text = [IO.File]::ReadAllLines((Resolve-Path -LiteralPath $file), [Text.Encoding]::UTF8)
    $lines = @($changed[$file] | Where-Object {
        $text[$_ - 1] -cnotmatch $nothingToMutate -and
            -not ($tested.ContainsKey($file) -and $tested[$file].Contains([int]$_))
    })
    if ($lines) { "| ``$file`` | $(Format-Ranges $lines) |" }
})

$names = ($classes | ForEach-Object { '`' + $_ + '`' }) -join ', '
$against = if ($names) { " against $names" } else { ', no changed test class' }
$md = @('## Mutation tests', '', "Changed lines in ``Chummer/*.cs``$against.", '')
if (-not $rows) {
    $md += 'Stryker placed no mutant on the changed lines.'
}
else {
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
# Report only: a survivor warns, it does not fail the run.
if ($survivors) {
    Write-Host "::warning title=Mutation tests::$($survivors.Count) mutants survived."
}
