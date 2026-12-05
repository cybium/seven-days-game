$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$files = Get-ChildItem (Join-Path $root 'Assets/Ridehli/Core') -Filter *.cs | ForEach-Object { $_.FullName }
Add-Type -Path $files

$script:checks = 0
function Check([bool] $condition, [string] $label) {
    if (-not $condition) { throw "FAIL: $label" }
    $script:checks++
    "PASS: $label"
}

function Check-Near([single] $actual, [single] $expected, [string] $label) {
    if ([Math]::Abs($actual - $expected) -gt 0.0005) {
        throw "FAIL: $label. Expected $expected, got $actual."
    }
    $script:checks++
    "PASS: $label"
}

function New-Sound([int] $zone, [single] $x, [single] $z, [single] $loud, [string] $source) {
    return [Ridehli.Core.SoundEvent]::new($zone, $x, $z, $loud, $source)
}

# ---------- Flat graph and shortest-path attenuation ----------
$flat = [Ridehli.Core.Flat]::CreateDefault()
$living = $flat.FindZone('LivingRoom').Id
$hall = $flat.FindZone('Hallway').Id
$kitchen = $flat.FindZone('Kitchen').Id
$bed1 = $flat.FindZone('Bedroom1').Id
$bed2 = $flat.FindZone('Bedroom2').Id
$bath = $flat.FindZone('Bathroom').Id
$balcony = $flat.FindZone('Balcony').Id

Check ($flat.ZoneCount -eq 7) 'default flat has seven zones'
Check ($flat.GetZone($living).IsSafeRoom -and $flat.SafeRoomZone -eq $living) 'living room is the only safe room'
Check-Near ($flat.PathAttenuation($hall, $kitchen)) 0.5 'open doorway attenuates by 0.5'
Check-Near ($flat.PathAttenuation($kitchen, $kitchen)) 0 'same zone has no path attenuation'
Check-Near ($flat.PathAttenuation($balcony, $living)) 0.55 'balcony glass door keeps its own, higher attenuation'
[void] $flat.SetDoor($hall, $kitchen, $true)
Check-Near ($flat.PathAttenuation($hall, $kitchen)) 0.8 'closed door adds attenuation'
Check ($flat.IsDoorClosed($hall, $kitchen)) 'door state is queryable'
[void] $flat.SetDoor($hall, $kitchen, $false)
Check-Near ($flat.PathAttenuation($hall, $kitchen)) 0.5 'reopened door restores the cheap path'
Check (-not $flat.SetDoor($living, $bed2, $true)) 'rooms without an edge have no door to close'

# ---------- Hearing: walls, doors, masks, distance ----------
$sneak = New-Sound $kitchen 0 0 0.2 'test'
$sprint = New-Sound $kitchen 0 0 0.9 'test'
$walk = New-Sound $kitchen 0 0 0.5 'test'
$soft = New-Sound $kitchen 0 0 0.5 'relay'
$loud = New-Sound $kitchen 0 0 0.95 'relay'

Check ([Ridehli.Core.Hearing]::IsAudible($flat, $sneak, $kitchen, 0, 0)) 'sneaking is heard in its own room'
Check (-not [Ridehli.Core.Hearing]::IsAudible($flat, $sneak, $hall, 0, 0)) 'sneaking does not carry through a wall'
Check ([Ridehli.Core.Hearing]::IsAudible($flat, $sprint, $hall, 0, 0)) 'sprinting carries into the next room'
Check-Near ([Ridehli.Core.Hearing]::PerceivedLevel($flat, $sprint, $hall, 0, 0)) 0.4 'sprint through an open door arrives at 0.4'
Check ([Ridehli.Core.Hearing]::IsAudible($flat, $soft, $kitchen, 0, 0)) 'soft relay is heard inside the relay room'
Check (-not [Ridehli.Core.Hearing]::IsAudible($flat, $soft, $hall, 0, 0)) 'soft relay is not heard in the adjacent room'
Check ([Ridehli.Core.Hearing]::IsAudible($flat, $loud, $hall, 0, 0)) 'loud relay is heard in the adjacent room'
Check (-not [Ridehli.Core.Hearing]::IsAudible($flat, $loud, $bed2, 0, 0)) 'loud relay dies after one wall'

[void] $flat.SetDoor($hall, $kitchen, $true)
Check-Near ([Ridehli.Core.Hearing]::PerceivedLevel($flat, $sprint, $hall, 0, 0)) 0.1 'sprint is quieter through a closed door'
Check (-not [Ridehli.Core.Hearing]::IsAudible($flat, $walk, $hall, 0, 0)) 'walking is silent through a closed door'
[void] $flat.SetDoor($hall, $kitchen, $false)

