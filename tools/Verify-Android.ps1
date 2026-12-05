[CmdletBinding()]
param(
    [string]$ApkPath = 'Builds\Android\SevenDays-debug.apk',
    [Parameter(Mandatory = $true)] [string]$BuildToolsDir,
    [Parameter(Mandatory = $true)] [ValidatePattern('^[0-9a-fA-F]{40}$')] [string]$BuildCommit
)

Set-StrictMode -Version 3.0
$ErrorActionPreference = 'Stop'
$project = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..')).Path
if (-not [IO.Path]::IsPathRooted($ApkPath)) { $ApkPath = Join-Path $project $ApkPath }
$file = Get-Item -LiteralPath $ApkPath
if ($file.PSIsContainer -or $file.Extension -ine '.apk' -or $file.Length -eq 0) { throw 'Expected a non-empty APK file.' }
if ((& git -C $project cat-file -t $BuildCommit) -ne 'commit' -or $LASTEXITCODE -ne 0) { throw 'BuildCommit must exist in this repository.' }
$aapt = Join-Path $BuildToolsDir 'aapt2.exe'
$signer = Join-Path $BuildToolsDir 'apksigner.bat'
foreach ($tool in $aapt, $signer) {
    if (-not (Test-Path -LiteralPath $tool -PathType Leaf)) { throw "Android Build Tools executable missing: $tool" }
}

Add-Type -AssemblyName System.IO.Compression.FileSystem
$zip = [IO.Compression.ZipFile]::OpenRead($file.FullName)
try {
    foreach ($name in 'AndroidManifest.xml', 'classes.dex', 'lib/arm64-v8a/libunity.so', 'lib/arm64-v8a/libil2cpp.so') {
        $entry = $zip.GetEntry($name)
        if ($null -eq $entry -or $entry.Length -eq 0) { throw "APK missing non-empty $name" }
        if ($name.EndsWith('.so')) {
            $stream = $entry.Open()
            $reader = [IO.BinaryReader]::new($stream)
            try { $header = $reader.ReadBytes(20) } finally { $reader.Dispose() }
            if ($header.Length -lt 20 -or $header[0] -ne 0x7f -or $header[1] -ne 69 -or
                $header[2] -ne 76 -or $header[3] -ne 70 -or $header[4] -ne 2 -or $header[5] -ne 1 -or
                $header[18] -ne 183 -or $header[19] -ne 0) { throw "Invalid ARM64 ELF header: $name" }
        }
    }
} finally { $zip.Dispose() }

$badging = & $aapt dump badging $file.FullName
if ($LASTEXITCODE -ne 0 -or -not ($badging -match "^package: name='com\.cybium\.sevendays' ") -or
    -not ($badging -match "^launchable-activity: name='[^']+'")) { throw 'APK manifest cannot be read or the package or launcher is wrong.' }
& $signer verify $file.FullName | Out-Null
if ($LASTEXITCODE -ne 0) { throw 'APK signature verification failed.' }
[pscustomobject]@{
    ApkPath = $file.FullName
    Bytes = $file.Length
    SHA256 = (Get-FileHash -Algorithm SHA256 -LiteralPath $file.FullName).Hash
    BuildCommit = $BuildCommit
    Package = 'com.cybium.sevendays'
    Architecture = 'arm64-v8a'
    LauncherDeclared = $true
    SignatureVerified = $true
    DeviceLaunchTested = $false
} | ConvertTo-Json
