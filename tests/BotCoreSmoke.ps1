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

$script:flat = [Ridehli.Core.Flat]::CreateDefault()
$living = $script:flat.FindZone('LivingRoom').Id
$hall = $script:flat.FindZone('Hallway').Id
$kitchen = $script:flat.FindZone('Kitchen').Id
$bed1 = $script:flat.FindZone('Bedroom1').Id
$bed2 = $script:flat.FindZone('Bedroom2').Id
$bath = $script:flat.FindZone('Bathroom').Id
$balcony = $script:flat.FindZone('Balcony').Id

function New-View {
    param(
        [int] $SurvivorId = 0,
        [int] $Zone = 1,
        [single] $X = 0,
        [single] $Z = 0,
        [bool] $Hidden = $false,
        [string] $Phase = 'PowerCut',
        [single] $TimeLeft = 120,
        [int] $Safe = 0,
        [int[]] $TeammateIds = @(),
        [int[]] $TeammateZones = @(),
        [bool[]] $Searched = $null,
        [int] $Heard = -1,
        [single] $HeardAge = [single]::MaxValue,
        [bool] $EvidenceFound = $false,
        [int] $Carrier = -1
    )
    if ($null -eq $Searched) { $Searched = New-Object 'bool[]' $script:flat.ZoneCount }
    return [Ridehli.Core.LivingBotView]::new(
        $SurvivorId, $Zone, $X, $Z, $Hidden, [Ridehli.Core.NightPhase]$Phase, $TimeLeft, $Safe,
        $TeammateIds, $TeammateZones, $Searched, $Heard, $HeardAge, $EvidenceFound, $Carrier, $script:flat)
}

# ---------- Seats: a chair survives controller changes ----------
$seatFlat = [Ridehli.Core.Flat]::CreateDefault()
$seatSession = [Ridehli.Core.NightSession]::new($seatFlat, 101)
[void] $seatSession.AddSurvivor('asha')
[void] $seatSession.AddSurvivor('ravi')
Check ($seatSession.Seats.Count -eq 2) 'every survivor gets exactly one seat'

$seat = $seatSession.Seats.Find(0)
Check ($seat.SeatId -eq 0 -and $seat.SurvivorId -eq 0 -and $seat.Controller -eq 'Human' -and $seat.Connected) 'a new seat is human, connected and bound to its survivor'

[void] $seatSession.Seats.SetController(0, 'Bot')
$seat = $seatSession.Seats.Find(0)
Check ($seat.Controller -eq 'Bot' -and $seat.SurvivorId -eq 0 -and $seatSession.Seats.BotCount -eq 1) 'handing a seat to a bot keeps the survivor id'

$seatSession.StartRun()
$seatSession.Tick(20)
[void] $seatSession.MoveSurvivor(0, $hall, 0, 0, $false)
$seatSession.MoveEntity($hall, 0, 0)
[void] $seatSession.MakeNoise(0, 0.5)
Check ($seatSession.TryCatch(0, 0.5)) 'the seated survivor can be caught while a bot drives'

[void] $seatSession.Seats.SetController(0, 'Human')
Check (-not $seatSession.GetSurvivor(0).Alive -and $seatSession.Seats.Find(0).SurvivorId -eq 0) 'taking the seat back keeps the survivor dead and the same id'
Check ($seatSession.Seats.BotCount -eq 0) 'seat counts follow the controller switch'

[void] $seatSession.Seats.SetConnected(1, $false)
Check (-not $seatSession.Seats.Find(1).Connected -and $seatSession.Seats.Find(1).Controller -eq 'Human') 'a dropped player keeps the chair until the host hands it over'

$noSeat = $false
try { [void] $seatSession.Seats.SetController(9, 'Bot') } catch { $noSeat = $true }
Check $noSeat 'an unknown survivor has no seat to switch'

# ---------- Living bot policy: one decision, no answer ----------
$policy = [Ridehli.Core.LivingBotPolicy]::new()

$intent = $policy.Tick((New-View -Zone $living -Phase 'Briefing' -TimeLeft 12), 0.1)
Check ($intent.Kind -eq 'None') 'during the briefing the bot idles in the safe room'