Check-Near ([Ridehli.Core.Hearing]::PerceivedLevel($flat, $sprint, $kitchen, 6, 0)) 0.3 'same-room sound fades with distance'
Check ([Ridehli.Core.Hearing]::IsAudible($flat, $sprint, $kitchen, 6, 0)) 'a sprint six metres away still carries'
Check (-not [Ridehli.Core.Hearing]::IsAudible($flat, $sprint, $kitchen, 10, 0)) 'a sprint ten metres away is gone'

$bed1Zone = $flat.GetZone($bed1)
$bed1Zone.SetMask([Ridehli.Core.Zone]::DefaultFanMask)
Check (-not [Ridehli.Core.Hearing]::IsAudible($flat, (New-Sound $bed1 0.5 0 0.2 'sneak'), $bed1, 0, 0)) 'ceiling fan masks a sneak in the same room'
Check ([Ridehli.Core.Hearing]::IsAudible($flat, (New-Sound $bed1 0.5 0 0.9 'sprint'), $bed1, 0, 0)) 'ceiling fan does not mask a sprint'
$bed1Zone.SetMask([Ridehli.Core.Zone]::DefaultPumpMask)
Check (-not [Ridehli.Core.Hearing]::IsAudible($flat, (New-Sound $bed1 0.5 0 0.5 'walk'), $bed1, 0, 0)) 'water pump masks a walk'
$bed1Zone.SetMask(0)
Check ([Ridehli.Core.Hearing]::IsAudible($flat, (New-Sound $bed1 0.5 0 0.5 'walk'), $bed1, 0, 0)) 'mask can be turned off again'

# ---------- Night director: timings and transitions ----------
$queue = [Ridehli.Core.GameEventQueue]::new()
$director = [Ridehli.Core.NightDirector]::new($queue)
$director.Begin(1)
Check ($director.Phase -eq 'Briefing' -and $director.TimeLeft -eq 20 -and $director.Night -eq 1) 'night opens with a twenty second briefing'
$director.Tick(0)
$director.Tick([single]::NaN)
$director.Tick([single]::PositiveInfinity)
Check ($director.TimeLeft -eq 20) 'invalid ticks do not move the clock'
$director.Tick(5)
Check-Near ($director.TimeLeft) 15 'briefing counts down'
$director.Tick(15)
Check ($director.Phase -eq 'PowerCut' -and $director.TimeLeft -eq 150) 'exact boundary cuts the power for 150 seconds'
Check (-not $director.Answer($true)) 'answers are refused before the evidence arrives'
Check ($director.BringEvidence()) 'evidence opens the answer window'
Check ($director.Phase -eq 'Answering' -and $director.TimeLeft -eq 25) 'answering lasts 25 seconds'
Check ($director.Answer($true) -and $director.Phase -eq 'NightCleared') 'a correct answer clears the night'
Check ($director.Cleared) 'correct answer is recorded on the director'
$director.Tick(4)
Check ($director.Phase -eq 'NightEnded' -and $director.TimeLeft -eq 0) 'cleared night ends after its short hold'
$director.Tick(30)
Check ($director.Phase -eq 'NightEnded') 'night ended is terminal until the host starts another night'

$director.Begin(2)
$director.Tick(20)
[void] $director.BringEvidence()
Check ($director.Answer($false)) 'a wrong answer is accepted'
Check ($director.Phase -eq 'PenaltyHunt' -and $director.WarningLeft -eq 3) 'wrong answer starts a three second warning'
Check ($director.SafeRoomSafe) 'living room is still safe during the warning'
$director.Tick(3)
Check ($director.SafeRoomSafe -eq $false -and $director.WarningLeft -eq 0) 'living room stops being safe once the warning ends'
Check (-not $director.Cleared) 'wrong answer is not a cleared night'
$director.Tick(25)
Check ($director.Phase -eq 'NightEnded') 'penalty hunt ends the night after its 25 seconds'

$director.Begin(3)
$director.Tick(20)
[void] $director.BringEvidence()
$director.Tick(25)
Check ($director.Phase -eq 'PenaltyHunt') 'answer timeout becomes a penalty hunt'

$director.Begin(1)
$director.Tick(170)
Check ($director.Phase -eq 'PenaltyHunt') 'running out of power-cut time is a miss, not an answer'

