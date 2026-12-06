# RIDEHLI - staged audio: sources, licences and edits

Staged set for the flat at night. 46 mono OGG Vorbis files, 44100 Hz, 0.99 MB total (148.0 s of audio). Nothing here is imported into `Assets/` yet - it is a staging shelf for the audio lead to review, trim and wire up.

## Licence rule applied

* Every recorded file is **CC0 1.0 (public domain)**. Each freesound item page was fetched and checked for `creativecommons.org/publicdomain/zero/` before the preview was downloaded; the search was also pre-filtered to CC0. No CC-BY-NC, no 'personal use only', no sampling-plus, no BBC Sound Effects.

* Everything marked **generated** was synthesised here with numpy (`_tools/build.py`) and is owned by this project: no third-party rights, no attribution owed.

* freesound previews are used, not the original uploads: they are the same recording at a lower bitrate, and they carry the same licence. They are 48 kHz mono/stereo previews, downmixed to mono here.

* No attribution is legally required for CC0. Credits are still listed below and should be kept in the project as provenance if a credits screen is added.

## Files

| File | What it is | Source (author / title / link) | Licence | Edits |
|---|---|---|---|---|
| `Appliances/cooker_venting.ogg` | Harsh steam shriek + venting as the cooker weight lifts (1.62s) | Jibanshil - Pressure cooker whistle .m4a ([freesound.org/s/536520](https://freesound.org/s/536520/)) | CC0 1.0 | 1.30-3.25s slice; trimmed; 400Hz-13kHz |
| `Appliances/cooker_whistle_1.ogg` | Pressure cooker whistle, variant 1 (rising whistle, ~3.05kHz) (2.80s) | wlabarron - Whistling gas kettle coming to the boil ([freesound.org/s/507937](https://freesound.org/s/507937/)) | CC0 1.0 | 22.6-25.4s slice; trimmed; 500Hz-12kHz; 4ms in / 250ms out |
| `Appliances/cooker_whistle_2.ogg` | Pressure cooker whistle, variant 2 (peak whistle, ~3.15kHz -> 2.9kHz) (4.80s) | wlabarron - Whistling gas kettle coming to the boil ([freesound.org/s/507937](https://freesound.org/s/507937/)) | CC0 1.0 | 26.6-31.4s slice; trimmed; 500Hz-12kHz; 4ms in / 250ms out |
| `Appliances/cooker_whistle_3.ogg` | Pressure cooker whistle, variant 3 (falling whistle as the weight lifts, 2.9kHz -> 2.2kHz) (4.20s) | wlabarron - Whistling gas kettle coming to the boil ([freesound.org/s/507937](https://freesound.org/s/507937/)) | CC0 1.0 | 30.4-34.6s slice; trimmed; 500Hz-12kHz; 4ms in / 250ms out |
| `Appliances/fan_hum_loop.ogg` | Ceiling fan hum with slight blade wobble (seamless loop) (8.00s) | kyles - ceiling fan high speed smooth.flac ([freesound.org/s/455671](https://freesound.org/s/455671/)) | CC0 1.0 | 6.0-14.6s; 45Hz-9kHz band; 8.0s seamless crossfade loop; periodic amplitude wobble (0.625Hz +-0.5dB, 1.875Hz +-0.2dB) locked to loop length |
| `Appliances/fan_spin_down.ogg` | Ceiling fan spinning down to a stop after a power cut (4.40s) | kyles - ceiling fan high speed smooth.flac ([freesound.org/s/455671](https://freesound.org/s/455671/)) | CC0 1.0 | variable-rate read-through (1.0x -> 0.13x exponential) + matching amplitude decay, 4.4s, 40Hz-8kHz |
| `Appliances/inverter_beep_on_battery.ogg` | Inverter/UPS changeover beep pattern (3 quick beeps, pause, 2 beeps) (3.00s) | generated for this project | project-owned | fully generated: 1.95-2.05kHz band-passed square/sine mix, 170ms beeps |
| `Appliances/inverter_hum_loop.ogg` | Soft electrical hum of an inverter running on battery (loop) (4.80s) | chungus43A - 50Hz  electrical mains hum ([freesound.org/s/733736](https://freesound.org/s/733736/)) | CC0 1.0 | 0.2-5.4s; 35Hz-3.5kHz; 4.8s seamless crossfade loop |
| `Appliances/steam_hiss.ogg` | Steam hiss (one-shot; tail-crossfades into a loop) (5.22s) | craigsmith - G39-24-Steam Hiss.wav ([freesound.org/s/438641](https://freesound.org/s/438641/)) | CC0 1.0 | 3.0-8.8s; trimmed; 500Hz-14kHz |
| `Appliances/water_pump_loop.ogg` | Water pump / motor running (loop) (6.00s) | kyles - motor water pump steady.flac ([freesound.org/s/637715](https://freesound.org/s/637715/)) | CC0 1.0 | 3.0-9.6s; 40Hz-7kHz; 6.0s seamless crossfade loop |
| `Power/powercut_relay_click.ogg` | Relay click + thunk as the mains fails (0.55s) | bassmosphere - Relay and loud click ([freesound.org/s/384701](https://freesound.org/s/384701/)) | CC0 1.0 | trimmed; 2ms in / 120ms out |
| `Power/powercut_starter_ping.ogg` | Tube light starter / choke ping-tick (0.55s) | generated for this project | project-owned | fully generated: damped partials 2750/4130/1210Hz + noise click + 100Hz thump |
| `Power/powercut_tube_buzz_loop.ogg` | Fluorescent/tube light buzz bed (loop) (4.00s) | Nox_Sound - Foley_Mechanism_Light_Buzz_Short_Loop_Mono_DR05.wav ([freesound.org/s/553075](https://freesound.org/s/553075/)) | CC0 1.0 | 4.0s seamless crossfade loop; 60Hz-9kHz |
| `Power/powercut_tube_flicker.ogg` | Tube light stuttering back on (flicker + buzz) (3.19s) | Qvantor - Fluorescent Light Flicker On ([freesound.org/s/881763](https://freesound.org/s/881763/)) | CC0 1.0 | trimmed |
| `Footsteps/footstep_run_1.ogg` | Fast running step on tile, variant 1 (0.25s) | SpliceSound - Footsteps, Tile, Male Tennis Shoes, Fast Pace.wav ([freesound.org/s/170501](https://freesound.org/s/170501/)) | CC0 1.0 | onset-sliced 0.245s; 65Hz-9kHz; 2ms in / 50ms out |
| `Footsteps/footstep_run_2.ogg` | Fast running step on tile, variant 2 (0.25s) | SpliceSound - Footsteps, Tile, Male Tennis Shoes, Fast Pace.wav ([freesound.org/s/170501](https://freesound.org/s/170501/)) | CC0 1.0 | onset-sliced 0.245s; 65Hz-9kHz; 2ms in / 50ms out |
| `Footsteps/footstep_run_3.ogg` | Fast running step on tile, variant 3 (0.24s) | SpliceSound - Footsteps, Tile, Male Tennis Shoes, Fast Pace.wav ([freesound.org/s/170501](https://freesound.org/s/170501/)) | CC0 1.0 | onset-sliced 0.245s; 65Hz-9kHz; 2ms in / 50ms out |
| `Footsteps/footstep_run_4.ogg` | Fast running step on tile, variant 4 (0.25s) | SpliceSound - Footsteps, Tile, Male Tennis Shoes, Fast Pace.wav ([freesound.org/s/170501](https://freesound.org/s/170501/)) | CC0 1.0 | onset-sliced 0.245s; 65Hz-9kHz; 2ms in / 50ms out |
| `Footsteps/footstep_run_5.ogg` | Fast running step on tile, variant 5 (0.25s) | SpliceSound - Footsteps, Tile, Male Tennis Shoes, Fast Pace.wav ([freesound.org/s/170501](https://freesound.org/s/170501/)) | CC0 1.0 | onset-sliced 0.245s; 65Hz-9kHz; 2ms in / 50ms out |
| `Footsteps/footstep_run_6.ogg` | Fast running step on tile, variant 6 (0.25s) | SpliceSound - Footsteps, Tile, Male Tennis Shoes, Fast Pace.wav ([freesound.org/s/170501](https://freesound.org/s/170501/)) | CC0 1.0 | onset-sliced 0.245s; 65Hz-9kHz; 2ms in / 50ms out |
| `Footsteps/footstep_sneak_1.ogg` | Barefoot sneaking step on tile, variant 1 (0.20s) | SpliceSound - 01-14 Footsteps, Tile, Male Barefoot, Scuffs.wav ([freesound.org/s/197404](https://freesound.org/s/197404/)) | CC0 1.0 | onset-centred slice; 90Hz-3.8kHz (duller than walking); tail cut to 200ms; mastered 2dB under the walk set (and for the engine: this is the quiet set) |
| `Footsteps/footstep_sneak_2.ogg` | Barefoot sneaking step on tile, variant 2 (0.20s) | SpliceSound - 01-14 Footsteps, Tile, Male Barefoot, Scuffs.wav ([freesound.org/s/197404](https://freesound.org/s/197404/)) | CC0 1.0 | onset-centred slice; 90Hz-3.8kHz (duller than walking); tail cut to 200ms; mastered 2dB under the walk set (and for the engine: this is the quiet set) |
| `Footsteps/footstep_sneak_3.ogg` | Barefoot sneaking step on tile, variant 3 (0.20s) | SpliceSound - 01-14 Footsteps, Tile, Male Barefoot, Scuffs.wav ([freesound.org/s/197404](https://freesound.org/s/197404/)) | CC0 1.0 | onset-centred slice; 90Hz-3.8kHz (duller than walking); tail cut to 200ms; mastered 2dB under the walk set (and for the engine: this is the quiet set) |
| `Footsteps/footstep_sneak_4.ogg` | Barefoot sneaking step on tile, variant 4 (0.20s) | SpliceSound - 01-14 Footsteps, Tile, Male Barefoot, Scuffs.wav ([freesound.org/s/197404](https://freesound.org/s/197404/)) | CC0 1.0 | onset-centred slice; 90Hz-3.8kHz (duller than walking); tail cut to 200ms; mastered 2dB under the walk set (and for the engine: this is the quiet set) |
| `Footsteps/footstep_sneak_5.ogg` | Barefoot sneaking step on tile, variant 5 (0.20s) | SpliceSound - 01-14 Footsteps, Tile, Male Barefoot, Scuffs.wav ([freesound.org/s/197404](https://freesound.org/s/197404/)) | CC0 1.0 | onset-centred slice; 90Hz-3.8kHz (duller than walking); tail cut to 200ms; mastered 2dB under the walk set (and for the engine: this is the quiet set) |
| `Footsteps/footstep_walk_1.ogg` | Chappal/slipper walking step on tile, variant 1 (0.31s) | SpliceSound - 01-20 Footsteps, Tile, Slippers, Slow Pace.wav ([freesound.org/s/260120](https://freesound.org/s/260120/)) | CC0 1.0 | onset-sliced 0.31s; 70Hz-8kHz; 2ms in / 50ms out |
| `Footsteps/footstep_walk_2.ogg` | Chappal/slipper walking step on tile, variant 2 (0.31s) | SpliceSound - 01-20 Footsteps, Tile, Slippers, Slow Pace.wav ([freesound.org/s/260120](https://freesound.org/s/260120/)) | CC0 1.0 | onset-sliced 0.31s; 70Hz-8kHz; 2ms in / 50ms out |
| `Footsteps/footstep_walk_3.ogg` | Chappal/slipper walking step on tile, variant 3 (0.31s) | SpliceSound - 01-20 Footsteps, Tile, Slippers, Slow Pace.wav ([freesound.org/s/260120](https://freesound.org/s/260120/)) | CC0 1.0 | onset-sliced 0.31s; 70Hz-8kHz; 2ms in / 50ms out |
| `Footsteps/footstep_walk_4.ogg` | Chappal/slipper walking step on tile, variant 4 (0.31s) | SpliceSound - 01-20 Footsteps, Tile, Slippers, Slow Pace.wav ([freesound.org/s/260120](https://freesound.org/s/260120/)) | CC0 1.0 | onset-sliced 0.31s; 70Hz-8kHz; 2ms in / 50ms out |
| `Footsteps/footstep_walk_5.ogg` | Chappal/slipper walking step on tile, variant 5 (0.31s) | SpliceSound - 01-20 Footsteps, Tile, Slippers, Slow Pace.wav ([freesound.org/s/260120](https://freesound.org/s/260120/)) | CC0 1.0 | onset-sliced 0.31s; 70Hz-8kHz; 2ms in / 50ms out |
| `Ambience/amb_crickets_loop.ogg` | Crickets at night (loop) (9.00s) | MrFossy - Outdoors_Night_CricketsLoop.wav ([freesound.org/s/521843](https://freesound.org/s/521843/)) | CC0 1.0 | 0.2-9.7s; 300Hz-14kHz; 9.0s seamless crossfade loop |
| `Ambience/amb_dogs_distant_loop.ogg` | Neighbourhood dogs barking far away at night (loop) (12.50s) | IENBA - Distant Dogs ([freesound.org/s/820267](https://freesound.org/s/820267/)) | CC0 1.0 | 2.3-15.2s; 12.5s seamless crossfade loop |
| `Ambience/amb_traffic_night_loop.ogg` | Distant night traffic + horns of an Indian city (loop) (16.00s) | SoundEnsemble - -20 SE 4ch DELHI ATMO busy city at night from far distance, horns.wav ([freesound.org/s/509932](https://freesound.org/s/509932/)) | CC0 1.0 | 14.0-30.4s; 40Hz-9.5kHz; 16.0s seamless crossfade loop |
| `Ambience/neighbour_tv_through_wall_loop.ogg` | Neighbour's TV muffled through a wall: indistinct speech/music + bass (loop) (12.00s) | Artem_Zaitsev - Background room tone with muffled music and bass ([freesound.org/s/761486](https://freesound.org/s/761486/)) | CC0 1.0 | 9.0-22.0s; heavy 95Hz-650Hz wall low-pass; 12.0s seamless crossfade loop. Speech is unintelligible at this bandwidth |
| `Entity/entity_breath.ogg` | Slow heavy breathing of the entity (one breath) (5.41s) | MoltenMustafa - supernatural breath ([freesound.org/s/327765](https://freesound.org/s/327765/)) | CC0 1.0 | 6.0-10.6s; 60Hz-6kHz; slowed to 0.85x (pitch and time) for a heavier, unnatural breath |
| `Entity/entity_drone_loop.ogg` | Low dread drone (seamless loop) (10.00s) | generated for this project | project-owned | fully generated: 38.9/39.6/58.3/77.8/116.6Hz sines with beating, brown-noise bed 120Hz-1.4kHz, 0.2Hz swell, faint 1244Hz shimmer; loop-safe modulation |
| `Entity/entity_sting.ogg` | Sudden catch stinger (entity sees you / grabs you) (3.40s) | generated for this project | project-owned | fully generated: 9 detuned saw cluster 70-134Hz with upward bend, 0.9-11kHz noise burst, 55Hz sub thump, exponential tail |
| `Entity/entity_wet_creak.ogg` | Wet click + soft creak (entity movement / stinger layer) (1.60s) | generated for this project | project-owned | fully generated: 3 resonant noise clicks + falling 180-90Hz squelch + 150-95Hz 7.3Hz-modulated creak |
| `Entity/heartbeat_loop.ogg` | Heartbeat, 80bpm (seamless loop) (7.50s) | loudernoises - heartbeat-80bpm-limited.wav ([freesound.org/s/332819](https://freesound.org/s/332819/)) | CC0 1.0 | 0.22-7.84s (exactly 10 beats at 80bpm); 25Hz-3.5kHz; 7.5s seamless 60ms crossfade loop |
| `Props/prop_almirah_door.ogg` | Wooden almirah (wardrobe) door opening - dry friction creak (5.39s) | perspektywa_tn - old_wardrobe_open_dry ([freesound.org/s/844103](https://freesound.org/s/844103/)) | CC0 1.0 | 0-5.4s; trimmed; 55Hz-8kHz |
| `Props/prop_door_creak.ogg` | Wooden door creaking open (4.49s) | Brighella - door_creak_1.wav ([freesound.org/s/196151](https://freesound.org/s/196151/)) | CC0 1.0 | 0-4.6s; trimmed; 120Hz-7.5kHz |
| `Props/prop_light_switch.ogg` | Wall light switch click (on/off) (0.23s) | handygaber - Light Switch Click ([freesound.org/s/499771](https://freesound.org/s/499771/)) | CC0 1.0 | single click sliced at t=0.636s (208ms file); 1ms in / 60ms out |
| `Props/prop_pot_clang.ogg` | Large steel pot / lid clang (0.72s) | qubodup - Huge Stainless Steel Cooking Pot Open Close ([freesound.org/s/859338](https://freesound.org/s/859338/)) | CC0 1.0 | 8.15-9.75s; 90Hz-12kHz |
| `Props/prop_torch_click.ogg` | Flashlight/torch button click (0.28s) | BenjaminNelan - Torch Click 2 ([freesound.org/s/410360](https://freesound.org/s/410360/)) | CC0 1.0 | trimmed |
| `Props/prop_tumbler_drop.ogg` | Steel tumbler dropped on the floor (impact + rolling hits) (1.65s) | AlecCorday - Metal Cup Drop ([freesound.org/s/181115](https://freesound.org/s/181115/)) | CC0 1.0 | trimmed |
| `Props/prop_utensil_rattle.ogg` | Steel utensils/plate rattling (3 hits) (0.70s) | EntoClash - Stainless steel clatter.wav ([freesound.org/s/569286](https://freesound.org/s/569286/)) | CC0 1.0 | trimmed |

## Contents by category

**Appliances / household machines** (10 files, 341 KB)

* `cooker_venting.ogg` - Harsh steam shriek + venting as the cooker weight lifts
* `cooker_whistle_1.ogg` - Pressure cooker whistle, variant 1 (rising whistle, ~3.05kHz)
* `cooker_whistle_2.ogg` - Pressure cooker whistle, variant 2 (peak whistle, ~3.15kHz -> 2.9kHz)
* `cooker_whistle_3.ogg` - Pressure cooker whistle, variant 3 (falling whistle as the weight lifts, 2.9kHz -> 2.2kHz)
* `fan_hum_loop.ogg` - Ceiling fan hum with slight blade wobble (seamless loop)
* `fan_spin_down.ogg` - Ceiling fan spinning down to a stop after a power cut
* `inverter_beep_on_battery.ogg` - Inverter/UPS changeover beep pattern (3 quick beeps, pause, 2 beeps)
* `inverter_hum_loop.ogg` - Soft electrical hum of an inverter running on battery (loop)
* `steam_hiss.ogg` - Steam hiss (one-shot; tail-crossfades into a loop)
* `water_pump_loop.ogg` - Water pump / motor running (loop)

**Power cut and lighting** (4 files, 74 KB)

* `powercut_relay_click.ogg` - Relay click + thunk as the mains fails
* `powercut_starter_ping.ogg` - Tube light starter / choke ping-tick
* `powercut_tube_buzz_loop.ogg` - Fluorescent/tube light buzz bed (loop)
* `powercut_tube_flicker.ogg` - Tube light stuttering back on (flicker + buzz)

**Footsteps on tile** (16 files, 85 KB)

* `footstep_run_1.ogg` - Fast running step on tile, variant 1
* `footstep_run_2.ogg` - Fast running step on tile, variant 2
* `footstep_run_3.ogg` - Fast running step on tile, variant 3
* `footstep_run_4.ogg` - Fast running step on tile, variant 4
* `footstep_run_5.ogg` - Fast running step on tile, variant 5
* `footstep_run_6.ogg` - Fast running step on tile, variant 6
* `footstep_sneak_1.ogg` - Barefoot sneaking step on tile, variant 1
* `footstep_sneak_2.ogg` - Barefoot sneaking step on tile, variant 2
* `footstep_sneak_3.ogg` - Barefoot sneaking step on tile, variant 3
* `footstep_sneak_4.ogg` - Barefoot sneaking step on tile, variant 4
* `footstep_sneak_5.ogg` - Barefoot sneaking step on tile, variant 5
* `footstep_walk_1.ogg` - Chappal/slipper walking step on tile, variant 1
* `footstep_walk_2.ogg` - Chappal/slipper walking step on tile, variant 2
* `footstep_walk_3.ogg` - Chappal/slipper walking step on tile, variant 3
* `footstep_walk_4.ogg` - Chappal/slipper walking step on tile, variant 4
* `footstep_walk_5.ogg` - Chappal/slipper walking step on tile, variant 5

**Indoor / night ambience** (4 files, 268 KB)

* `amb_crickets_loop.ogg` - Crickets at night (loop)
* `amb_dogs_distant_loop.ogg` - Neighbourhood dogs barking far away at night (loop)
* `amb_traffic_night_loop.ogg` - Distant night traffic + horns of an Indian city (loop)
* `neighbour_tv_through_wall_loop.ogg` - Neighbour's TV muffled through a wall: indistinct speech/music + bass (loop)

**The entity and player body** (5 files, 118 KB)

* `entity_breath.ogg` - Slow heavy breathing of the entity (one breath)
* `entity_drone_loop.ogg` - Low dread drone (seamless loop)
* `entity_sting.ogg` - Sudden catch stinger (entity sees you / grabs you)
* `entity_wet_creak.ogg` - Wet click + soft creak (entity movement / stinger layer)
* `heartbeat_loop.ogg` - Heartbeat, 80bpm (seamless loop)

**Props, doors and switches** (7 files, 126 KB)

* `prop_almirah_door.ogg` - Wooden almirah (wardrobe) door opening - dry friction creak
* `prop_door_creak.ogg` - Wooden door creaking open
* `prop_light_switch.ogg` - Wall light switch click (on/off)
* `prop_pot_clang.ogg` - Large steel pot / lid clang
* `prop_torch_click.ogg` - Flashlight/torch button click
* `prop_tumbler_drop.ogg` - Steel tumbler dropped on the floor (impact + rolling hits)
* `prop_utensil_rattle.ogg` - Steel utensils/plate rattling (3 hits)

## Loops

These are seamless: the material just past the cut is cross-faded into the head, and every amplitude modulation is locked to an integer multiple of the loop length, so Unity's AudioSource.loop will not tick.

* `Appliances/fan_hum_loop.ogg` - 8.00s
* `Appliances/inverter_hum_loop.ogg` - 4.80s
* `Appliances/water_pump_loop.ogg` - 6.00s
* `Power/powercut_tube_buzz_loop.ogg` - 4.00s
* `Ambience/amb_crickets_loop.ogg` - 9.00s
* `Ambience/amb_dogs_distant_loop.ogg` - 12.50s
* `Ambience/amb_traffic_night_loop.ogg` - 16.00s
* `Ambience/neighbour_tv_through_wall_loop.ogg` - 12.00s
* `Entity/entity_drone_loop.ogg` - 10.00s
* `Entity/heartbeat_loop.ogg` - 7.50s

## Levels

One-shots are peak-normalised with a limiter so nothing clips after Vorbis decode; loops are RMS-normalised to sit under dialogue. Feet: run rms -24, walk rms -26, sneak rms -28 (i.e. the sneak set is intrinsically quieter, not just turned down at runtime). Ambience beds sit at rms -28 to -32 so they can be one-shotted loud.

## Import notes (Unity)

* OGG Vorbis is decoded natively by Unity on Android; import unchanged.

* Short one-shots (<1s): Load Type = Decompress On Load, Force To Mono = on, Compression = Vorbis 70.

* Loops and the long beds: Load Type = Compressed In Memory, Vorbis quality ~60.

* Footstep/sneak/walk/run sets are consistent in level, so a single AudioSource volume works across all variants; randomise with a round-robin, never the same variant twice in a row (it reads as robotic).

## Gaps and caveats

* The cooker whistle is a **stovetop kettle** whistle (freesound 507937) - the only near-pure, high-tonality whistle available under CC0. It is a gas-jet whistle like a cooker's, at 2.2-3.2 kHz, and it rises in pitch as pressure builds, which is the behaviour needed. If the exact Indian cooker timbre matters, a real recording has to be made; no CC0 recording of an Indian pressure cooker whistle existed.

* The run footsteps are rubber-soled shoes on tile (freesound 170501), not bare feet: there is no CC0 barefoot-tile *running* set. They are band-limited and short, and read fine at game speed.

* `neighbour_tv_through_wall_loop` is a real room-tone recording with muffled music and bass (CC0). It is low-passed to 650 Hz, so speech is unintelligible - it cannot carry a copyrighted line even by accident.

* Not done here: no loudness pass in Unity's mixer, no reverb send, no distance attenuation curves, no 3D one-shots. Those are engine-side and need the real scene.

* Nothing has been listened to by a human. Each file was verified analytically (decodes cleanly, mono 44.1 kHz, no NaN/clipping, trimmed silence, loop-seam discontinuity measured, spectral centroid and dominant frequency checked against the intended character). A listening pass is the first thing to do before import.

## Reproducing

```
python _tools/fetch_all.py   # re-downloads the CC0 previews listed in _source_index.json into _raw/
python _tools/build.py       # regenerates every file above from _raw/
python _tools/qa.py          # level / trim / loop-seam checks
python _tools/gen_sources.py # rewrites this file
```

`_raw/` (the 25 downloaded previews) is deliberately not kept: it is 11 MB of intermediate material and `fetch_all.py` rebuilds it from `_source_index.json`, which records id, author, title, licence and page URL for every recording used.
