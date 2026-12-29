# Checks how Mutation.ps1 reads a report, against a scratch repository and reports made up here.
# - runs under Windows PowerShell 5.1 and PowerShell 7

Set-StrictMode -Version 3.0
$ErrorActionPreference = 'Stop'

$script = Join-Path $PSScriptRoot 'Mutation.ps1'

Import-Module (Join-Path $PSScriptRoot 'StrykerProgress.psm1') -Force

$log = @(
    '[10:00:00 INF] 2     total mutants will be tested'
    '[10:00:01 DBG] Discovered something'
    'with a second line'
    '[10:01:00 DBG] Test run for 7: Negate expression is failed '
    '[10:02:00 DBG] Test run for 9: Block removal is success '
    '[10:02:01 INF] The final mutation score is 50.00 %'
    ''
)
$shown = @($log | Format-StrykerLog)
$expected = @(
    '[[]10:00:00 INF] 2 *'
    'Mutant 1 of 2, 0 min, about 0 min left: 7: Negate expression, a test failed'
    'Mutant 2 of 2, 0 min, about 0 min left: 9: Block removal, no test failed'
    '[[]10:02:01 INF] The final*'
    ''
)
if ($shown.Count -ne $expected.Count) { throw "Format-StrykerLog shows:`n$($shown -join "`n")" }
for ($i = 0; $i -lt $expected.Count; $i++) {
    if ($shown[$i] -notlike $expected[$i]) { throw "Format-StrykerLog: expected '$($expected[$i])', found '$($shown[$i])'." }
}
Write-Host 'Format-StrykerLog: one line per mutant, no other debug line.'

function Invoke-Git {
    & git -c user.name=test -c user.email=test@example.invalid @args
    if ($LASTEXITCODE) { throw "git $args failed." }
}

function Write-StrykerReport([string]$Source) {
    $killed = @{
        status      = 'Killed'
        mutatorName = 'Block'
        replacement = '{}'
        location    = @{ start = @{ line = 2; column = 1 }; end = @{ line = 2; column = 9 } }
    }
    $report = @{ files = @{
        'D:\a\Chummer\Code.cs'  = @{ source = $Source; mutants = @($killed) }
        # Stryker's entry for a file without a mutant in the spans of its part.
        'D:\a\Chummer\Blank.cs' = @{ source = 'File ignored by mutate filter'; mutants = @() }
    } }
    [IO.File]::WriteAllText((Join-Path $repo 'mutation-report.json'), ($report | ConvertTo-Json -Depth 9))
}

$repo = Join-Path ([IO.Path]::GetTempPath()) ([Guid]::NewGuid().ToString('N'))
$tests = 'tests/Chummer.GoldenMaster.Tests'
$summary = Join-Path $repo 'summary.md'
New-Item -ItemType Directory -Path (Join-Path $repo 'Chummer'), (Join-Path $repo $tests) | Out-Null
Push-Location $repo
try {
    Invoke-Git init -q
    foreach ($file in 'Chummer/Code.cs', 'Chummer/Blank.cs', "$tests/SomeTests.cs") {
        Set-Content -LiteralPath $file -Value 'a();'
    }
    Invoke-Git add -A
    Invoke-Git commit -q -m base
    Invoke-Git branch base
    Set-Content -LiteralPath 'Chummer/Code.cs' -Value 'a();', 'b();'
    Set-Content -LiteralPath 'Chummer/Blank.cs' -Value 'a();', ''
    Set-Content -LiteralPath "$tests/SomeTests.cs" -Value 'a();', 'b();'
    Invoke-Git commit -q -a -m change

    Write-StrykerReport "a();`nb();`n"
    Set-Content -LiteralPath (Join-Path $repo 'minutes.txt') -Value '12'
    & $script -Base base -FromReport $repo -Summary $summary
    $text = Get-Content -LiteralPath $summary -Raw
    if ($text -notmatch '`Chummer/Code\.cs` \| 1 \| 1 \|') { throw "The killed mutant is missing:`n$text" }
    if ($text -notmatch 'Duration: part 0 12 min\.') { throw "The duration is missing:`n$text" }
    if ($text -match 'Blank\.cs') { throw "The blank line is listed:`n$text" }

    Write-StrykerReport "a();`nc();`n"
    $message = ''
    try { & $script -Base base -FromReport $repo }
    catch { $message = "$_" }
    if ($message -notlike "Chummer/Code.cs differs from the report's source*") {
        throw "A report of another commit was read: '$message'."
    }
    Write-Host 'Mutation.ps1: a file without mutants is read, a report of another commit is refused.'

    # A killed run: the HTML from before the first mutant and the results logged since.
    $part = New-Item -ItemType Directory -Path (Join-Path $repo 'partial/mutation-report-0-of-1')
    $mutants = foreach ($id in 7, 9, 11) {
        @{ id = "$id"; status = 'Pending'; mutatorName = 'Block'; replacement = 'a < b'
           location = @{ start = @{ line = 2; column = 1 }; end = @{ line = 2; column = 9 } } }
    }
    $json = @{ files = @{ 'D:\a\Chummer\Code.cs' = @{ source = "a();`nb();`n"; mutants = @($mutants) } } } |
        ConvertTo-Json -Depth 9 -Compress
    # Windows PowerShell writes "<" as \u003c, Stryker does not.
    $json = $json.Replace('\u003c', '<').Replace('<', '<" + "')
    [IO.File]::WriteAllText((Join-Path $part 'mutation-report.html'), "<script>`r`n    app.report = $json;`r`n</script>")
    Set-Content -LiteralPath (Join-Path $part 'tested.txt') -Value @(
        'Mutant 1 of 3, 0 min, about 0 min left: 7: Negate expression, a test failed'
        'Mutant 2 of 3, 0 min, about 0 min left: 9: Block removal, no test failed')
    $summary = Join-Path $repo 'partial.md'
    & $script -Base base -FromReport $part.Parent.FullName -Summary $summary
    $text = Get-Content -LiteralPath $summary -Raw
    foreach ($expected in 'part 0: 2 of 3 mutants tested', '| `Chummer/Code.cs` | 3 | 1 | 1 | 0 | 0 | 0 | 1 |',
        '| `Chummer/Code.cs` | 2 | Block | `a < b` |') {
        if (-not $text.Contains($expected)) { throw "'$expected' is missing:`n$text" }
    }
    Write-Host 'Mutation.ps1: a killed run keeps the mutants it tested.'

    # Stands in for Stryker, which aborts here with a message the filter hides.
    function dotnet {
        $global:LASTEXITCODE = 0
        if ($args -contains 'restore') { return }
        '[10:00:00 DBG] Discovered something'
        'The reason of the abort'
        $global:LASTEXITCODE = 3
    }
    $shown = Join-Path $repo 'shown.txt'
    $message = ''
    try { & $script -Base base -MSBuildPath msbuild 6> $shown }
    catch { $message = "$_" }
    # GitHub ends the step with the last exit code.
    $global:LASTEXITCODE = 0
    if ($message -ne 'Stryker failed with exit code 3.') { throw "The abort of Stryker gives '$message'." }
    if ((Get-Content -LiteralPath $shown) -notcontains 'The reason of the abort') {
        throw "The reason of the abort is missing:`n$(Get-Content -LiteralPath $shown -Raw)"
    }
    Write-Host 'Mutation.ps1: an abort of Stryker shows the lines the filter hides.'
}
finally {
    Pop-Location
    Remove-Item -LiteralPath $repo -Recurse -Force
}
