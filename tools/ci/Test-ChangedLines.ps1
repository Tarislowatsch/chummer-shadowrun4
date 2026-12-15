# Checks Get-ChangedLines against a scratch repository, on the platform it runs on.
# - CI runs it on Linux, the platform the note in ChangedLines.psm1 is about
# - runs under Windows PowerShell 5.1 and PowerShell 7

Set-StrictMode -Version 3.0
$ErrorActionPreference = 'Stop'

Import-Module (Join-Path $PSScriptRoot 'ChangedLines.psm1') -Force

function Invoke-Git {
    & git -c user.name=test -c user.email=test@example.invalid @args
    if ($LASTEXITCODE) { throw "git $args failed." }
}

# - accented names as escapes: Windows PowerShell reads scripts as ANSI
# - Zé.xml follows Tír.cs in the diff: a misattributed hunk shows up
# - the added '++ b/...' reads like a file header in the hunk: it must not switch the file
$i = [char]0xED
$e = [char]0xE9
$before = [ordered]@{
    'Chummer/Root.cs'       = 'one', 'two', 'three'
    'Chummer/Sub/Nested.cs' = 'one'
    'Chummer/Two words.cs'  = 'one'
    "Chummer/T${i}r.cs"     = 'one', 'two'
    "Chummer/Z${e}.xml"     = 'one', 'two', 'three', 'four', 'five', 'six'
    'Chummer/data.xml'      = 'one'
    'Chummer/Case.CS'       = 'one'
}
$after = @{
    'Chummer/Root.cs'       = 'one', '++ b/Chummer/Sub/Nested.cs', 'two', 'three', 'four'
    'Chummer/Sub/Nested.cs' = 'one', 'two'
    'Chummer/Two words.cs'  = 'one', 'two'
    "Chummer/T${i}r.cs"     = 'one', 'two', 'three'
    "Chummer/Z${e}.xml"     = 'one', 'two', 'three', 'four', 'five', 'six', 'seven'
    'Chummer/data.xml'      = 'one', 'two'
    'Chummer/Case.CS'       = 'one', 'two'
}
$expected = "Chummer/Root.cs 2,5; Chummer/Sub/Nested.cs 2; Chummer/T${i}r.cs 3; Chummer/Two words.cs 2"

$repo = Join-Path ([IO.Path]::GetTempPath()) ([Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path (Join-Path $repo 'Chummer/Sub') | Out-Null
Push-Location $repo
try {
    Invoke-Git init -q
    foreach ($file in $before.Keys) { Set-Content -LiteralPath $file -Value $before[$file] }
    Invoke-Git add -A
    Invoke-Git commit -q -m base
    Invoke-Git branch base
    foreach ($file in $before.Keys) { Set-Content -LiteralPath $file -Value $after[$file] }
    Invoke-Git commit -q -a -m change

    $changed = Get-ChangedLines 'base' 'Chummer/*.cs'
    $found = (@($changed.Keys | ForEach-Object { "$_ $(($changed[$_] | Sort-Object) -join ',')" }) | Sort-Object) -join '; '
    if ($found -cne $expected) { throw "Get-ChangedLines: expected '$expected', found '$found'." }
    Write-Host "Get-ChangedLines: $found"
}
finally {
    Pop-Location
    Remove-Item -LiteralPath $repo -Recurse -Force
}
