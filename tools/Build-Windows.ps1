[CmdletBinding()]
param(
    [string]$EditorPath = (Join-Path ${env:ProgramFiles} 'Unity\Hub\Editor\6000.3.28f1\Editor\Unity.exe'),
    [string]$ExePath = 'Builds\Windows\RIDEHLI-m2a\RIDEHLI-m2a.exe',
    [string]$LogPath = ''
)

Set-StrictMode -Version 3.0
$ErrorActionPreference = 'Stop'
$project = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..')).Path

function Resolve-ProjectPath([string]$Path) {
    if (-not [IO.Path]::IsPathRooted($Path)) {
        $Path = Join-Path $project $Path
    }
    return [IO.Path]::GetFullPath($Path)
}

if (-not (Test-Path -LiteralPath $EditorPath -PathType Leaf)) {
    throw "Unity Editor not found at '$EditorPath'."
}
$EditorPath = (Resolve-Path -LiteralPath $EditorPath).Path
$ExePath = Resolve-ProjectPath $ExePath
if ([IO.Path]::GetExtension($ExePath) -ine '.exe') {
    throw '-ExePath must end in .exe.'
}
if ([string]::IsNullOrWhiteSpace($LogPath)) {
    $LogPath = 'Logs\Windows-{0}.log' -f (Get-Date -Format 'yyyyMMdd-HHmmss-fff')
}
$LogPath = Resolve-ProjectPath $LogPath
New-Item -ItemType Directory -Force -Path (Split-Path -Parent $LogPath) | Out-Null
New-Item -ItemType Directory -Force -Path (Split-Path -Parent $ExePath) | Out-Null

$unityArgs = @(
    '-batchmode', '-nographics', '-quit', '-projectPath', ('"{0}"' -f $project),
    '-buildTarget', 'Win64', '-executeMethod', 'SevenDays.Editor.BuildTools.BuildWindows',
    '-sevenDaysWindowsPath', ('"{0}"' -f $ExePath), '-logFile', ('"{0}"' -f $LogPath)
)
Write-Host "Unity build log: $LogPath"
$process = Start-Process -FilePath $EditorPath -ArgumentList $unityArgs -WorkingDirectory $project -Wait -PassThru
if ($process.ExitCode -ne 0) {
    if (Test-Path -LiteralPath $LogPath -PathType Leaf) {
        Get-Content -LiteralPath $LogPath -Tail 40 | Out-Host
    }
    throw "Unity exited $($process.ExitCode). See '$LogPath'."
}
if (-not (Test-Path -LiteralPath $ExePath -PathType Leaf)) {
    throw "Unity reported success but did not produce '$ExePath'. See '$LogPath'."
}
$exe = Get-Item -LiteralPath $ExePath
Write-Output "RIDEHLI Windows player: $($exe.FullName) ($($exe.Length) bytes)"
