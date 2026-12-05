[CmdletBinding()]
param(
    [string]$Package = 'com.cybium.ridehli.spike',
    [int]$Seconds = 60,
    [string]$OutFile = '',
    [string]$Adb = 'C:\Users\Cybium\AppData\Local\Android\Sdk\platform-tools\adb.exe'
)

Set-StrictMode -Version 3.0
$ErrorActionPreference = 'Stop'

if (-not (Test-Path -LiteralPath $Adb)) { throw "adb not found at $Adb" }

$list = & $Adb shell 'dumpsys SurfaceFlinger --list'
$layer = $list | Where-Object { $_ -match [regex]::Escape($Package) -and $_ -match 'SurfaceView' -and $_ -match 'BLAST' } | Select-Object -First 1
if (-not $layer) { throw "No SurfaceView BLAST layer for $Package (is the app running?)" }
$layer = $layer.Trim()
Write-Host "Sampling $layer for $Seconds s"

$seen = New-Object 'System.Collections.Generic.HashSet[double]'
$clock = [Diagnostics.Stopwatch]::StartNew()
$samples = 0
while ($clock.Elapsed.TotalSeconds -lt $Seconds) {
    $lines = & $Adb shell ("dumpsys SurfaceFlinger --latency '" + $layer + "'")
    $samples++
    foreach ($line in $lines) {
        if ($line -match '^(\d+)\s+(\d+)\s+(\d+)$') {
            $value = [double]$Matches[2]
            if ($value -gt 0) { [void]$seen.Add($value) }
        }
    }
    Start-Sleep -Milliseconds 1200
}
$clock.Stop()

$times = @($seen) | Sort-Object
if ($times.Count -lt 30) { throw "Only $($times.Count) frames captured; cannot compute frame rate." }

# Keep only the dominant contiguous run of presentation timestamps: occasional foreign
# clock-domain values show up in the SurfaceFlinger ring buffer and would poison the mean.
$deltas = New-Object 'System.Collections.Generic.List[double]'
for ($i = 1; $i -lt $times.Count; $i++) {
    $d = ($times[$i] - $times[$i - 1]) / 1e9
    if ($d -gt 0 -and $d -lt 0.5) { $deltas.Add($d) }
}
if ($deltas.Count -lt 30) { throw "Only $($deltas.Count) frame intervals; cannot compute frame rate." }
$span = ($deltas | Measure-Object -Sum).Sum
$meanFps = $deltas.Count / $span
$sorted = $deltas | Sort-Object
$p50 = $sorted[[int]($sorted.Count * 0.50)]
$p95 = $sorted[[math]::Min($sorted.Count - 1, [int]($sorted.Count * 0.95))]
$worst = $sorted[$sorted.Count - 1]

$result = [pscustomobject]@{
    package           = $Package
    layer             = $layer
    seconds           = [math]::Round($span, 1)
    frames            = $deltas.Count + 1
    meanFps           = [math]::Round($meanFps, 1)
    p50FrameMs        = [math]::Round($p50 * 1000, 1)
    p95FrameMs        = [math]::Round($p95 * 1000, 1)
    worstFrameMs      = [math]::Round($worst * 1000, 1)
    p95WindowFps      = [math]::Round(1.0 / $p95, 1)
}
$result | Format-List | Out-String | Write-Host
if ($OutFile) {
    $result | ConvertTo-Json | Set-Content -LiteralPath $OutFile -Encoding UTF8
    Write-Host "Wrote $OutFile"
}
