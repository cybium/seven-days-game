[CmdletBinding()]
param([string]$Serial='emulator-5580',
      [string]$ApkPath='Builds\Android\SevenDays-offline-debug.apk',
      [string]$Artifacts='Logs\AndroidOfflineQA')
Set-StrictMode -Version 3.0
$ErrorActionPreference='Stop'
Set-Location (Join-Path $PSScriptRoot '..')
if($Serial -notmatch '^emulator-[0-9]+$') { throw 'This automated suite only runs on a disposable emulator.' }
$adb=(Get-Command adb.exe).Source
$avd=@(& $adb -s $Serial emu avd name)
if($LASTEXITCODE -ne 0 -or ($avd -notcontains 'SevenDays_Offline_QA_API37' -and $avd -notcontains 'SevenDays_Offline_QA_API25')) { throw 'Unexpected Android device; refusing to change it.' }
$pkg='com.cybium.sevendays'
$apk=(Resolve-Path -LiteralPath $ApkPath).Path
$artifactPath=(New-Item -ItemType Directory -Force -Path $Artifacts).FullName

function Adb {
    & $adb -s $Serial @args
    if ($LASTEXITCODE -ne 0) { throw "ADB command failed: $($args[0]) exit $LASTEXITCODE" }
}
function Capture([string]$name) {
    $target=Join-Path $artifactPath ($name+'.png')
    $pi=[Diagnostics.ProcessStartInfo]::new($adb,"-s $Serial exec-out screencap -p")
    $pi.UseShellExecute=$false; $pi.RedirectStandardOutput=$true; $pi.CreateNoWindow=$true
    $process=[Diagnostics.Process]::Start($pi)
    try {
        $stream=[IO.File]::Create($target)
        try { $process.StandardOutput.BaseStream.CopyTo($stream) } finally { $stream.Dispose() }
        $process.WaitForExit()
        if ($process.ExitCode -ne 0) { throw 'Screenshot capture failed.' }
    } finally { $process.Dispose() }
    $img=[Drawing.Bitmap]::new($target)
    try {
        $samples=0; $magenta=0; $colors=New-Object 'System.Collections.Generic.HashSet[int]'
        for($x=5; $x -lt $img.Width; $x+=18) {
            for($y=[int]($img.Height*.52); $y -lt $img.Height-5; $y+=18) {
                $c=$img.GetPixel($x,$y); $samples++
                if($c.R -ge 200 -and $c.G -le 44 -and $c.B -ge 195) { $magenta++ }
                [void]$colors.Add($c.ToArgb())
            }
        }
        [pscustomobject]@{Path=$target; Width=$img.Width; Height=$img.Height; Magenta=$magenta; Sampled=$samples; ColorCount=$colors.Count}
    } finally { $img.Dispose() }
}
function Resolve-Launcher {
    $entry=Adb shell cmd package resolve-activity --brief -a android.intent.action.MAIN -c android.intent.category.LAUNCHER $pkg |
        Where-Object {$_ -match '^com\.cybium\.sevendays/'} | Select-Object -Last 1
    if(!$entry){
        # This exact exported activity was independently checked in the signed APK.
        # Explicit am start still has to succeed; an install is never a launch pass.
        $entry='com.cybium.sevendays/com.unity3d.player.UnityPlayerGameActivity'
    }
    $entry.Trim()
}
function Read-Trace([string]$name) {
    $lines=@(Adb logcat -d -s 'Unity:*' 'AndroidRuntime:*')
    $lines | Set-Content -LiteralPath (Join-Path $artifactPath ($name+'.log')) -Encoding UTF8
    $lines
}
function Start-App([string]$launcher,[string]$argsText='') {
    # This script owns and has verified the disposable AVD; reset only our test package.
    Adb shell am force-stop $pkg | Out-Null
    Adb logcat -c | Out-Null
    if($argsText){ $report=Adb shell am start -W -n $launcher --es unity $argsText }
    else { $report=Adb shell am start -W -n $launcher }
    $report | Out-Host
    if(($report -join "`n") -match '(?im)^Error') { throw 'Explicit Android activity launch failed.' }
}
function Smoke([string]$flag,[string]$logName,[string]$finish,[int]$seconds) {
    Start-App $launcher $flag
    $until=[DateTime]::UtcNow.AddSeconds($seconds)
    do {
        Start-Sleep -Seconds 2
        $trace=Read-Trace $logName
        $last=$trace | Where-Object {$_ -match $finish} | Select-Object -Last 1
        if($last){break}
    } while([DateTime]::UtcNow -lt $until)
    $trace | Where-Object {$_ -match '\[SD-SMOKE\]|FATAL EXCEPTION|Exception:|Shader.*unsupported' } | Out-Host
    [bool]($last -match ' PASS')
}

