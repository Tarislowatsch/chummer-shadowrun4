# Checks how Mutation.ps1 reads a report, against a scratch repository and reports made up here.
# - runs under Windows PowerShell 5.1 and PowerShell 7

Set-StrictMode -Version 3.0
$ErrorActionPreference = 'Stop'

$script = Join-Path $PSScriptRoot 'Mutation.ps1'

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
    & $script -Base base -FromReport $repo -Summary $summary
    $text = Get-Content -LiteralPath $summary -Raw
    if ($text -notmatch '`Chummer/Code\.cs` \| 1 \| 1 \|') { throw "The killed mutant is missing:`n$text" }
    if ($text -match 'Blank\.cs') { throw "The blank line is listed:`n$text" }

    Write-StrykerReport "a();`nc();`n"
    $message = ''
    try { & $script -Base base -FromReport $repo }
    catch { $message = "$_" }
    if ($message -notlike "Chummer/Code.cs differs from the report's source*") {
        throw "A report of another commit was read: '$message'."
    }
    Write-Host 'Mutation.ps1: a file without mutants is read, a report of another commit is refused.'
}
finally {
    Pop-Location
    Remove-Item -LiteralPath $repo -Recurse -Force
}
