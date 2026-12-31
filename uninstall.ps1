# Bloodlight uninstaller (preserves %LOCALAPPDATA%\Bloodlight unless -RemoveData is passed)
param(
    [switch]$RemoveData
)

$ErrorActionPreference = "SilentlyContinue"
Stop-Process -Name bloodlight -Force
Stop-Process -Name bloodlight-tray -Force
Get-CimInstance Win32_Process | Where-Object { $_.CommandLine -like "*bloodlight-hotkey.ps1*" -and $_.ProcessId -ne $PID } | ForEach-Object {
    Stop-Process -Id $_.ProcessId -Force
}

$startupDir = [Environment]::GetFolderPath([Environment+SpecialFolder]::Startup)
foreach ($name in @("Bloodlight.lnk", "Bloodlight.vbs")) {
    $p = Join-Path $startupDir $name
    if (Test-Path $p) {
        Remove-Item -LiteralPath $p -Force
    }
}

$desktopLnk = Join-Path ([Environment]::GetFolderPath([Environment+SpecialFolder]::DesktopDirectory)) "Bloodlight.lnk"
if (Test-Path $desktopLnk) { Remove-Item -LiteralPath $desktopLnk -Force }

$startMenuLnk = Join-Path ([Environment]::GetFolderPath([Environment+SpecialFolder]::Programs)) "Bloodlight.lnk"
if (Test-Path $startMenuLnk) { Remove-Item -LiteralPath $startMenuLnk -Force }

$regPath = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\Bloodlight"
if (Test-Path $regPath) { Remove-Item -Path $regPath -Recurse -Force }

if ($RemoveData) {
    $data = Join-Path $env:LOCALAPPDATA "Bloodlight"
    if (Test-Path $data) {
        Remove-Item -LiteralPath $data -Recurse -Force
    }
    Write-Host "Removed Bloodlight data folder."
}

Write-Host "Bloodlight stopped and uninstalled cleanly."
