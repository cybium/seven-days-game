$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$files = @(
    (Join-Path $root 'Assets/SevenDays/Rules/RoundRules.cs')
    (Join-Path $root 'Assets/SevenDays/Rules/OfflineSessionRules.cs')
)
Add-Type -Path $files

$script:checks = 0
function Check([bool] $condition, [string] $label) {
    if (-not $condition) { throw "FAIL: $label" }
    $script:checks++
    "PASS: $label"
}

[enum]::GetNames([SevenDays.OfflinePhase]) | Out-Null
$answers = [string[]] @('diya', 'oil lamp')
$s = [SevenDays.OfflineSessionRules]::new(60, 120, 30)
Check ($s.Day -eq 1 -and $s.Phase -eq 'SafeRoom' -and $s.TimeLeft -eq 0) 'new session is Day 1 in safe room'
$s.Tick(999)
Check ($s.Phase -eq 'SafeRoom') 'safe room does not advance on timer'
Check ((-not $s.SubmitAtTerminal(' ', $answers)) -and $s.Phase -eq 'SafeRoom') 'blank submission is ignored'
Check ((-not $s.SubmitAtTerminal('diya', $null)) -and $s.Phase -eq 'SafeRoom') 'missing riddle is ignored'
Check ($s.SubmitAtTerminal(' OIL   Lamp ', $answers)) 'answer accepts variants and normalization'
Check ($s.Day -eq 2 -and $s.Phase -eq 'SafeRoom') 'correct answer advances day without hunt'
Check (-not $s.IncapacitateCompanion()) 'safe room cannot incapacitate companion'
Check (-not $s.SubmitAtTerminal('chair', $answers)) 'incorrect answer does not advance day'
Check ($s.Phase -eq 'Broadcast' -and $s.TimeLeft -eq 4 -and $s.Day -eq 2) 'incorrect answer starts four-second broadcast'
Check (-not $s.SubmitAtTerminal('diya', $answers)) 'no repeat submissions during broadcast'
$s.Tick([single]::NaN)
$s.Tick([single]::PositiveInfinity)
$s.Tick(-1)
Check ($s.TimeLeft -eq 4) 'invalid times do not alter session'
$s.Tick(4)
Check ($s.Phase -eq 'Explore' -and $s.TimeLeft -eq 60) 'exact boundary opens 60-second exploration'
Check (-not $s.IncapacitateCompanion()) 'exploration cannot incapacitate companion'
$s.Tick(61.5)
Check ($s.Phase -eq 'Hunt' -and $s.TimeLeft -eq 118.5) 'explore overflow counts toward the 120-second hunt'
Check ($s.IncapacitateCompanion() -and $s.CompanionDown) 'hunt can incapacitate companion'
Check (-not $s.IncapacitateCompanion()) 'repeat incapacitation is ignored while already down'
$s.Tick(118.5)
Check ($s.Phase -eq 'Return' -and $s.TimeLeft -eq 30 -and $s.CompanionDown) 'incapacitation survives into 30-second return'
Check ($s.RescueCompanion() -and -not $s.CompanionDown -and $s.CompanionRevived) 'return permits rescue'
$s.Tick(30)
Check ($s.Phase -eq 'SafeRoom' -and $s.CompanionRevived -and -not $s.CompanionLost) 'rescued companion stays safe'

[void] $s.SubmitAtTerminal('chair', $answers)
Check (-not $s.CompanionRevived) 'new hunt resets last rescue marker'
$s.Tick(64)
[void] $s.IncapacitateCompanion()
$s.Tick(150)
Check ($s.Phase -eq 'SafeRoom' -and $s.CompanionLost -and -not $s.CompanionDown) 'unrescued companion is permanently lost at return deadline'
[void] $s.SubmitAtTerminal('chair', $answers)
$s.Tick(64)
Check ((-not $s.IncapacitateCompanion()) -and (-not $s.RescueCompanion()) -and $s.CompanionLost) 'lost companion never respawns in the same session'

$quick = [SevenDays.OfflineSessionRules]::new(2, 3, 4)
[void] $quick.SubmitAtTerminal('chair', $answers)
$quick.Tick(7)
Check ($quick.Phase -eq 'Hunt' -and $quick.TimeLeft -eq 2) 'timer carries across multiple phases with configured durations'
Check ($quick.IncapacitateCompanion() -and $quick.RescueCompanion()) 'rescue is permitted during hunt'
$quick.Tick(100)
Check ($quick.Phase -eq 'SafeRoom' -and $quick.TimeLeft -eq 0 -and -not $quick.CompanionLost) 'large tick stops at safe room'
$threw = $false
try { [void] [SevenDays.OfflineSessionRules]::new(0, 1, 1) }
catch { $threw = ($_.Exception.InnerException -is [System.ArgumentOutOfRangeException]) }
Check ($threw) 'nonpositive configured duration is rejected'
"$script:checks offline rules checks passed."
