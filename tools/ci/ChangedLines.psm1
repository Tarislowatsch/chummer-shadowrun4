# Added line numbers per repo-relative path, from the hunk headers of a zero-context diff.
# - $Path is a case-sensitive wildcard, e.g. 'Chummer/*.cs': its `*` also matches '/'
# - git gets no pathspec: pwsh on Linux expands one against the working tree first
# - a file without added lines is left out
function Get-ChangedLines([string]$Base, [string]$Path) {
    $diff = & git diff --unified=0 --no-color --no-ext-diff "$Base...HEAD"
    if ($LASTEXITCODE) { throw "git diff against $Base failed." }
    $changed = [ordered]@{}
    $file = $null
    foreach ($line in $diff) {
        if ($line -match '^\+\+\+ (?:b/(.+)|/dev/null)$') {
            $file = $Matches[1]
            if ($file -and $file -cnotlike $Path) { $file = $null }
        }
        elseif ($file -and $line -match '^@@ -\S+ \+(\d+)(?:,(\d+))? @@') {
            $start = [int]$Matches[1]
            $count = if ($Matches[2]) { [int]$Matches[2] } else { 1 }
            # A pure deletion reads "+1,0".
            if (-not $count) { continue }
            if (-not $changed.Contains($file)) {
                $changed[$file] = New-Object System.Collections.Generic.HashSet[int]
            }
            for ($n = $start; $n -lt $start + $count; $n++) { [void]$changed[$file].Add($n) }
        }
    }
    $changed
}

# 3, 4, 5, 9 -> (3, 5), (9, 9)
function Get-Runs([int[]]$Numbers) {
    $sorted = @($Numbers | Sort-Object -Unique)
    for ($i = 0; $i -lt $sorted.Count; $i++) {
        $first = $sorted[$i]
        while ($i + 1 -lt $sorted.Count -and $sorted[$i + 1] -eq $sorted[$i] + 1) { $i++ }
        , @($first, $sorted[$i])
    }
}

# 3, 4, 5, 9 -> "3-5, 9"
function Format-Ranges([int[]]$Numbers) {
    $ranges = foreach ($run in @(Get-Runs $Numbers)) {
        if ($run[0] -eq $run[1]) { "$($run[0])" } else { "$($run[0])-$($run[1])" }
    }
    @($ranges) -join ', '
}

Export-ModuleMember -Function Get-ChangedLines, Get-Runs, Format-Ranges
