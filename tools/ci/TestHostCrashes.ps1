# Prints what the Windows event log recorded about crashed test hosts.
# - blame names the test, these entries name the faulting module or the managed stack
# - runs under Windows PowerShell 5.1 and PowerShell 7

param(
    # A CI runner is fresh per job: the default only matters for local runs.
    [datetime]$Since = (Get-Date).AddHours(-6)
)

Set-StrictMode -Version 3.0
$ErrorActionPreference = 'Stop'

# - Application Error: module, exception code and offset of a native crash
# - .NET Runtime: type and stack of an unhandled managed exception
$filter = @{
    LogName      = 'Application'
    ProviderName = 'Application Error', '.NET Runtime'
    StartTime    = $Since
}
try {
    $events = @(Get-WinEvent -FilterHashtable $filter)
}
catch {
    # Get-WinEvent throws instead of returning nothing.
    if ($_.FullyQualifiedErrorId -notlike 'NoMatchingEventsFound*') {
        throw
    }
    $events = @()
}

$crashes = @($events | Where-Object { $_.Message -match 'testhost' } | Sort-Object TimeCreated)
if (-not $crashes) {
    Write-Host "No test host crash in the event log since $($Since.ToString('s'))."
    exit 0
}
foreach ($crash in $crashes) {
    Write-Host "===== $($crash.TimeCreated.ToString('s')) $($crash.ProviderName) $($crash.Id)"
    Write-Host $crash.Message
}