$tooShort = $false
try { [void] [Ridehli.Core.NightDirector]::new($queue, 0, 150, 25, 3, 25, 4) }
catch { $tooShort = $_.Exception.InnerException -is [System.ArgumentOutOfRangeException] }
Check $tooShort 'nonpositive briefing duration is rejected'

$phases = $queue.Drain()
Check (($phases | Where-Object { $_.Kind -eq 'PhaseChanged' }).Count -ge 5) 'phase changes are published as events'
Check (($phases | Where-Object { $_.Kind -eq 'NightResult' -and $_.Flag }).Count -ge 1) 'a cleared night publishes a winning night result'

# ---------- Entity brain: hearing, memory, searching, catching ----------
function New-Brain([single] $seed) {
    $brainQueue = [Ridehli.Core.GameEventQueue]::new()
    $brainRandom = [Ridehli.Core.SeededRandom]::new([int] $seed)
    return [Ridehli.Core.EntityBrain]::new($flat, $brainRandom, $brainQueue)
}

$brain = New-Brain 3
$brain.ResetForNight(1, $hall, 0, 0)
Check ($brain.State -eq 'Dormant') 'a new night leaves the entity dormant'
Check (-not $brain.Hear((New-Sound $hall 0 0 0.9 'player:0'))) 'a dormant entity hears nothing'
$brain.Wake()
Check ($brain.State -eq 'Wander') 'waking the entity starts it wandering'
$brain.Place($hall, 0, 0)
Check ($brain.Hear((New-Sound $hall 0 0 0.9 'player:0'))) 'an awake entity hears a sprint in its room'
Check ($brain.State -eq 'Chase' -and $brain.Target.Zone -eq $hall) 'a loud nearby sound starts a chase'
Check ($brain.TryCatch('player:0', 0.5, $false)) 'a chase catches the source it is chasing'
Check (-not $brain.TryCatch('player:1', 0.5, $false)) 'a chase ignores a different source'
Check (-not $brain.TryCatch('player:0', 0.5, $true)) 'a hiding survivor is never caught'
Check (-not $brain.TryCatch('player:0', 3.0, $false)) 'a catch needs to be within the catch radius'
[void] $brain.Tick(9)
Check ($brain.State -eq 'Wander') 'the chase gives up when the sound goes stale'

$brain = New-Brain 4
$brain.ResetForNight(1, $hall, 0, 0)
$brain.Wake()
$brain.Place($hall, 0, 0)
Check ($brain.Hear((New-Sound $bed1 0 0 0.9 'player:0'))) 'a sprint one room away is audible'
Check ($brain.State -eq 'Investigate' -and $brain.Target.Zone -eq $bed1) 'a moderate sound is investigated, not chased'
Check-Near ($brain.Confidence) 0.4 'memory strength equals what was heard'
[void] $brain.Hear((New-Sound $hall 0 0 0.2 'player:1'))
Check ($brain.Target.Zone -eq $bed1) 'a quiet sound does not override a louder lead'
[void] $brain.Hear((New-Sound $bed2 0 0 0.9 'player:1'))
Check ($brain.Target.Zone -eq $bed2) 'an equally loud fresher sound takes over'
[void] $brain.Hear((New-Sound $bed1 0 0 1.0 'object'))
Check ($brain.Target.Zone -eq $bed1) 'a louder sound overrides the lead'
[void] $brain.Tick(3)
Check ($brain.Confidence -lt 0.4) 'memory decays with time'
[void] $brain.Tick(6)
[void] $brain.Hear((New-Sound $bed2 0 0 0.9 'player:2'))
Check ($brain.Target.Zone -eq $bed2) 'a fresh sound wins again after the old lead faded'

$brain.Place($hall, 0, 0)
$brain.ResetForNight(1, $hall, 0, 0)
$brain.Wake()
Check ($brain.Hear((New-Sound $living 0 0 0.9 'player:0'))) 'the entity can hear into the safe room'
Check ($brain.Target.HasTarget -eq $false -and $brain.State -eq 'Wander') 'it refuses to step into the safe living room'
Check ($brain.LastHeardZone -eq $living) 'the safe room fragment is still remembered for the dead view'
$brain.CanEnterSafeRoom = $true
[void] $brain.Hear((New-Sound $living 0 0 0.9 'player:0'))
Check ($brain.Target.Zone -eq $living) 'a penalty hunt lets it enter the living room'

