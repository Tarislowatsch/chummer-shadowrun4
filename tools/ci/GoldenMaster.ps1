# Runs the golden master without the form net in six test processes at once.
# - runs under Windows PowerShell 5.1 and PowerShell 7
# - docs/BUILDING.md, "Golden master in parts"

param(
    [string]$Configuration = 'Debug',
    # Each part writes a Cobertura report into its results folder.
    [switch]$Coverage
)

Set-StrictMode -Version 3.0
$ErrorActionPreference = 'Stop'

Push-Location (Split-Path (Split-Path $PSScriptRoot))
try {
    $output = "tests/Chummer.GoldenMaster.Tests/bin/$Configuration/net48"
    $in = 'FullyQualifiedName~Chummer.GoldenMaster.Tests.'
    $notIn = 'FullyQualifiedName!~Chummer.GoldenMaster.Tests.'

    # Together about as slow as all prints, so they get a part of their own.
    $languageTests = 'FireModeTests.', 'DicePoolTooltipTests.', 'VehicleWeaponLookupTests.'

    # The slowest form nets: left in the rest, they made it the last part by far.
    $netTests = 'KarmaRaiseTests.', 'NuyenPurchaseTests.', 'KarmaTooltipTests.'

    # The rest is the complement: a test outside the other parts still runs there.
    $parts = [ordered]@{
        print     = $in + 'PrintTests.'
        roundtrip = $in + 'SaveRoundTripTests.'
        languages = ($languageTests | ForEach-Object { $in + $_ }) -join '|'
        create    = $in + 'CreateBaselineTests.'
        nets      = ($netTests | ForEach-Object { $in + $_ }) -join '|'
        rest      = (@('Category!=FormPrint', ($notIn + 'PrintTests.'),
                       ($notIn + 'SaveRoundTripTests.'), ($notIn + 'CreateBaselineTests.')) +
                     (($languageTests + $netTests) | ForEach-Object { $notIn + $_ })) -join '&'
    }

    # - tests write custom and override files into data/: another process loading then would read them
    # - each part runs from its own copy below the repo, where Fixtures finds the repo root
    foreach ($name in $parts.Keys) {
        Remove-Item "$output-$name", "$output-$name-results" -Recurse -Force -ErrorAction SilentlyContinue
        Copy-Item $output "$output-$name" -Recurse
    }

    # - a DLL run finds no coverage collector on its own
    # - without one it still passes
    $collector = ''
    if ($Coverage) {
        $collector = & dotnet msbuild tests/Chummer.GoldenMaster.Tests/Chummer.GoldenMaster.Tests.csproj -getProperty:TraceDataCollectorDirectoryPath
        if ($LASTEXITCODE -or -not $collector) { throw 'The Microsoft.CodeCoverage package was not found.' }
    }

    $jobs = foreach ($name in $parts.Keys) {
        Start-Job -Name $name -ArgumentList $PWD.Path, "$output-$name", $parts[$name], $collector -ScriptBlock {
            param($root, $folder, $filter, $collector)
            Set-Location $root
            $watch = [Diagnostics.Stopwatch]::StartNew()
            # - a DLL run skips Directory.Build.props: without --settings an empty filter passes
            # - --blame names the last test if the test host dies
            # - a hung test is killed and named, so every part ends and shows its output
            $arguments = @(
                'test', "$folder/Chummer.GoldenMaster.Tests.dll",
                '--settings', 'tests/.runsettings', '--filter', $filter,
                '--blame', '--blame-hang-timeout', '5m',
                '--results-directory', "$folder-results"
            )
            if ($collector) {
                $arguments += '--collect', 'Code Coverage;Format=cobertura', '--test-adapter-path', $collector
            }
            $lines = & dotnet @arguments 2>&1
            [pscustomobject]@{
                Seconds = [int]$watch.Elapsed.TotalSeconds
                Exit    = $LASTEXITCODE
                Output  = ($lines | Out-String)
            }
        }
    }

    $jobs | Wait-Job | Out-Null
    $failed = @()
    foreach ($job in $jobs) {
        $result = Receive-Job $job
        Write-Host "===== $($job.Name): $($result.Seconds) s, exit $($result.Exit)"
        Write-Host $result.Output
        if ($result.Exit -ne 0) {
            $failed += $job.Name
        }
        elseif ($Coverage -and -not (Get-ChildItem "$output-$($job.Name)-results" -Recurse -Filter *.cobertura.xml)) {
            Write-Host "No coverage file from $($job.Name)."
            $failed += $job.Name
        }
    }

    if ($failed) {
        Write-Host "Failed: $($failed -join ', '). Blame files: $output-<part>-results"
        exit 1
    }
}
finally {
    Pop-Location
}
