@echo off
setlocal
title HSK Reforged
"%SystemRoot%\System32\WindowsPowerShell\v1.0\powershell.exe" -NoLogo -NoProfile -ExecutionPolicy Bypass -File "%~dp0Installer\Install.ps1"
set "result=%errorlevel%"
pause
exit /b %result%