$brain = New-Brain 5
$brain.ResetForNight(1, $hall, 0, 0)
$brain.Wake()
$brain.Place($hall, 0, 0)
[void] $brain.Hear((New-Sound $kitchen 0 0 0.9 'player:0'))
Check ($brain.Target.Zone -eq $kitchen -and $brain.State -eq 'Investigate') 'it walks toward the noise'
$brain.Place($kitchen, 0, 0)
[void] $brain.Tick(0.1)
Check ($brain.State -eq 'SearchHide') 'arriving at the noise starts a search'
[void] $brain.Tick(1.5)
Check ($brain.HideInspections -eq 1 -and $brain.State -eq 'Wander') 'one hiding spot inspected, then the lead is dropped'
Check ($brain.HideInspections -le $brain.MaxHideInspectionsPerNight) 'inspection budget is respected'

$brain = New-Brain 6
$brain.MaxHideInspectionsPerNight = 1
$brain.ResetForNight(1, $hall, 0, 0)
$brain.Wake()
$brain.Place($hall, 0, 0)
[void] $brain.Hear((New-Sound $bed1 0 0 0.9 'player:0'))
$brain.Place($bed1, 0, 0)
[void] $brain.Tick(0.1)
[void] $brain.Tick(1.5)
Check ($brain.HideInspections -eq 1) 'first spot uses the single inspection allowed'
$brain.Place($hall, 0, 0)
[void] $brain.Hear((New-Sound $bed2 0 0 0.9 'player:0'))
$brain.Place($bed2, 0, 0)
[void] $brain.Tick(0.1)
Check ($brain.State -eq 'Wander' -and $brain.HideInspections -eq 1) 'no more searches once the nightly budget is spent'

$brain = New-Brain 7
$brain.ResetForNight(1, $hall, 0, 0)
$brain.Wake()
$brain.Place($hall, 0, 0)
$neverSafeRoom = $true
for ($i = 0; $i -lt 30; $i++) {
    $t = $brain.Tick(1.0)
    if ($t.HasTarget -and $t.Zone -eq $living) { $neverSafeRoom = $false }
    $brain.Place($hall, 0, 0)
}
Check $neverSafeRoom 'wandering never crosses into the safe room'

# ---------- Run rules through the session ----------
$flatA = [Ridehli.Core.Flat]::CreateDefault()
$session = [Ridehli.Core.NightSession]::new($flatA, 7)
[void] $session.AddSurvivor('asha')
[void] $session.AddSurvivor('ravi')
$session.StartRun()
Check ($session.Director.Phase -eq 'Briefing' -and $session.Director.Night -eq 1) 'run starts on night one briefing'
Check ($session.Riddle.Id -eq 1 -and $session.Riddle.CorrectIndex -eq 1) 'night one uses the first sample paheli'
Check ($session.Entity.State -eq 'Dormant') 'the entity sleeps during the briefing'
Check ($session.GetSurvivor(0).Zone -eq $living -and $session.GetSurvivor(1).Zone -eq $living) 'briefing seats everyone in the safe room'
Check ($session.AliveCount -eq 2) 'two survivors are alive'
Check (-not $session.Broadcast(0, 0, 'Soft')) 'nobody can broadcast before anyone is dead'
$session.Tick(20)
Check ($session.Director.Phase -eq 'PowerCut' -and $session.Entity.State -eq 'Wander') 'power cut wakes the entity'
Check ($session.DeliverEvidence(0)) 'evidence delivered from the safe room opens the answer window'
Check (-not $session.DeliverEvidence(0)) 'evidence cannot be delivered twice'
Check ($session.SubmitAnswer(1)) 'the group can answer'
$session.Tick(4)
Check ($session.Run.CorrectAnswers -eq 1 -and $session.Run.Night -eq 2) 'correct night advances the run'
Check ($session.Director.Phase -eq 'Briefing' -and $session.Riddle.Id -eq 2) 'next night briefs with its own paheli'

