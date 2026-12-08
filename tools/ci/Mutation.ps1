# Mutates the lines a change adds or modifies in Chummer/*.cs and runs the test classes it changes.
# - runs under Windows PowerShell 5.1 and PowerShell 7
# - docs/BUILDING.md, "Mutation tests"

param(
    # The diff is taken against the merge base of this ref and HEAD.
    [string]$Base = 'origin/main',
    # Stryker builds the solution itself and finds no MSBuild on its own.
    [string]$MSBuildPath = $(Get-Command msbuild -ErrorAction Ignore | Select-Object -ExpandProperty Source),
    [string]$Output = 'mutation',
    # Markdown summary, e.g. $env:GITHUB_STEP_SUMMARY.
    [string]$Summary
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
    for ($i = $text.IndexOf("`n"); $i -ge 0; $i = $text.IndexOf("`n", $i + 1)) { $starts.Add($i + 1) }
    $starts.Add($text.Length + 1)
    $spans = ''
    $sorted = @($Lines | Where-Object { $_ -lt $starts.Count } | Sort-Object)
    for ($i = 0; $i -lt $sorted.Count; $i++) {
        $first = $sorted[$i]
        while ($i + 1 -lt $sorted.Count -and $sorted[$i + 1] -eq $sorted[$i] + 1) { $i++ }
        $end = $starts[$sorted[$i]] - 1
        if ($end -gt 0 -and $end -le $text.Length -and $text[$end - 1] -eq "`r") { $end-- }
        $spans += '{' + $starts[$first - 1] + '..' + $end + '}'
    }
    $spans
}

function Write-Report([string[]]$Lines) {
    $Lines | ForEach-Object { Write-Host $_ }
    if ($Summary) { $Lines | Add-Content -LiteralPath $Summary -Encoding UTF8 }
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
    Write-Report '## Mutation tests', '', "The change modifies ``Chummer/*.cs`` but no test class in ``$TestProject``: no tests to run."
    Write-Host '::warning title=Mutation tests::No changed test class to run against the changed lines.'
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
        'test-projects'     = @(Join-Path $root "$TestProject/Chummer.GoldenMaster.Tests.csproj")
        'configuration'     = 'Debug'
        'target-framework'  = 'net48'
        'mutate'            = @(foreach ($file in $changed.Keys) { '**/' + $file + (Get-Spans $file @($changed[$file])) })
        # - the dots keep SpiritControlTests from matching SpiritControlTestsOld
        'test-case-filter'  = ($classes | ForEach-Object { "FullyQualifiedName~.$_." }) -join '|'
        # - perTest measures the whole golden master first: 19 min for any number of mutants
        'coverage-analysis' = 'off'
        # - two test runs at once share data/: they kill each other's mutants
        'concurrency'       = 1
        'reporters'         = @('progress', 'json', 'html')
    }
}
$configFile = Join-Path $outputDir 'stryker-config.json'
[IO.File]::WriteAllText($configFile, ($config | ConvertTo-Json -Depth 5))

& dotnet tool restore
if ($LASTEXITCODE) { throw 'dotnet tool restore failed.' }

# --msbuild-path is refused in the config file.
& dotnet tool run dotnet-stryker --config-file $configFile --msbuild-path $MSBuildPath --output $outputDir --skip-version-check
if ($LASTEXITCODE) { throw "Stryker failed with exit code $LASTEXITCODE." }

$report = Get-Content -LiteralPath (Join-Path $outputDir 'reports/mutation-report.json') -Raw -Encoding UTF8 | ConvertFrom-Json
$rows = @()
$survivors = @()
foreach ($entry in $report.files.PSObject.Properties) {
    $path = $entry.Name.Replace('\', '/')
    $file = $changed.Keys | Where-Object { $path.EndsWith('/' + $_, [StringComparison]::OrdinalIgnoreCase) } | Select-Object -First 1
    if (-not $file) { continue }
    # Safe mode marks whole methods as compile errors, changed or not.
    $mutants = @($entry.Value.mutants | Where-Object { $_.status -ne 'Ignored' -and $changed[$file].Contains([int]$_.location.start.line) })
    if (-not $mutants) { continue }
    $counts = @{}
    foreach ($mutant in $mutants) {
        $counts[$mutant.status] = 1 + $(if ($counts.ContainsKey($mutant.status)) { $counts[$mutant.status] } else { 0 })
        if ($mutant.status -eq 'Survived') {
            $replacement = if ($mutant.PSObject.Properties['replacement']) { ($mutant.replacement -replace '\s+', ' ').Trim() } else { '' }
            $survivors += "| ``$file`` | $($mutant.location.start.line) | $($mutant.mutatorName) | ``$($replacement -replace '\|', '\|')`` |"
        }
    }
    $cells = foreach ($status in $Statuses) { if ($counts.ContainsKey($status)) { $counts[$status] } else { 0 } }
    $rows += "| ``$file`` | $($mutants.Count) | $($cells -join ' | ') |"
}

$names = ($classes | ForEach-Object { '`' + $_ + '`' }) -join ', '
$md = @('## Mutation tests', '', "Changed lines in ``Chummer/*.cs`` against the changed test classes: $names.", '')
if (-not $rows) {
    $md += 'Stryker placed no mutant on the changed lines.'
}
else {
    $md += '| File | Mutants | Killed | Survived | Timeout | Compile error | Runtime error |'
    $md += '|---|---|---|---|---|---|---|'
    $md += $rows
    if ($survivors) {
        $md += '', 'Survivors, each to be checked by hand:', ''
        $md += '| File | Line | Mutator | Replacement |'
        $md += '|---|---|---|---|'
        $md += $survivors
    }
}
Write-Report $md
# Report only: a survivor warns, it does not fail the run.
if ($survivors) { Write-Host "::warning title=Mutation tests::$($survivors.Count) mutants survived the changed test classes." }
