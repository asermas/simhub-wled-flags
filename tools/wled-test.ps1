# Standalone WLED link test - no SimHub required.
# Sends DRGB realtime UDP frames straight to the strip so you can confirm
# the network path, LED count and bar direction before touching SimHub.
#
# Usage:
#   .\wled-test.ps1                              # sweep, wled.local, 60 LEDs
#   .\wled-test.ps1 -Host 192.0.2.50 -Leds 144
#   .\wled-test.ps1 -Pattern flag -Seconds 5

[CmdletBinding()]
param(
    [Alias("Host")]
    [string]$WledHost = "wled.local",
    [int]$Port = 21324,
    [int]$Leds = 60,
    [ValidateSet("sweep", "flag", "checker", "off")]
    [string]$Pattern = "sweep",
    [int]$Seconds = 10,
    [ValidateRange(0.0, 1.0)]
    [double]$Brightness = 1.0
)

$ErrorActionPreference = "Stop"

if ($Leds -lt 1 -or $Leds -gt 490) { throw "Leds must be between 1 and 490 (DRGB single packet limit)." }

try {
    $addr = [System.Net.Dns]::GetHostAddresses($WledHost) |
            Where-Object { $_.AddressFamily -eq 'InterNetwork' } | Select-Object -First 1
} catch {
    throw "Cannot resolve '$WledHost'. Use the device IP address instead."
}
if (-not $addr) { throw "No IPv4 address for '$WledHost'." }

Write-Host "Target: $addr`:$Port, $Leds LEDs, pattern '$Pattern', $Seconds s" -ForegroundColor Cyan

$client = New-Object System.Net.Sockets.UdpClient
$endpoint = New-Object System.Net.IPEndPoint($addr, $Port)
$frame = New-Object byte[] (2 + $Leds * 3)
$frame[0] = 2   # DRGB
$frame[1] = 2   # release back to normal mode 2 s after the last packet

function Set-Led([int]$i, [int]$r, [int]$g, [int]$b) {
    $o = 2 + $i * 3
    $frame[$o]     = [byte][Math]::Round($r * $Brightness)
    $frame[$o + 1] = [byte][Math]::Round($g * $Brightness)
    $frame[$o + 2] = [byte][Math]::Round($b * $Brightness)
}

function Set-All([int]$r, [int]$g, [int]$b) {
    for ($i = 0; $i -lt $Leds; $i++) { Set-Led $i $r $g $b }
}

$sw = [System.Diagnostics.Stopwatch]::StartNew()
try {
    while ($sw.Elapsed.TotalSeconds -lt $Seconds) {
        $t = $sw.ElapsedMilliseconds

        switch ($Pattern) {
            "sweep" {
                $pct = ($t % 4000) / 4000.0
                $lit = [int][Math]::Round($pct * $Leds)
                for ($i = 0; $i -lt $Leds; $i++) {
                    if ($i -lt $lit) {
                        $f = if ($Leds -gt 1) { $i / ($Leds - 1) } else { 0 }
                        if ($f -lt 0.60)      { Set-Led $i 0 255 0 }
                        elseif ($f -lt 0.85)  { Set-Led $i 255 120 0 }
                        else                  { Set-Led $i 255 0 0 }
                    } else { Set-Led $i 0 0 0 }
                }
            }
            "flag" {
                if ([int]($t / 400) % 2 -eq 0) { Set-All 255 170 0 } else { Set-All 0 0 0 }
            }
            "checker" {
                $shift = [int](($t / 150) % 8)
                for ($i = 0; $i -lt $Leds; $i++) {
                    if ([int](($i + $shift) / 4) % 2 -eq 0) { Set-Led $i 255 255 255 } else { Set-Led $i 0 0 0 }
                }
            }
            "off" { Set-All 0 0 0 }
        }

        [void]$client.Send($frame, $frame.Length, $endpoint)
        Start-Sleep -Milliseconds 25
    }
} finally {
    Set-All 0 0 0
    [void]$client.Send($frame, $frame.Length, $endpoint)
    $client.Close()
}

Write-Host "Done. The strip returns to its normal WLED mode within ~2 s." -ForegroundColor Green
