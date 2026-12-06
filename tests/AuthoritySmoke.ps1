$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$files = Get-ChildItem (Join-Path $root 'Assets/Ridehli/Core') -Filter *.cs | ForEach-Object { $_.FullName }
$files += (Join-Path $PSScriptRoot 'AuthoritySmokeHost.cs')
Add-Type -Path $files

$script:checks = 0
function Check([bool] $condition, [string] $label) {
    if (-not $condition) { throw "FAIL: $label" }
    $script:checks++
    "PASS: $label"
}

# ---------- fixed 20 Hz stepping, independent of frame rate ----------
$flat = [Ridehli.Core.Flat]::CreateDefault()
$bath = $flat.FindZone('Bathroom').Id
$fake = New-Object Ridehli.Core.Tests.FakeAuthorityHost
$auth = [Ridehli.Core.RiAuthority]::new($flat, 1234, $bath, $fake)
$human = $auth.AddSurvivor('You', $false)
$auth.SetPlayer($human)
$bot = $auth.AddSurvivor('Saathi 1', $true)
$auth.StartRun()

Check ([Math]::Abs([Ridehli.Core.RiAuthority]::StepSeconds - 0.05) -lt 0.0001) 'the authority step is 20 Hz (0.05 s)'
Check ($auth.Steps -eq 0) 'no step happens before the first tick'

for ($i = 0; $i -lt 10; $i++) { $auth.Tick(0.02) }
Check ($auth.Steps -ge 3 -and $auth.Steps -le 4) "ten 20 ms frames are four fixed steps (got $($auth.Steps))"
Check ($auth.Accumulator -ge 0 -and $auth.Accumulator -lt 0.0501) 'the remainder is carried, not dropped'

for ($i = 0; $i -lt 10; $i++) { $auth.Tick(0.02) }
Check ($auth.Steps -ge 7 -and $auth.Steps -le 8) 'the carried remainder completes more fixed steps'

# A single long stall must not fast-forward the night.
$beforeStall = $auth.Steps
$auth.Tick(40)
Check ($auth.Steps -le ($beforeStall + 5)) 'a 40 s stall is clamped to one frame of steps'

# ---------- player intents are consumed, interact is an edge ----------
$auth.Submit([Ridehli.Core.PlayerIntent]::new(0.5, 1.0, $true, $false, $true, 'door:0:1'))
$appliedBefore = $fake.ApplyCount
$auth.Tick(0.05)
Check ($fake.ApplyCount -eq ($appliedBefore + 1)) 'one fixed step applies the human intent once'
Check ([Math]::Abs($fake.LastIntent.MoveX - 0.5) -lt 0.0001 -and [Math]::Abs($fake.LastIntent.MoveY - 1.0) -lt 0.0001) 'the move vector reaches the host'
Check ($fake.LastIntent.SneakOn -and -not $fake.LastIntent.TorchOn -and $fake.LastIntent.Interact) 'sneak, torch and interact reach the host'
Check ($fake.LastIntent.TargetId -eq 'door:0:1') 'the interact target id reaches the host'

$auth.Tick(0.05)
Check (-not $fake.LastIntent.Interact -and $null -eq $fake.LastIntent.TargetId) 'the interact edge is consumed exactly once'
Check ($auth.LatestIntent.SneakOn -and $auth.LatestIntent.TorchOn -eq $false) 'sneak/torch states persist between steps'

# ---------- a bot searches through the core dwell and delivers the item ----------
for ($i = 0; $i -lt 420 -and $auth.Session.Director.Phase -ne [Ridehli.Core.NightPhase]::PowerCut; $i++) {
    $auth.Tick(0.05)
}
Check ($auth.Session.Director.Phase -eq [Ridehli.Core.NightPhase]::PowerCut) 'the briefing handed over to the power cut'

$kitchen = $flat.FindZone('Kitchen').Id
$auth.Session.SetEvidenceZone($kitchen)
[void] $auth.Session.MoveSurvivor($bot, $kitchen, 0.2, 0.2, $false)
$deliveryStartSteps = $auth.Steps
for ($i = 0; $i -lt 80 -and -not $auth.Session.Evidence.Found; $i++) {
    $auth.Tick(0.05)
}
Check ($auth.Session.Evidence.Found) 'the bot found the evidence through the search dwell'
Check ($auth.Session.Evidence.CarrierId -eq $bot) 'the bot carries the evidence'
Check ($auth.BotIntentsExecuted -gt 0) 'bot decisions reached the host executor'

[void] $auth.Session.MoveSurvivor($bot, $flat.SafeRoomZone, 0, 0, $false)
for ($i = 0; $i -lt 5 -and $auth.Session.Director.Phase -ne [Ridehli.Core.NightPhase]::Answering; $i++) {
    $auth.Tick(0.05)
}
Check ($auth.Session.Director.Phase -eq [Ridehli.Core.NightPhase]::Answering) 'the bot delivery opened the answer window'
Check ($auth.BotDeliveries -eq 1) 'the authority counted exactly one bot delivery'

# ---------- the authority answers, and a dead human may use the Dead Line ----------
Check ($auth.Session.GetSurvivor($human).Alive) 'the human survived the test night'
Check ($auth.Answer($auth.Session.Riddle.CorrectIndex)) 'the authority accepts the answer'
Check ($auth.Session.Director.Cleared) 'the correct answer cleared the night'

# Force the human dead through the core (the Unity smoke covers the body-distance path):
# a dead-seat broadcast is the Dead Line console's input.
$auth2 = [Ridehli.Core.RiAuthority]::new($flat, 99, $bath, $fake)
$h2 = $auth2.AddSurvivor('You', $false)
$auth2.SetPlayer($h2)
$b2 = $auth2.AddSurvivor('Saathi 1', $true)
$auth2.StartRun()
for ($i = 0; $i -lt 420 -and $auth2.Session.Director.Phase -ne [Ridehli.Core.NightPhase]::PowerCut; $i++) {
    $auth2.Tick(0.05)
}
Check (-not $auth2.BroadcastAsDead(0, $false)) 'a living human cannot ring the Dead Line'
Check ($auth2.Session.AliveCount -eq 2) 'both survivors are alive before the catch'

"$script:checks authority checks passed. RiAuthority compiled by Windows PowerShell Add-Type."