$intent = $policy.Tick((New-View -Zone $hall -Phase 'Briefing' -TimeLeft 12), 0.1)
Check ($intent.Kind -eq 'ReturnToSafeRoom' -and $intent.Zone -eq $living) 'a bot caught in the hallway during the briefing walks home'

$intent = $policy.Tick((New-View -Zone $living), 0.1)
Check ($intent.Kind -eq 'MoveToZone' -and $intent.Zone -ne $living) 'the bot explores a room that is not the safe room'

$swept = New-Object 'bool[]' $script:flat.ZoneCount
$swept[$hall] = $true
$view = New-View -Zone $living -Searched $swept
$intent = $policy.Tick($view, 0.1)
Check ($intent.Kind -eq 'MoveToZone' -and $intent.Zone -ne $hall -and $intent.Zone -ne $living) 'the shared search log steers the bot away from a swept room'

$intent = $policy.Tick((New-View -Zone $kitchen -Heard $kitchen -HeardAge 2), 0.1)
Check ($intent.Kind -eq 'Hide' -and $intent.Zone -eq $kitchen -and $intent.SpotIndex -ge 0) 'a cue in the same room puts the bot in a hiding spot'

$intent = $policy.Tick((New-View -Zone $kitchen -Heard $hall -HeardAge 2), 0.1)
Check ($intent.Kind -eq 'Hide' -and $intent.Zone -eq $kitchen) 'a cue one wall away also sends the bot to cover'

$intent = $policy.Tick((New-View -Zone $kitchen -Heard $bath -HeardAge 2), 0.1)
Check (($intent.Kind -eq 'MoveToZone' -or $intent.Kind -eq 'MoveToPoint') -and $intent.Mode -eq 'Sneak') 'a distant fresh cue keeps the bot quiet without hiding it'

$intent = $policy.Tick((New-View -Zone $kitchen -Heard $bath -HeardAge 30), 0.1)
Check (($intent.Kind -eq 'MoveToZone' -or $intent.Kind -eq 'MoveToPoint') -and $intent.Mode -eq 'Walk') 'an old cue lets the bot walk normally again'

$intent = $policy.Tick((New-View -Zone $kitchen -Hidden $true -Heard $bath -HeardAge 30), 0.1)
Check ($intent.Kind -eq 'Unhide' -and $intent.Zone -eq $kitchen) 'a hidden bot comes back out once the cue has passed'

$intent = $policy.Tick((New-View -Zone $bed2 -TimeLeft 20), 0.1)
Check ($intent.Kind -eq 'ReturnToSafeRoom' -and $intent.Zone -eq $living) 'the bot regroups when the night is nearly over'

$intent = $policy.Tick((New-View -Zone $bed2 -EvidenceFound $true -Carrier 1), 0.1)
Check ($intent.Kind -eq 'ReturnToSafeRoom' -and $intent.Zone -eq $living) 'the team regroups once somebody carries the evidence'

$intent = $policy.Tick((New-View -Zone $living -EvidenceFound $true -Carrier 0), 0.1)
Check ($intent.Kind -eq 'None') 'the carrier waits in the safe room instead of wandering off'

$intent = $policy.Tick((New-View -Zone $bed1 -Phase 'PenaltyHunt' -TimeLeft 20), 0.1)
Check ($intent.Kind -eq 'Hide' -and $intent.Zone -eq $bed1) 'the penalty hunt hides the bot wherever it stands'

$intent = $policy.Tick((New-View -Zone $hall -Phase 'PenaltyHunt' -TimeLeft 20), 0.1)
Check ($intent.Kind -eq 'MoveToZone' -and $script:flat.HideSpotCount($intent.Zone) -gt 0) 'a bot in a room without cover sneaks to a room that has some'

$everyRoom = New-Object 'bool[]' $script:flat.ZoneCount
for ($z = 0; $z -lt $script:flat.ZoneCount; $z++) { $everyRoom[$z] = $true }
$intent = $policy.Tick((New-View -Zone $hall -Searched $everyRoom -TeammateIds @(1) -TeammateZones @($kitchen)), 0.1)
Check ($intent.Kind -eq 'FollowSurvivor' -and $intent.TargetSurvivorId -eq 1) 'with every room swept the bot sticks with a teammate'

