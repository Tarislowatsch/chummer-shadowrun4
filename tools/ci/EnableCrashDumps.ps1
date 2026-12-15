# Lets Windows Error Reporting write a full dump when a test host crashes.
# - blame and the event log name the test, but not the stack of every thread
# - runs under Windows PowerShell 5.1 and PowerShell 7; needs admin rights, as on a CI runner

param(
    [string]$Folder = (Join-Path $env:RUNNER_TEMP 'crash-dumps'),
    [string[]]$Processes = @('testhost.net48.x86.exe')
)

Set-StrictMode -Version 3.0
$ErrorActionPreference = 'Stop'

New-Item -ItemType Directory -Force $Folder | Out-Null

$wer = 'HKLM:\SOFTWARE\Microsoft\Windows\Windows Error Reporting'
# A disabled WER writes no local dump either.
New-ItemProperty -Path $wer -Name Disabled -PropertyType DWord -Value 0 -Force | Out-Null

foreach ($process in $Processes) {
    $key = Join-Path "$wer\LocalDumps" $process
    New-Item -Path $key -Force | Out-Null
    New-ItemProperty -Path $key -Name DumpFolder -PropertyType ExpandString -Value $Folder -Force | Out-Null
    # 2 = full: the managed stacks need the heap
    New-ItemProperty -Path $key -Name DumpType -PropertyType DWord -Value 2 -Force | Out-Null
    New-ItemProperty -Path $key -Name DumpCount -PropertyType DWord -Value 3 -Force | Out-Null
    Write-Host "Crash dumps of $process go to $Folder."
}
