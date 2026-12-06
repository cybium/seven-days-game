[CmdletBinding()]
param(
    [string]$ExePath = 'Builds\Windows\RIDEHLI-m2a\RIDEHLI-m2a.exe',
    [string]$LogPath = 'Logs\m2a\windows-smoke.log',
    [string]$ShotDir = 'Logs\m2a',
    [int]$TimeoutSeconds = 240
)

Set-StrictMode -Version 3.0
$ErrorActionPreference = 'Stop'
$project = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..')).Path

function Resolve-ProjectPath([string]$Path) {
    if (-not [IO.Path]::IsPathRooted($Path)) { $Path = Join-Path $project $Path }
    return [IO.Path]::GetFullPath($Path)
}

$ExePath = Resolve-ProjectPath $ExePath
$LogPath = Resolve-ProjectPath $LogPath
$ShotDir = Resolve-ProjectPath $ShotDir
if (-not (Test-Path -LiteralPath $ExePath -PathType Leaf)) { throw "Windows player missing: $ExePath" }
New-Item -ItemType Directory -Force -Path (Split-Path -Parent $LogPath) | Out-Null
New-Item -ItemType Directory -Force -Path $ShotDir | Out-Null

$arguments = @(
    '-ridehliNightSmoke',
    ('-ridehliShotDir:{0}' -f $ShotDir),
    '-screen-width', '1600', '-screen-height', '900',
    '-logFile', ('"{0}"' -f $LogPath)
)

Write-Host "Running: $ExePath"
$process = Start-Process -FilePath $ExePath -ArgumentList $arguments -WorkingDirectory (Split-Path -Parent $ExePath) -PassThru
if (-not $process.WaitForExit($TimeoutSeconds * 1000)) {
    $process.Kill()
    throw "Smoke test did not quit within $TimeoutSeconds s; log: $LogPath"
}
Write-Output "Exit code: $($process.ExitCode)"

if (-not (Test-Path -LiteralPath $LogPath -PathType Leaf)) { throw "No log at $LogPath" }
$summary = Select-String -LiteralPath $LogPath -Pattern '\[RIDEHLI-SMOKE\]'
$summary | ForEach-Object { $_.Line }
$fails = @($summary | Where-Object { $_.Line -match 'FAIL ' })
if ($fails.Count -gt 0) { throw "$($fails.Count) smoke check(s) failed." }
if (-not ($summary | Where-Object { $_.Line -match 'SUMMARY' })) { throw 'Smoke did not reach SUMMARY.' }
