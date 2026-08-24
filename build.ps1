# SimHub WLED Flags & RPM - build and install
# Usage: install SimHub first, then run this script (right click > Run with PowerShell).
$ErrorActionPreference = "Stop"

# 1) Locate the SimHub installation
$candidates = @(
    "C:\Program Files (x86)\SimHub",
    "C:\Program Files\SimHub",
    "D:\SimHub"
)
$reg = Get-ItemProperty "HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\*",
                        "HKLM:\SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall\*" -ErrorAction SilentlyContinue |
       Where-Object { $_.DisplayName -like "*SimHub*" -and $_.InstallLocation }
if ($reg) { $candidates = @($reg.InstallLocation) + $candidates }

$simhub = $candidates | Where-Object { $_ -and (Test-Path (Join-Path $_ "SimHub.Plugins.dll")) } | Select-Object -First 1
if (-not $simhub) {
    Write-Host "ERROR: SimHub not found. Install it first: https://www.simhubdash.com" -ForegroundColor Red
    exit 1
}
Write-Host "SimHub: $simhub"

# 2) Collect assembly references from the SimHub folder
$refs = @()
foreach ($dll in @("SimHub.Plugins.dll", "GameReaderCommon.dll", "log4net.dll", "Newtonsoft.Json.dll")) {
    $p = Join-Path $simhub $dll
    if (Test-Path $p) { $refs += "/reference:$p" }
}

# 3) Compile with the .NET Framework compiler (no Visual Studio required)
$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path $csc)) { $csc = "$env:WINDIR\Microsoft.NET\Framework\v4.0.30319\csc.exe" }
if (-not (Test-Path $csc)) {
    Write-Host "ERROR: csc.exe not found. Install .NET Framework 4.x developer files." -ForegroundColor Red
    exit 1
}

$out = Join-Path $PSScriptRoot "SimHubWledFlags.dll"
$src = Join-Path $PSScriptRoot "src\WledFlagsPlugin.cs"

& $csc /nologo /target:library /platform:anycpu /optimize+ /out:"$out" @refs "$src"
if ($LASTEXITCODE -ne 0) {
    Write-Host "ERROR: build failed, see the compiler output above." -ForegroundColor Red
    exit 1
}
Write-Host "Built: $out" -ForegroundColor Green

# 4) Copy into the SimHub folder (elevates if needed)
try {
    Copy-Item $out $simhub -Force
    Write-Host "Installed: $simhub\SimHubWledFlags.dll" -ForegroundColor Green
} catch {
    Write-Host "Administrator rights required, confirm the UAC prompt..." -ForegroundColor Yellow
    Start-Process powershell -Verb RunAs -Wait -ArgumentList "-NoProfile", "-Command", "Copy-Item '$out' '$simhub' -Force"
    if (Test-Path (Join-Path $simhub "SimHubWledFlags.dll")) {
        Write-Host "Installed: $simhub\SimHubWledFlags.dll" -ForegroundColor Green
    } else {
        Write-Host "Copy failed - move '$out' into '$simhub' manually." -ForegroundColor Red
        exit 1
    }
}

Write-Host ""
Write-Host "Last step: start SimHub -> enable 'WLED Flags & RPM' (Settings > Plugins) -> restart SimHub." -ForegroundColor Cyan
Write-Host "Settings file: $env:APPDATA\SimHubWledFlags.cfg (created on first run)"
