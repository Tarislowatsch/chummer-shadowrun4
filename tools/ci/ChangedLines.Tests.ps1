# Checks Get-ChangedLines against a scratch repository, on the platform it runs on.
# - CI runs it on Linux: pwsh there expands wildcards passed to native commands
# - runs under Windows PowerShell 5.1 and PowerShell 7

Set-StrictMode -Version 3.0
$ErrorActionPreference = 'Stop'

Import-Module (Join-Path $PSScriptRoot 'ChangedLines.psm1') -Force

function Invoke-Git {
    & git -c user.name=test -c user.email=test@example.invalid @args
    if ($LASTEXITCODE) { throw "git $args failed." }
}

$repo = Join-Path ([IO.Path]::GetTempPath()) ([Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path (Join-Path $repo 'Chummer/Sub') | Out-Null
Push-Location $repo
try {
    Invoke-Git init -q
    foreach ($file in 'Chummer/Root.cs', 'Chummer/Sub/Nested.cs', 'Chummer/data.xml') {
        Set-Content -LiteralPath $file -Value 'one'
    }
    Invoke-Git add -A
    Invoke-Git commit -q -m base
    Invoke-Git branch base
    foreach ($file in 'Chummer/Root.cs', 'Chummer/Sub/Nested.cs', 'Chummer/data.xml') {
        Add-Content -LiteralPath $file -Value 'two'
    }
    Invoke-Git commit -q -a -m change

    $changed = Get-ChangedLines 'base' 'Chummer/*.cs'
    $found = (@($changed.Keys | ForEach-Object { "$_ $($changed[$_] -join ',')" }) | Sort-Object) -join '; '
    $expected = 'Chummer/Root.cs 2; Chummer/Sub/Nested.cs 2'
    if ($found -ne $expected) { throw "Get-ChangedLines: expected '$expected', found '$found'." }
    Write-Host "Get-ChangedLines: $found"
}
finally {
    Pop-Location
    Remove-Item -LiteralPath $repo -Recurse -Force
}