$session.Tick(20)
[void] $session.MoveSurvivor(0, $hall, 0, 0, $false)
Check (-not $session.DeliverEvidence(0)) 'evidence must reach the safe room computer'
[void] $session.MoveSurvivor(0, $living, 0, 0, $false)
Check ($session.DeliverEvidence(0)) 'a survivor in the safe room can deliver'
Check ($session.SubmitAnswer(0)) 'a wrong answer is still accepted as an answer'
Check ($session.Director.Phase -eq 'PenaltyHunt' -and $session.Director.SafeRoomSafe) 'wrong answer warns before the room opens'
$session.Tick(0.1)
Check ($session.Entity.CanEnterSafeRoom -eq $false) 'the entity is held out during the warning'
$session.Tick(3)
Check ($session.Entity.CanEnterSafeRoom -and (-not $session.Director.SafeRoomSafe)) 'penalty hunt opens the living room'
$session.Tick(24.9)
Check ($session.Run.Misses -eq 1 -and $session.Run.Night -eq 3) 'the miss is filed and night three begins'
Check-Near ($session.Run.SpeedMultiplier) 1.1 'one miss raises entity speed by ten percent'
$session.Tick(20)
$session.Tick(150)
Check ($session.Director.Phase -eq 'PenaltyHunt') 'unanswered power cut turns into a penalty hunt'
$session.Tick(28)
Check ($session.Run.Outcome -eq 'Lost' -and $session.Run.IsOver) 'one correct answer out of three loses the run'
Check-Near ($session.Run.SpeedMultiplier) 1.2 'speed bonus is capped at twenty percent'
$sessionLog = $session.Events.Drain()
Check (($sessionLog | Where-Object { $_.Kind -eq 'RunResult' -and -not $_.Flag }).Count -eq 1) 'a lost run publishes one losing run result'

$flatB = [Ridehli.Core.Flat]::CreateDefault()
$winner = [Ridehli.Core.NightSession]::new($flatB, 9)
[void] $winner.AddSurvivor('asha')
[void] $winner.AddSurvivor('ravi')
$winner.StartRun()
$winner.Tick(20)
[void] $winner.DeliverEvidence(0)
[void] $winner.SubmitAnswer(1)
$winner.Tick(4)
$winner.Tick(20)
[void] $winner.DeliverEvidence(0)
[void] $winner.SubmitAnswer(2)
$winner.Tick(4)
$winner.Tick(20)
[void] $winner.DeliverEvidence(0)
[void] $winner.SubmitAnswer(2)
$winner.Tick(28)
Check ($winner.Run.CorrectAnswers -eq 2 -and $winner.Run.Outcome -eq 'Won') 'two correct answers and a survivor win the run'
Check ($winner.Run.Night -eq 3) 'a finished run stays on night three'

$flatC = [Ridehli.Core.Flat]::CreateDefault()
$lonely = [Ridehli.Core.NightSession]::new($flatC, 11)
[void] $lonely.AddSurvivor('solo')
$lonely.StartRun()
$lonely.Tick(20)
[void] $lonely.MoveSurvivor(0, $hall, 0, 0, $false)
$lonely.MoveEntity($hall, 0, 0)
[void] $lonely.MakeNoise(0, 0.5)
Check ($lonely.Entity.State -eq 'Investigate') 'a walk pulls the entity in'
Check ($lonely.TryCatch(0, 0.5)) 'a close, unhidden survivor is caught'
Check ($lonely.AliveCount -eq 0 -and $lonely.Run.Outcome -eq 'Lost') 'losing everyone loses the run immediately'
Check ($lonely.Director.Phase -eq 'NightEnded') 'the night is cut short when everyone is caught'
$caughtLog = $lonely.Events.Drain()
Check (($caughtLog | Where-Object { $_.Kind -eq 'PlayerCaught' }).Count -eq 1) 'the catch is published'
Check (($caughtLog | Where-Object { $_.Kind -eq 'RunResult' -and -not $_.Flag }).Count -eq 1) 'the immediate loss is published'

$flatD = [Ridehli.Core.Flat]::CreateDefault()
$doomed = [Ridehli.Core.NightSession]::new($flatD, 12)
[void] $doomed.AddSurvivor('asha')
[void] $doomed.AddSurvivor('ravi')
$doomed.StartRun()
$doomed.Tick(20)
[void] $doomed.MoveSurvivor(0, $hall, 0, 0, $false)
[void] $doomed.MoveSurvivor(1, $hall, 0, 0, $false)
$doomed.MoveEntity($hall, 0, 0)
[void] $doomed.MakeNoise(0, 0.5)
Check ($doomed.TryCatch(0, 0.5)) 'one of two survivors can die'
$doomed.Tick(150)
$doomed.Tick(28)
Check ($doomed.Director.Phase -eq 'Briefing' -and $doomed.Director.Night -eq 2) 'the run continues with a survivor left'
Check ($doomed.GetSurvivor(0).Alive -eq $false -and $doomed.AliveCount -eq 1) 'death is permanent across nights'
Check ($doomed.GetSurvivor(1).Zone -eq $living) 'the living are seated in the safe room for the next briefing'

