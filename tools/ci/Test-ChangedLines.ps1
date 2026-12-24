# Checks the changed-lines functions against a scratch repository, on the platform it runs on.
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

    # - Two.cs: one run over two members, cut between them
    # - Body.cs: the brace of an inner block is no cut
    Set-Content -LiteralPath 'Two.cs' -Value "`t`tvoid A()", "`t`t{", "`t`t`ta();", "`t`t`tb();", "`t`t}", '', "`t`tvoid B()", "`t`t{", "`t`t`tc();", "`t`t}"
    Set-Content -LiteralPath 'Body.cs' -Value "`t`t`tif (x)", "`t`t`t{", "`t`t`t`td();", "`t`t`t}", "`t`t`te();", "`t`t`tf();"
    $changed = [ordered]@{ 'Two.cs' = 1..10; 'Body.cs' = 1..6 }
    $expected = 'Body.cs 1-6 | Two.cs 1-5 | Two.cs 6-10 | '
    $found = @(Split-ChangedLines $changed 4 | ForEach-Object {
        $lines = $_.Lines
        @($lines.Keys | ForEach-Object { "$_ $(Format-Ranges $lines[$_])" }) -join '; '
    }) -join ' | '
    if ($found -cne $expected) { throw "Split-ChangedLines: expected '$expected', found '$found'." }
    Write-Host "Split-ChangedLines: $found"
}
finally {
    Pop-Location
    Remove-Item -LiteralPath $repo -Recurse -Force
}