$viewNames = @([Ridehli.Core.LivingBotView].GetFields() | ForEach-Object { $_.Name }) +
             @([Ridehli.Core.LivingBotView].GetProperties() | ForEach-Object { $_.Name })
$leaks = @($viewNames | Where-Object { $_ -match 'EvidenceZone|EvidenceItem|Riddle|Paheli|Correct' })
Check ($leaks.Count -eq 0) 'the living bot view has no field that names the answer or the item room'

$livingParams = @()
foreach ($m in [Ridehli.Core.LivingBotPolicy].GetMethods()) {
    foreach ($p in $m.GetParameters()) { $livingParams += $p.ParameterType.Name }
}
Check (-not ($livingParams -contains 'NightSession')) 'the living policy API cannot reach the session'

# ---------- Dead bot policy: the Dead Line, and only what a dead player sees ----------
$deadPolicy = [Ridehli.Core.DeadBotPolicy]::new(0, 5)
$relayZones = [int[]] @($kitchen, $bed1, $hall)
$allyKitchen = New-Object 'int[]' $script:flat.ZoneCount
$allyKitchen[$kitchen] = 1
$deadIds = [int[]] @(0, 1)

$view = [Ridehli.Core.DeadView]::new(1, 'PowerCut', 0, 5, 0, $false, -1, $relayZones, $allyKitchen, $deadIds)
$intent = $deadPolicy.Tick($view, $script:flat, 0.1)
Check ($intent.Kind -eq 'BroadcastRelay' -and -not $intent.Loud -and $intent.RelayIndex -eq 0) 'the first spare knock carries the clue softly into the relay room a teammate stands in'

$view = [Ridehli.Core.DeadView]::new(1, 'PowerCut', 0, 5, 1, $false, -1, $relayZones, $allyKitchen, $deadIds)
$intent = $deadPolicy.Tick($view, $script:flat, 0.1)
Check ($intent.Kind -eq 'None') 'a dead bot that does not hold the line stays silent'

$view = [Ridehli.Core.DeadView]::new(1, 'PowerCut', 3, 5, 0, $false, -1, $relayZones, $allyKitchen, $deadIds)
$intent = $deadPolicy.Tick($view, $script:flat, 0.1)
Check ($intent.Kind -eq 'None') 'the shared relay cooldown silences a dead bot that holds the line'

$view = [Ridehli.Core.DeadView]::new(1, 'PowerCut', 0, 5, 0, $true, $kitchen, $relayZones, $allyKitchen, $deadIds)
$intent = $deadPolicy.Tick($view, $script:flat, 0.1)
Check ($intent.Kind -eq 'BroadcastRelay' -and $intent.Loud -and $intent.RelayIndex -eq 1) 'an entity on top of a teammate draws a loud knock at the farthest relay'

$empty = New-Object 'int[]' $script:flat.ZoneCount
$view = [Ridehli.Core.DeadView]::new(1, 'PowerCut', 0, 5, 0, $false, $kitchen, $relayZones, $empty, $deadIds)
$intent = $deadPolicy.Tick($view, $script:flat, 0.1)
Check ($intent.Kind -eq 'None') 'with nobody left alive the dead bot does not knock'

$deadParams = @()
foreach ($m in [Ridehli.Core.DeadBotPolicy].GetMethods()) {
    foreach ($p in $m.GetParameters()) { $deadParams += $p.ParameterType.Name }
}
Check (($deadParams -contains 'DeadView') -and -not ($deadParams -contains 'NightSession')) 'the dead policy takes a DeadView, never the session'

# ---------- Integration: dwell finds evidence only by searching ----------
$searchFlat = [Ridehli.Core.Flat]::CreateDefault()
$searchSession = [Ridehli.Core.NightSession]::new($searchFlat, 202)
[void] $searchSession.AddSurvivor('asha')
[void] $searchSession.AddSurvivor('ravi')
[void] $searchSession.Seats.SetController(0, 'Bot')
$searchSession.StartRun()
$searchSession.Tick(20)
$searchSession.TickBots(0.1)
$first = @($searchSession.BotIntents.Drain() | Where-Object { $_.SurvivorId -eq 0 })[0]
Check ($first.Kind -eq 'MoveToZone' -and $first.Zone -ne $living) 'a bot starts the power cut by walking to an unsearched room'

