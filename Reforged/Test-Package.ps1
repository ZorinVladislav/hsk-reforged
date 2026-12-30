#requires -Version 5.1
param([string]$package)
$ErrorActionPreference = 'Stop'
$launcher = "$package/Установить.bat"
if (!(Test-Path -LiteralPath $launcher)) { throw "No launcher: $launcher" }
$env:LOCALAPPDATA = "$env:RUNNER_TEMP/HSK-UI"
$fake = "$env:RUNNER_TEMP/HSK Game"
$null = [IO.Directory]::CreateDirectory("$env:LOCALAPPDATA/HSKReforged")
$null = [IO.Directory]::CreateDirectory($fake)
[IO.File]::WriteAllText("$fake/RimWorldWin64.exe",'')
[IO.File]::WriteAllText("$env:LOCALAPPDATA/HSKReforged/game.txt",$fake)
$output = @('0','x') | & $launcher
if ($LASTEXITCODE -or ($output -join ' ') -notmatch 'HSK Reforged') { throw "Menu failed: $output" }
Write-Host 'PASS launcher'
. "$package/Installer/Install.ps1"
$files = Read-Inventory $inventory
$ids = Test-Source $files
Write-Host "Verified $($files.Count) files and $($ids.Count) packages"
