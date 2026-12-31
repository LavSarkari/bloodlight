# Bloodlight quick local installer (launches native bloodlight-tray.exe)
param(
    [switch]$StartWithWindows
)

$ErrorActionPreference = "Stop"
$tray = Join-Path $PSScriptRoot "bloodlight-tray.exe"
if (!(Test-Path $tray)) {
    throw "bloodlight-tray.exe not found. Run csc.exe on tray\BloodlightTray.cs first."
}

if ($StartWithWindows) {
    & $tray --register-startup
    Write-Host "Enabled Start with Windows (Startup\Bloodlight.lnk)."
}

Start-Process -FilePath $tray -WorkingDirectory $PSScriptRoot
Write-Host "Bloodlight tray daemon started. Press Alt+Space anywhere."
