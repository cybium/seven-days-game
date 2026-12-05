[CmdletBinding()]
param(
    [string]$EditorPath = (Join-Path ${env:ProgramFiles} 'Unity\Hub\Editor\6000.3.28f1\Editor\Unity.exe'),
    [string]$ApkPath = 'Builds\Android\SevenDays-debug.apk',
    [string]$LogPath = '',
    [switch]$IncludeEmulatorAbi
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
    throw "Unity Editor not found at '$EditorPath'. Supply -EditorPath to the installed Unity.exe."
}
$EditorPath = (Resolve-Path -LiteralPath $EditorPath).Path
$ApkPath = Resolve-ProjectPath $ApkPath
if ([IO.Path]::GetExtension($ApkPath) -ine '.apk') {
    throw '-ApkPath must end in .apk.'
}
if ([string]::IsNullOrWhiteSpace($LogPath)) {
    $LogPath = 'Logs\SevenDays-Android-{0}.log' -f (Get-Date -Format 'yyyyMMdd-HHmmss-fff')
}
$LogPath = Resolve-ProjectPath $LogPath
if ($LogPath -ieq $ApkPath) { throw '-LogPath must be different from -ApkPath.' }
New-Item -ItemType Directory -Force -Path (Split-Path -Parent $LogPath) | Out-Null

# Record the source before Unity can create settings or asset metadata.
$head = 'unknown'
$workingSource = @()
if (Get-Command git -ErrorAction SilentlyContinue) {
    $id = & git -C $project rev-parse --verify HEAD 2>$null
    if ($LASTEXITCODE -eq 0) {
        $head = $id
        $workingSource = @(& git -C $project status --porcelain -- Assets Packages ProjectSettings tools/Build-Android.ps1)
    }
}
@{
    SourceCommit = $head
    UnityInputsCleanAtStart = ($head -ne 'unknown' -and $workingSource.Count -eq 0)
    ChangedUnityInputs = $workingSource
    StartedUtc = [DateTime]::UtcNow.ToString('o')
    Apk = $ApkPath
} | ConvertTo-Json | Set-Content -LiteralPath ($LogPath + '.source.json') -Encoding UTF8

# Start-Process joins ArgumentList entries; quote paths explicitly for Windows.
$unityArgs = @(
    '-batchmode', '-nographics', '-quit', '-projectPath', ('"{0}"' -f $project),
    '-buildTarget', 'Android', '-executeMethod', 'SevenDays.Editor.BuildTools.BuildAndroid',
    '-sevenDaysApkPath', ('"{0}"' -f $ApkPath), '-logFile', ('"{0}"' -f $LogPath)
)
if ($IncludeEmulatorAbi) { $unityArgs += '-sevenDaysIncludeEmulatorAbi' }
Write-Host "Unity build log: $LogPath"
$process = Start-Process -FilePath $EditorPath -ArgumentList $unityArgs -WorkingDirectory $project -Wait -PassThru
if ($process.ExitCode -ne 0) {
    if (Test-Path -LiteralPath $LogPath -PathType Leaf) {
        Get-Content -LiteralPath $LogPath -Tail 35 | Out-Host
    }
    throw "Unity exited $($process.ExitCode). See '$LogPath'."
}
if (-not (Test-Path -LiteralPath $ApkPath -PathType Leaf)) {
    throw "Unity reported success but did not produce '$ApkPath'. See '$LogPath'."
}
$apk = Get-Item -LiteralPath $ApkPath
if ($apk.Length -le 0) { throw "Unity produced an empty APK. See '$LogPath'." }
Write-Output "Seven Days debug APK: $($apk.FullName) ($($apk.Length) bytes)"
