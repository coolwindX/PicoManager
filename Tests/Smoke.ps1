# Run from an elevated Windows PowerShell with the extracted GUI executable.
#Requires -RunAsAdministrator
param([Parameter(Mandatory=$true)][string]$Exe)
$ErrorActionPreference = 'Stop'
if (-not ('PicoManagerSmoke.Display' -as [type])) {
    Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
namespace PicoManagerSmoke {
    public static class Display {
        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool GetWindowDisplayAffinity(IntPtr window, out uint affinity);
    }
}
'@
}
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
            $applied = $text.IndexOf('Capture exclusion ')
            if ($applied -lt 0 -or $applied -ge $text.IndexOf('11 Window.Activate')) {
                throw 'Capture protection was not applied before activation'
            }
            [uint32]$affinity = 0
            if (![PicoManagerSmoke.Display]::GetWindowDisplayAffinity($process.MainWindowHandle, [ref]$affinity)) {
                throw "Cannot verify display affinity (Win32 $([Runtime.InteropServices.Marshal]::GetLastWin32Error()))"
            }
            if ($affinity -ne 0x11) { throw ('Unexpected display affinity 0x{0:X}' -f $affinity) }
            Write-Output 'PASS: Capture exclusion 0x11, title bar, activation, first view and device scan verified.'
            return
        }
    }
    throw 'GUI smoke test timed out'
} finally {
    if (!$process.HasExited) { [void]$process.CloseMainWindow() }
    $process.Dispose()
}
