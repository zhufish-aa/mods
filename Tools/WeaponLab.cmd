@echo off
setlocal DisableDelayedExpansion
chcp 65001 >nul
set "test="
if /I "%~1"=="--verify" set "test=-Verify"
set "ps=pwsh.exe"
where.exe pwsh.exe >nul 2>&1
if errorlevel 1 set "ps=%USERPROFILE%\.cache\codex-runtimes\codex-primary-runtime\dependencies\native\powershell\pwsh.exe"
"%ps%" -NoLogo -NoProfile -File "%~dp0WeaponLab.ps1" %test%
if errorlevel 1 (
  echo 启动失败，请查看上面的错误信息。请确认 Steam 已登录并且 PowerShell 7 可用。
  pause
  exit /b 1
)
endlocal
