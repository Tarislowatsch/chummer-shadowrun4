# A name git quoted C-style, e.g. "b/T\303\255r.cs", decoded back to text.
function ConvertFrom-GitQuotedName([string]$Name) {
    if (-not $Name.StartsWith('"')) { return $Name }
    $escapes = @{ 'a' = 7; 'b' = 8; 't' = 9; 'n' = 10; 'v' = 11; 'f' = 12; 'r' = 13; '"' = 34; '\' = 92 }
    $bytes = New-Object System.Collections.Generic.List[byte]
    for ($i = 1; $i -lt $Name.Length - 1; $i++) {
        if ($Name[$i] -ne '\') {
            $bytes.AddRange([Text.Encoding]::UTF8.GetBytes([string]$Name[$i]))
        }
        elseif ($Name[$i + 1] -match '[0-7]') {
            $bytes.Add([Convert]::ToByte($Name.Substring($i + 1, 3), 8))
            $i += 3
        }
        else {
            $bytes.Add([byte]$escapes[[string]$Name[$i + 1]])
            $i++
        }
    }
    [Text.Encoding]::UTF8.GetString($bytes.ToArray())
}

# Added line numbers per repo-relative path, from the hunk headers of a zero-context diff.
# - $Path is a case-sensitive wildcard, e.g. 'Chummer/*.cs': its `*` also matches '/'
# - git gets no pathspec: pwsh on Linux expands one against the working tree first
# - a file without added lines is left out
# - histogram: after a large deletion the default reports untouched lines as added
function Get-ChangedLines([string]$Base, [string]$Path) {
    $diff = & git diff --histogram --unified=0 --no-color --no-ext-diff "$Base...HEAD"
    if ($LASTEXITCODE) { throw "git diff against $Base failed." }
    $changed = [ordered]@{}
    $file = $null
    # Only the file header names a file: an added line '++ x' reads '+++ x' in a hunk.
    $header = $false
    foreach ($line in $diff) {
        if ($line.StartsWith('diff --git ')) {
            $header = $true
            $file = $null
        }
        elseif ($header -and $line.StartsWith('+++ ')) {
            # git appends a tab to a name that contains a space.
            $name = ConvertFrom-GitQuotedName $line.Substring(4).TrimEnd("`t")
            if ($name.StartsWith('b/') -and $name.Substring(2) -clike $Path) { $file = $name.Substring(2) }
        }
        elseif ($line -match '^@@ -\S+ \+(\d+)(?:,(\d+))? @@') {
            $header = $false
            if (-not $file) { continue }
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

# Why lines go unmutated: docs/BUILDING.md, "Lines without a mutant".
$NothingToMutate = '^\s*(' + (@(
    '',
    '(//|#).*',
    '/\*([^*]|\*(?!/))*(\*/)?',
    '(\[([^\]"]|"[^"]*")*\]\s*)+',
    '[{}();,\s]+',
    '\}?\s*(else|try|finally|do|catch(\s*\([^)]*\))?)\s*\{?'
) -join '|') + ')\s*$'

function Test-Mutable([string]$Line) { $Line -cnotmatch $NothingToMutate }

# The changed lines of Get-ChangedLines dealt out to $Count parts, each of the same shape.
# - Stryker drops a mutant that crosses a span: a run is cut only after a member's closing brace
# - ties go by diff order: every platform must find the same parts
function Split-ChangedLines($Changed, [int]$Count) {
    $units = @(foreach ($file in $Changed.Keys) {
        $text = [IO.File]::ReadAllLines((Resolve-Path -LiteralPath $file), [Text.Encoding]::UTF8)
        foreach ($run in @(Get-Runs $Changed[$file])) {
            if ($run[1] -gt $text.Count) {
                throw "$file has $($text.Count) lines, the diff names line $($run[1]): commit first."
            }
            $first = $run[0]
            for ($n = $first; $n -le $run[1]; $n++) {
                if ($n -ne $run[1] -and $text[$n - 1] -cnotmatch '^(\t\t| {8})\}\s*$') { continue }
                $weight = @($text[($first - 1)..($n - 1)] | Where-Object { Test-Mutable $_ }).Count
                [pscustomobject]@{ File = $file; First = $first; Last = $n; Weight = $weight }
                $first = $n + 1
            }
        }
    })
    $parts = @(for ($i = 0; $i -lt $Count; $i++) { [pscustomobject]@{ Weight = 0; Lines = [ordered]@{} } })
    $order = @(for ($i = 0; $i -lt $units.Count; $i++) { $i }) |
        Sort-Object @{ Expression = { $units[$_].Weight }; Descending = $true }, @{ Expression = { $_ } }
    foreach ($i in $order) {
        $unit = $units[$i]
        $part = $parts[0]
        foreach ($candidate in $parts) { if ($candidate.Weight -lt $part.Weight) { $part = $candidate } }
        $part.Weight += $unit.Weight
        if (-not $part.Lines.Contains($unit.File)) {
            $part.Lines[$unit.File] = New-Object System.Collections.Generic.HashSet[int]
        }
        foreach ($n in $unit.First..$unit.Last) { [void]$part.Lines[$unit.File].Add($n) }
    }
    $parts
}

Export-ModuleMember -Function Get-ChangedLines, Get-Runs, Format-Ranges, Test-Mutable, Split-ChangedLines
