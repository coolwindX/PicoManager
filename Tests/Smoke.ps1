# Run from an elevated Windows PowerShell with the extracted GUI executable.
#Requires -RunAsAdministrator
param([Parameter(Mandatory=$true)][string]$Exe)
$ErrorActionPreference = 'Stop'
$program = (Resolve-Path -LiteralPath $Exe).Path
$log = Join-Path $env:LOCALAPPDATA 'PicoManager\startup.log'
$process = Start-Process -FilePath $program -ArgumentList '--diagnose' -PassThru
try {
    $deadline = [DateTime]::UtcNow.AddSeconds(45)
    while ([DateTime]::UtcNow -lt $deadline) {
        Start-Sleep -Milliseconds 250
        $process.Refresh()
        if ($process.HasExited) {
            throw ('Premature exit 0x{0:X8}' -f $process.ExitCode)
        }
        if (!(Test-Path -LiteralPath $log)) { continue }
        $text = Get-Content -LiteralPath $log -Raw
        if ($text -and $text.Contains("PID=$($process.Id) ") -and
            $text.Contains('10c WinUI TitleBar attached') -and $text.Contains('Window activated') -and $text.Contains('14 Initial view ready') -and
            $text.Contains('15 Initial HID scan returned') -and $process.MainWindowHandle -ne 0 -and
            $process.Responding) {
            Start-Sleep -Seconds 2
            $process.Refresh()
            if ($process.HasExited -or !$process.Responding) { throw 'Window did not stay responsive' }
            Write-Output 'PASS: WinUI TitleBar attached, GUI activated, first view rendered, initial scan returned.'
            return
        }
    }
    throw 'GUI smoke test timed out'
} finally {
    if (!$process.HasExited) { [void]$process.CloseMainWindow() }
    $process.Dispose()
}