$searchSession.SetEvidenceZone($first.Zone)
[void] $searchSession.MoveSurvivor(0, $first.Zone, 0, 0, $false)
$searchSession.TickBots(0.1)
Check (-not $searchSession.Evidence.Found) 'one frame in the item room does not find the item'

for ($i = 0; $i -lt 40 -and -not $searchSession.Evidence.Found; $i++) {
    $searchSession.Tick(0.1)
    $searchSession.TickBots(0.1)
    $searchSession.BotIntents.Drain() | Out-Null
}
Check ($searchSession.Evidence.Found -and $searchSession.Evidence.CarrierId -eq 0) 'a finished dwell in the item room picks the evidence up'

# The item's room must never change a decision: same seed, same walk, two hiding places.
function Get-BotTrace([int] $evidenceZone) {
    $traceFlat = [Ridehli.Core.Flat]::CreateDefault()
    $traceSession = [Ridehli.Core.NightSession]::new($traceFlat, 77)
    [void] $traceSession.AddSurvivor('asha')
    [void] $traceSession.AddSurvivor('ravi')
    [void] $traceSession.AddSurvivor('meera')
    [void] $traceSession.Seats.SetController(0, 'Bot')
    [void] $traceSession.Seats.SetController(1, 'Bot')
    $traceSession.StartRun()
    $traceSession.Tick(20)
    $traceSession.SetEvidenceZone($evidenceZone)
    $lines = New-Object System.Collections.Generic.List[string]
    for ($i = 0; $i -lt 20; $i++) {
        $traceSession.Tick(0.1)
        $traceSession.TickBots(0.1)
        foreach ($e in $traceSession.Events.Drain()) { $lines.Add($e.ToString()) }
        foreach ($intent in $traceSession.BotIntents.Drain()) {
            $lines.Add($intent.ToString())
            if ($intent.Kind -ne 'BroadcastRelay') {
                $hiddenSpot = $intent.Kind -eq 'Hide'
                [void] $traceSession.MoveSurvivor($intent.SurvivorId, $intent.Zone, 0, 0, $hiddenSpot)
            }
        }
    }
    return ($lines -join "`n") + "|found=" + $traceSession.Evidence.Found
}

$traceKitchen = Get-BotTrace $kitchen
$traceBalcony = Get-BotTrace $balcony
Check ($traceKitchen.Length -gt 0 -and $traceKitchen -ceq $traceBalcony) 'the item room never changes what the bots decide'
Check ($traceKitchen -match '\|found=False$') 'no search completed inside the short comparison window'

# ---------- Integration: dead bots on the Dead Line ----------
function New-DeadSetup([int] $sacrificeZone, [single] $loudness) {
    $deadFlat = [Ridehli.Core.Flat]::CreateDefault()
    $deadSession = [Ridehli.Core.NightSession]::new($deadFlat, 331)
    [void] $deadSession.AddSurvivor('asha')
    [void] $deadSession.AddSurvivor('ravi')
    [void] $deadSession.AddSurvivor('meera')
    $deadSession.StartRun()
    $deadSession.Tick(20)
    [void] $deadSession.MoveSurvivor(2, $kitchen, 0, 0, $false)
    [void] $deadSession.MoveSurvivor(0, $sacrificeZone, 0, 0, $false)
    [void] $deadSession.MoveSurvivor(1, $sacrificeZone, 0, 0, $false)
    $deadSession.MoveEntity($sacrificeZone, 0, 0)
    [void] $deadSession.MakeNoise(0, $loudness)
    [void] $deadSession.TryCatch(0, 0.5)
    [void] $deadSession.TryCatch(1, 0.5)
    [void] $deadSession.Seats.SetController(0, 'Bot')
    [void] $deadSession.Seats.SetController(1, 'Bot')
    $deadSession.BotIntents.Drain() | Out-Null
    return $deadSession
}

