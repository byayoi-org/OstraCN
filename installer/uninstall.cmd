@echo off
setlocal DisableDelayedExpansion
set "OSTRACN_GAME_DIR=%~1"
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0setup.ps1" -Action Uninstall
set "STATUS=%ERRORLEVEL%"
pause
exit /b %STATUS%
