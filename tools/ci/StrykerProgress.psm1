# Turns Stryker's debug log into one line per tested mutant and passes the rest of the normal log on.
# - its progress bar needs a terminal: in a CI log nothing shows between the first and the last mutant
# - debug is the only level that reports each test run
# - "success" also stands for a run that timed out: the report has the final status
function Format-StrykerLog {
    begin {
        $total = 0
        $done = 0
        $hidden = $false
        $watch = [Diagnostics.Stopwatch]::StartNew()
    }
    process {
        $line = "$_" -replace '\x1b\[[0-9;]*[A-Za-z]'
        # A line without a time belongs to the message above it.
        if ($line -match '^\[\d\d:\d\d:\d\d (\w{3})\]') { $hidden = $Matches[1] -in 'DBG', 'VRB' }
        if ($line -match '(\d+)\s+total mutants will be tested') {
            $total = [int]$Matches[1]
            $watch.Restart()
        }
        if ($line -match 'DBG\] Test run for (.+) is (success|failed)') {
            $done++
            $result = if ($Matches[2] -eq 'failed') { 'a test failed' } else { 'no test failed' }
            $minutes = $watch.Elapsed.TotalMinutes
            $left = [Math]::Max(0, $total - $done) * $minutes / $done
            'Mutant {0} of {1}, {2:0} min, about {3:0} min left: {4}, {5}' -f $done, $total, $minutes, $left, $Matches[1], $result
        }
        elseif (-not $hidden) { $_ }
    }
}

Export-ModuleMember -Function Format-StrykerLog