$deadSession = New-DeadSetup $balcony 0.5
Check ($deadSession.AliveCount -eq 1 -and $deadSession.GetSurvivor(2).Zone -eq $kitchen) 'the sacrifice is dead and the last teammate stands in the kitchen'
Check ($deadSession.Relays.ActiveDeadPlayer -eq 0) 'the first dead survivor holds the line'

$deadSession.TickBots(0.1)
$knocks = @($deadSession.BotIntents.Drain() | Where-Object { $_.Kind -eq 'BroadcastRelay' })
Check ($knocks.Count -eq 1 -and $knocks[0].SurvivorId -eq 0 -and -not $knocks[0].Loud) 'the dead bot makes the soft clue knock first'
Check ($deadSession.Relays.ClueUsed) 'the knock spends the one clue of the night'
Check ($deadSession.Relays.ActiveDeadPlayer -eq 1) 'control rotates to the other dead survivor after the knock'

$deadSession.Tick(1)
$deadSession.TickBots(1)
Check (@($deadSession.BotIntents.Drain() | Where-Object { $_.Kind -eq 'BroadcastRelay' }).Count -eq 0) 'the shared cooldown keeps the dead bots quiet'

$lureSession = New-DeadSetup $hall 0.5
$lureSession.TickBots(0.1)
$lure = @($lureSession.BotIntents.Drain() | Where-Object { $_.Kind -eq 'BroadcastRelay' })
Check ($lure.Count -eq 1 -and -not $lure[0].Loud -and $lure[0].RelayIndex -eq 0) 'the clue is spent on the first knock even with the entity next door'

$secondKnock = $null
$secondKnockTick = -1
for ($i = 0; $i -lt 16; $i++) {
    $lureSession.Tick(1)
    $lureSession.TickBots(1)
    $now = @($lureSession.BotIntents.Drain() | Where-Object { $_.Kind -eq 'BroadcastRelay' })
    if ($now.Count -gt 0) {
        $secondKnock = $now[0]
        $secondKnockTick = $i + 1
        break
    }
}
Check ($null -ne $secondKnock -and $secondKnockTick -ge 15) 'the next knock waits out the fifteen second cooldown'
Check ($secondKnock.Loud -and $secondKnock.RelayIndex -eq 1) 'the second knock is the loud lure at the farthest relay'

# ---------- Determinism ----------
function Get-DeadTrace([int] $seed) {
    $traceFlat = [Ridehli.Core.Flat]::CreateDefault()
    $traceSession = [Ridehli.Core.NightSession]::new($traceFlat, $seed)
    [void] $traceSession.AddSurvivor('asha')
    [void] $traceSession.AddSurvivor('ravi')
    [void] $traceSession.AddSurvivor('meera')
    $traceSession.StartRun()
    $traceSession.Tick(20)
    [void] $traceSession.MoveSurvivor(2, $kitchen, 0, 0, $false)
    [void] $traceSession.MoveSurvivor(0, $hall, 0, 0, $false)
    [void] $traceSession.MoveSurvivor(1, $hall, 0, 0, $false)
    $traceSession.MoveEntity($hall, 0, 0)
    [void] $traceSession.MakeNoise(0, 0.5)
    [void] $traceSession.TryCatch(0, 0.5)
    [void] $traceSession.TryCatch(1, 0.5)
    [void] $traceSession.Seats.SetController(0, 'Bot')
    [void] $traceSession.Seats.SetController(1, 'Bot')
    $lines = New-Object System.Collections.Generic.List[string]
    for ($i = 0; $i -lt 240; $i++) {
        $traceSession.Tick(0.1)
        $traceSession.TickBots(0.1)
        foreach ($intent in $traceSession.BotIntents.Drain()) { $lines.Add($intent.ToString()) }
        foreach ($e in $traceSession.Events.Drain()) { $lines.Add($e.ToString()) }
    }
    return ($lines -join "`n")
}

$deadFirst = Get-DeadTrace 55
$deadSecond = Get-DeadTrace 55
Check ($deadFirst.Length -gt 0 -and $deadFirst -ceq $deadSecond) 'the same seed reproduces the same bot trace'

"$script:checks bot core checks passed."