Add-Type -AssemblyName System.Drawing
$abis=(Adb shell getprop ro.product.cpu.abilist) -join ','
"Emulator ABIs: $abis"
$legacy='Builds\Android\SevenDays-debug.apk'
if($abis -match '\barm64-v8a\b' -and (Test-Path $legacy)) {
    try {
    Adb install -r (Resolve-Path $legacy).Path | Out-Host
    $l=Resolve-Launcher; Start-App $l
    Start-Sleep -Seconds 6
    $before=Capture '00-original-room'
    $scale=[math]::Max(.5,[math]::Min($before.Width/800.0,$before.Height/420.0))
    Adb shell input tap ([int](95*$scale)) ([int](45*$scale)) | Out-Null
    Start-Sleep -Seconds 4
    $original=Capture '01-original-host'
    $original | ConvertTo-Json -Compress | Out-Host
    $null=Read-Trace '01-original-host'
    } catch { Write-Warning "Original ARM64 reproduction unavailable: $_" }
} else { 'Original ARM64 APK cannot run on this emulator ABI; not reproduced here.' }
Adb install -r $apk | Out-Host
$launcher=Resolve-Launcher
$api=[int]((Adb shell getprop ro.build.version.sdk)-join '')
if ($api -lt 30) {
    Adb shell settings put global airplane_mode_on 1 | Out-Null
    Adb shell am broadcast -a android.intent.action.AIRPLANE_MODE --ez state true | Out-Null
} else { Adb shell cmd connectivity airplane-mode enable | Out-Null }
Adb shell svc wifi disable | Out-Null
Adb shell svc data disable | Out-Null
if(((Adb shell settings get global airplane_mode_on) -join '').Trim() -ne '1') {throw 'Could not disable connectivity for the offline test.'}
Start-App $launcher
Start-Sleep -Seconds 6
$menu=Capture '02-mode-menu'
Adb shell input tap ([int]($menu.Width*.50)) ([int]($menu.Height*.325)) | Out-Null
Start-Sleep -Seconds 4
$room=Capture '03-offline-room'
$roomTrace=Read-Trace '03-offline-room'
$rendered=($room.Magenta -eq 0 -and $room.ColorCount -ge 5 -and [bool]($roomTrace -match 'Greybox shader supported') -and [bool]($roomTrace -match 'Offline session started'))
$room | ConvertTo-Json -Compress | Out-Host
$offline=Smoke '-sevenDaysOfflineSmoke' '04-offline-smoke' '\[SD-SMOKE\] OFFLINE (PASS|FAIL)' 35
$host=Smoke '-sevenDaysHostSmoke' '05-host-smoke' '\[SD-SMOKE\] HOST (PASS|FAIL)' 17
[pscustomobject]@{Emulator=$Serial; AirplaneMode=$true; RoomRendered=$rendered; OfflineSmokePassed=$offline; SingleHostSmokePassed=$host; Artifacts=$artifactPath} | ConvertTo-Json
if(!$rendered -or !$offline -or !$host) {throw 'At least one Android QA gate did not pass; inspect the individual logs and screenshots.'}
