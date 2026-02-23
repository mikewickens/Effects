<# 
    Uninstall-JugglerScreensaver.ps1
    
    Removes the Juggler screensaver and restores previous settings.
    
    Run as Administrator.
    
    Usage:
      Right-click → Run with PowerShell
      OR: powershell -ExecutionPolicy Bypass -File Uninstall-JugglerScreensaver.ps1
#>

param(
    [string]$InstallDir = "$env:ProgramFiles\JugglerScreensaver"
)

$ErrorActionPreference = "Stop"

# --- Check admin ---
$isAdmin = ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
if (-not $isAdmin) {
    Write-Host "Relaunching elevated..." -ForegroundColor Cyan
    Start-Process powershell.exe -Verb RunAs -ArgumentList "-ExecutionPolicy Bypass -File `"$($MyInvocation.MyCommand.Definition)`" -InstallDir `"$InstallDir`""
    exit 0
}

Write-Host ""
Write-Host "=== Juggler Screensaver Uninstaller ===" -ForegroundColor Cyan
Write-Host ""

# --- Restore previous screensaver ---
$regPath = "HKCU:\Control Panel\Desktop"
$prevScr = (Get-ItemProperty -Path $regPath -Name "SCRNSAVE.EXE.backup" -ErrorAction SilentlyContinue)."SCRNSAVE.EXE.backup"

if ($prevScr -and (Test-Path $prevScr)) {
    Set-ItemProperty -Path $regPath -Name "SCRNSAVE.EXE" -Value $prevScr
    Remove-ItemProperty -Path $regPath -Name "SCRNSAVE.EXE.backup" -ErrorAction SilentlyContinue
    Write-Host "  Restored previous screensaver: $prevScr" -ForegroundColor Green
}
else {
    # Clear the screensaver setting
    Set-ItemProperty -Path $regPath -Name "SCRNSAVE.EXE" -Value ""
    Set-ItemProperty -Path $regPath -Name "ScreenSaveActive" -Value "0"
    Remove-ItemProperty -Path $regPath -Name "SCRNSAVE.EXE.backup" -ErrorAction SilentlyContinue
    Write-Host "  Screensaver deactivated" -ForegroundColor Green
}

# --- Remove installed files ---
if (Test-Path $InstallDir) {
    Write-Host "  Removing $InstallDir ..." -ForegroundColor White
    Remove-Item $InstallDir -Recurse -Force
    Write-Host "  Files removed" -ForegroundColor Green
}
else {
    Write-Host "  Install directory not found (already removed?)" -ForegroundColor Yellow
}

Write-Host ""
Write-Host "Juggler screensaver uninstalled." -ForegroundColor Cyan
Write-Host ""
Read-Host "Press Enter to exit"
