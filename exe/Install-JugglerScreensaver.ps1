<# 
    Install-JugglerScreensaver.ps1
    
    Installs the Unity Juggler demo as a Windows screensaver.
    
    What it does:
      1. Copies the build folder to Program Files
      2. Renames the .exe to .scr  
      3. Registers it as the active screensaver via registry
      4. Drops an uninstall script into the install folder
    
    Run as Administrator (required for Program Files access).
    
    Usage:
      Right-click → Run with PowerShell
      OR: powershell -ExecutionPolicy Bypass -File Install-JugglerScreensaver.ps1
      OR: powershell -ExecutionPolicy Bypass -File Install-JugglerScreensaver.ps1 -SourceDir "C:\my\build"
#>

param(
    [string]$SourceDir = "",
    [string]$InstallDir = "$env:ProgramFiles\JugglerScreensaver",
    [string]$ExeName = "Juggler"
)

$ErrorActionPreference = "Stop"

# --- Detect source directory ---
if ([string]::IsNullOrEmpty($SourceDir)) {
    # Default: same folder as this script, or fall back to known build path
    $scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Definition
    if (Test-Path (Join-Path $scriptDir "$ExeName.exe")) {
        $SourceDir = $scriptDir
    }
    elseif (Test-Path "C:\demo\DemosceneFramework\exe\$ExeName.exe") {
        $SourceDir = "C:\demo\DemosceneFramework\exe"
    }
    else {
        Write-Host ""
        Write-Host "ERROR: Could not find $ExeName.exe" -ForegroundColor Red
        Write-Host "Run this script from the build output folder, or pass -SourceDir" -ForegroundColor Yellow
        Write-Host ""
        Read-Host "Press Enter to exit"
        exit 1
    }
}

$exePath = Join-Path $SourceDir "$ExeName.exe"
if (-not (Test-Path $exePath)) {
    Write-Host "ERROR: $exePath not found." -ForegroundColor Red
    Read-Host "Press Enter to exit"
    exit 1
}

# --- Check admin ---
$isAdmin = ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
if (-not $isAdmin) {
    Write-Host ""
    Write-Host "This script requires Administrator privileges." -ForegroundColor Yellow
    Write-Host "Relaunching elevated..." -ForegroundColor Cyan
    Start-Process powershell.exe -Verb RunAs -ArgumentList "-ExecutionPolicy Bypass -File `"$($MyInvocation.MyCommand.Definition)`" -SourceDir `"$SourceDir`" -InstallDir `"$InstallDir`" -ExeName `"$ExeName`""
    exit 0
}

# --- Install ---
Write-Host ""
Write-Host "=== Juggler Screensaver Installer ===" -ForegroundColor Cyan
Write-Host ""
Write-Host "  Source:  $SourceDir" -ForegroundColor Gray
Write-Host "  Install: $InstallDir" -ForegroundColor Gray
Write-Host ""

# Copy files
if (Test-Path $InstallDir) {
    Write-Host "Removing previous installation..." -ForegroundColor Yellow
    Remove-Item $InstallDir -Recurse -Force
}

Write-Host "Copying files..." -ForegroundColor White
Copy-Item $SourceDir $InstallDir -Recurse -Force

# Rename .exe → .scr
$installedExe = Join-Path $InstallDir "$ExeName.exe"
$installedScr = Join-Path $InstallDir "$ExeName.scr"

if (Test-Path $installedScr) { Remove-Item $installedScr -Force }
Rename-Item $installedExe $installedScr
Write-Host "  Renamed to .scr" -ForegroundColor Green

# Also rename the _Data folder reference won't break — Unity resolves _Data from the exe/scr name,
# so DemosceneFramework.scr looks for DemosceneFramework_Data (same name prefix). No rename needed.

# --- Register screensaver via registry ---
$regPath = "HKCU:\Control Panel\Desktop"

# Save previous screensaver so uninstall can restore it
$prevScr = (Get-ItemProperty -Path $regPath -Name "SCRNSAVE.EXE" -ErrorAction SilentlyContinue)."SCRNSAVE.EXE"
if ($prevScr) {
    Set-ItemProperty -Path $regPath -Name "SCRNSAVE.EXE.backup" -Value $prevScr
    Write-Host "  Previous screensaver backed up" -ForegroundColor Gray
}

Set-ItemProperty -Path $regPath -Name "SCRNSAVE.EXE" -Value $installedScr
Set-ItemProperty -Path $regPath -Name "ScreenSaveActive" -Value "1"

# Set timeout to 5 minutes (300 seconds) if not already set
$timeout = (Get-ItemProperty -Path $regPath -Name "ScreenSaveTimeOut" -ErrorAction SilentlyContinue)."ScreenSaveTimeOut"
if (-not $timeout -or $timeout -eq "0") {
    Set-ItemProperty -Path $regPath -Name "ScreenSaveTimeOut" -Value "300"
    Write-Host "  Timeout set to 5 minutes" -ForegroundColor Gray
}

Write-Host ""
Write-Host "Screensaver registered!" -ForegroundColor Green
Write-Host "  Path: $installedScr" -ForegroundColor Gray
Write-Host ""

# --- Copy uninstall script ---
$uninstallSrc = Join-Path $SourceDir "Uninstall-JugglerScreensaver.ps1"
$uninstallDst = Join-Path $InstallDir "Uninstall-JugglerScreensaver.ps1"
if (Test-Path $uninstallSrc) {
    Copy-Item $uninstallSrc $uninstallDst -Force
    Write-Host "  Uninstall script copied to install folder" -ForegroundColor Gray
}

Write-Host ""
Write-Host "Done! Your Juggler screensaver is now active." -ForegroundColor Cyan
Write-Host ""
Write-Host "To change settings: Right-click Desktop > Personalize > Lock Screen > Screen saver" -ForegroundColor Gray
Write-Host "To uninstall:       Run Uninstall-JugglerScreensaver.ps1 from $InstallDir" -ForegroundColor Gray
Write-Host ""
Read-Host "Press Enter to exit"
