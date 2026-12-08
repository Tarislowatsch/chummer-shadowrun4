# Added line numbers per repo-relative path, from the hunk headers of a zero-context diff.
# - $Path is a git pathspec, e.g. 'Chummer/*.cs'
# - a deleted file has no added lines and is left out
function Get-ChangedLines([string]$Base, [string]$Path) {
    $diff = & git diff --unified=0 --no-color --no-ext-diff "$Base...HEAD" -- $Path
    if ($LASTEXITCODE) { throw "git diff against $Base failed." }
    $changed = [ordered]@{}
    $file = $null
    foreach ($line in $diff) {
        if ($line -match '^\+\+\+ (?:b/(.+)|/dev/null)$') {
            $file = $Matches[1]
        }
        elseif ($file -and $line -match '^@@ -\S+ \+(\d+)(?:,(\d+))? @@') {
            $start = [int]$Matches[1]
            $count = if ($Matches[2]) { [int]$Matches[2] } else { 1 }
            if (-not $changed.Contains($file)) { $changed[$file] = New-Object System.Collections.Generic.HashSet[int] }
            for ($n = $start; $n -lt $start + $count; $n++) { [void]$changed[$file].Add($n) }
        }
    }
    $changed
}

# 3, 4, 5, 9 -> "3-5, 9"
function Format-Ranges([int[]]$Numbers) {
    $ranges = @()
    $sorted = @($Numbers | Sort-Object)
    for ($i = 0; $i -lt $sorted.Count; $i++) {
        $start = $sorted[$i]
        while ($i + 1 -lt $sorted.Count -and $sorted[$i + 1] -eq $sorted[$i] + 1) { $i++ }
        $ranges += if ($sorted[$i] -eq $start) { "$start" } else { "$start-$($sorted[$i])" }
    }
    $ranges -join ', '
}

Export-ModuleMember -Function Get-ChangedLines, Format-Ranges