# ---------- The Dead Line ----------
$flatE = [Ridehli.Core.Flat]::CreateDefault()
$dead = [Ridehli.Core.NightSession]::new($flatE, 13)
[void] $dead.AddSurvivor('asha')
[void] $dead.AddSurvivor('ravi')
[void] $dead.AddSurvivor('meera')
$dead.StartRun()
$dead.Tick(20)
[void] $dead.MoveSurvivor(0, $hall, 0, 0, $false)
[void] $dead.MoveSurvivor(1, $hall, 0, 0, $false)
[void] $dead.MoveSurvivor(2, $kitchen, 0, 0, $false)
$dead.MoveEntity($hall, 0, 0)
[void] $dead.MakeNoise(0, 0.5)
Check ($dead.TryCatch(0, 0.5)) 'first death registers'
Check ($dead.TryCatch(1, 0.5)) 'second death registers'
$view = $dead.CreateDeadView()
Check ($view.DeadPlayerIds.Length -eq 2 -and $view.DeadPlayerIds[0] -eq 0 -and $view.DeadPlayerIds[1] -eq 1) 'dead view lists the dead in rotation order'
Check ($view.ActiveDeadPlayerId -eq 0) 'control starts with the first dead survivor'
Check ($view.AlliesIn($kitchen) -eq 1 -and $view.AlliesIn($hall) -eq 0) 'dead view counts living allies per room'
Check ($view.CooldownLeft -eq 0 -and $view.ClueDelivered -eq $false) 'relay starts ready with the clue unspent'
Check ($view.RelayZones.Length -eq 3) 'three relays are exposed to the dead'
Check ($dead.Broadcast(2, 0, 'Soft') -eq $false) 'a living survivor cannot use the line'
Check ($dead.Broadcast(0, 1, 'Soft')) 'the first dead survivor can broadcast'
$view = $dead.CreateDeadView()
Check ($view.ClueDelivered) 'the first broadcast spends the clue'
Check ($view.ActiveDeadPlayerId -eq 1) 'control rotates after a broadcast'
Check-Near ($view.CooldownLeft) 15 'the team shares one fifteen second cooldown'
Check ($dead.Broadcast(1, 2, 'Loud') -eq $false) 'cooldown blocks a second broadcast'
$dead.Tick(15)
Check ($dead.Relays.CooldownReady) 'cooldown expires after fifteen seconds'
Check ($dead.Broadcast(0, 2, 'Loud')) 'the line is usable again'
$view = $dead.CreateDeadView()
Check ($view.LastHeardZone -eq $hall) 'dead view shows where the entity last heard something'
Check ($view.ActiveDeadPlayerId -eq 1) 'control passed back to the other survivor'
$relayLog = $dead.Events.Drain()
Check (($relayLog | Where-Object { $_.Kind -eq 'ClueCaption' }).Count -eq 1) 'exactly one clue caption per night'
Check (($relayLog | Where-Object { $_.Kind -eq 'BroadcastAccepted' }).Count -eq 2) 'both accepted broadcasts are published'
Check ((($relayLog | Where-Object { $_.Kind -eq 'ClueCaption' })[0].Text) -eq $dead.Riddle.DeadShortcutHinglish) 'the caption carries the night shortcut in Hinglish'
Check (($relayLog | Where-Object { $_.Kind -eq 'SoundHeard' }).Count -ge 1) 'a broadcast is a sound the entity can hear'
$before = $dead.Relays.ActiveDeadPlayer
$dead.Tick(5)
Check ($dead.Relays.ActiveDeadPlayer -ne $before) 'five idle seconds pass control automatically'

# ---------- Determinism ----------
function Get-Trace([int] $seed) {
    $traceFlat = [Ridehli.Core.Flat]::CreateDefault()
    $traceSession = [Ridehli.Core.NightSession]::new($traceFlat, $seed)
    [void] $traceSession.AddSurvivor('asha')
    [void] $traceSession.AddSurvivor('ravi')
    $traceSession.StartRun()
    $lines = New-Object System.Collections.Generic.List[string]
    for ($i = 0; $i -lt 700; $i++) {
        $traceSession.Tick(0.1)
        $lines.Add($traceSession.EntityTarget.ToString())
        foreach ($e in $traceSession.Events.Drain()) { $lines.Add($e.ToString()) }
    }
    return ($lines -join "`n")
}

$first = Get-Trace 42
$second = Get-Trace 42
Check ($first.Length -gt 0 -and $first -ceq $second) 'the same seed reproduces the same night trace'

"$script:checks night core checks passed."
