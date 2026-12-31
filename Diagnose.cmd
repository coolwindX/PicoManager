@echo off
setlocal
set "PICO_DIAG_EXE=%~dp0PicoManager.exe"
echo Starting the GUI executable in diagnostic mode. Allow the UAC prompt.
powershell.exe -NoProfile -Command "$ErrorActionPreference='Stop'; $log=Join-Path $env:LOCALAPPDATA 'PicoManager\startup.log'; $p=Start-Process -FilePath $env:PICO_DIAG_EXE -ArgumentList '--diagnose' -Verb RunAs -PassThru; if ($p.WaitForExit(12000)) { 'Exit code: {0} (0x{0:X8})' -f $p.ExitCode } else { 'Process still running after 12 seconds.' }; if ((Test-Path -LiteralPath $log) -and (Select-String -LiteralPath $log -SimpleMatch ('PID=' + $p.Id + ' ') -Quiet)) { Get-Content -LiteralPath $log } else { 'No startup log for this process. Check the application event log.' }"
pause
