"""Build the staged RIDEHLI audio set from CC0 recordings + own synthesis.

Run from AssetStaging/Audio:   python _tools/build.py
Writes subfolders of staged .ogg files plus _tools/_manifest.json.
"""
import json, os, sys
import numpy as np
import soundfile as sf

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
BASE = os.path.dirname(HERE)
RAW = os.path.join(BASE, "_raw")
from dsp import (to_mono, fft_resample, filt, fade, trim, normalize_peak,
                 normalize_rms, make_loop, onsets, limiter, noise)

SR = 44100
MANIFEST = []
_cache = {}


def load(sid):
    if sid in _cache:
        return _cache[sid]
    x, sr = sf.read(os.path.join(RAW, sid + ".ogg"), dtype="float64", always_2d=True)
    x = to_mono(x)
    if sr != SR:
        x = fft_resample(x, sr, SR)
    _cache[sid] = x
    return x


def emit(sub, name, x, what, sources, edits, generated=False, peak=None, rms=None, cap=None):
    if peak is not None:
        x = normalize_peak(x, peak)
    else:
        x = normalize_rms(x, rms)
    x = limiter(x, cap if cap is not None else -0.8)
    d = os.path.join(BASE, sub)
    os.makedirs(d, exist_ok=True)
    p = os.path.join(d, name + ".ogg")
    data = np.clip(x, -1, 1).astype(np.float32)
    # libsndfile 1.2.2 overflows the stack writing >~500k samples of Vorbis in
    # one call, so feed it in small blocks.
    with sf.SoundFile(p, "w", SR, 1, format="OGG", subtype="VORBIS") as fh:
        for i in range(0, len(data), 4096):
            fh.write(data[i:i + 4096])
    MANIFEST.append({"file": sub + "/" + name + ".ogg", "what": what,
                     "sources": sources, "edits": edits, "generated": generated,
                     "dur": round(len(x) / SR, 2), "sr": SR,
                     "bytes": os.path.getsize(p)})
    print("%-44s %5.2fs %6.1f KB" % (sub + "/" + name, len(x) / SR,
                                     os.path.getsize(p) / 1024))


def seg(x, a, b):
    return x[int(a * SR):int(b * SR)].copy()


# ============================================================== 1. CEILING FAN
fan = load("455671")
x = seg(fan, 6.0, 6.0 + 8.6)
x = filt(x, SR, lo=45, hi=9000)
x = make_loop(x, SR, 8.0, 0.3)
t = np.arange(len(x)) / SR
L = len(x) / SR
wob = 1.0 + 0.055 * np.sin(2 * np.pi * (5 / L) * t) + 0.025 * np.sin(2 * np.pi * (15 / L) * t + 1.1)
emit("Appliances", "fan_hum_loop", x * wob,
     "Ceiling fan hum with slight blade wobble (seamless loop)",
     ["455671"],
     "6.0-14.6s; 45Hz-9kHz band; 8.0s seamless crossfade loop; periodic amplitude "
     "wobble (0.625Hz +-0.5dB, 1.875Hz +-0.2dB) locked to loop length", rms=-24)

src = seg(fan, 10.0, 30.0)
n = int(4.4 * SR)
rate = 0.13 + 0.87 * np.exp(-np.arange(n) / (1.25 * SR))
pos = np.cumsum(rate) % (len(src) - 2)
y = np.interp(pos, np.arange(len(src)), src)
y *= 0.10 + 0.90 * np.exp(-np.arange(n) / (1.6 * SR))
y *= 1 + 0.03 * np.sin(2 * np.pi * 3.1 * np.arange(n) / SR)
emit("Appliances", "fan_spin_down", fade(filt(y, SR, lo=40, hi=8000), SR, 0.01, 0.25),
     "Ceiling fan spinning down to a stop after a power cut",
     ["455671"], "variable-rate read-through (1.0x -> 0.13x exponential) + matching "
     "amplitude decay, 4.4s, 40Hz-8kHz", peak=-2)

# ========================================================== 2. PRESSURE COOKER
kt = load("507937")                       # wlabarron: whistling gas kettle coming to the boil
for i, (a, b, note) in enumerate([
        (22.6, 25.4, "rising whistle, ~3.05kHz"),
        (26.6, 31.4, "peak whistle, ~3.15kHz -> 2.9kHz"),
        (30.4, 34.6, "falling whistle as the weight lifts, 2.9kHz -> 2.2kHz")], start=1):
    y = trim(seg(kt, a, b), SR, -45, 0.015)
    y = filt(y, SR, lo=500, hi=12000)
    y = fade(y, SR, 0.004, 0.25)
    emit("Appliances", "cooker_whistle_%d" % i, y,
         "Pressure cooker whistle, variant %d (%s)" % (i, note),
         ["507937"], "%.1f-%.1fs slice; trimmed; 500Hz-12kHz; 4ms in / 250ms out" % (a, b),
         peak=-2)

cv = load("536520")                       # Jibanshil: real Indian pressure cooker
y = trim(seg(cv, 1.30, 3.25), SR, -42, 0.02)
y = filt(y, SR, lo=400, hi=13000)
emit("Appliances", "cooker_venting", fade(y, SR, 0.002, 0.3),
     "Harsh steam shriek + venting as the cooker weight lifts",
     ["536520"], "1.30-3.25s slice; trimmed; 400Hz-13kHz", peak=-2)

hiss = load("438641")                     # craigsmith: G39-24 Steam Hiss
y = trim(seg(hiss, 3.0, 8.8), SR, -50, 0.03)
y = filt(y, SR, lo=500, hi=14000)
emit("Appliances", "steam_hiss", fade(y, SR, 0.05, 0.4),
     "Steam hiss (one-shot; tail-crossfades into a loop)",
     ["438641"], "3.0-8.8s; trimmed; 500Hz-14kHz", rms=-20)

# ================================================================ 3. INVERTER
n = int(3.0 * SR)
out = np.zeros(n)


def beep(start, dur, f0=1950.0, f1=2050.0, amp=0.45):
    m = int(dur * SR)
    s = int(start * SR)
    tt = np.arange(m) / SR
    ph = 2 * np.pi * np.cumsum(np.linspace(f0, f1, m)) / SR
    w = 0.6 * np.sign(np.sin(ph)) + 0.4 * np.sin(ph)
    env = np.minimum(1, tt / 0.004) * np.minimum(1, (dur - tt) / 0.012)
    out[s:s + m] += amp * w * env


for st in (0.30, 0.56, 0.82, 1.75, 2.01):
    beep(st, 0.17)
emit("Appliances", "inverter_beep_on_battery", fade(filt(out, SR, lo=400, hi=9000), SR, 0.001, 0.05),
     "Inverter/UPS changeover beep pattern (3 quick beeps, pause, 2 beeps)",
     [], "fully generated: 1.95-2.05kHz band-passed square/sine mix, 170ms beeps",
     generated=True, peak=-3)

hum = load("733736")                      # chungus43A: 50Hz electrical mains hum
y = filt(seg(hum, 0.2, 5.4), SR, lo=35, hi=3500)
emit("Appliances", "inverter_hum_loop", make_loop(y, SR, 4.8, 0.35),
     "Soft electrical hum of an inverter running on battery (loop)",
     ["733736"], "0.2-5.4s; 35Hz-3.5kHz; 4.8s seamless crossfade loop", rms=-30)

# ================================================================ 4. POWER CUT
y = trim(load("384701"), SR, -55, 0.01)   # bassmosphere: relay and loud click
emit("Power", "powercut_relay_click", fade(y, SR, 0.002, 0.12),
     "Relay click + thunk as the mains fails", ["384701"],
     "trimmed; 2ms in / 120ms out", peak=-2)

y = trim(load("881763"), SR, -50, 0.02)   # Qvantor: fluorescent light flicker on
emit("Power", "powercut_tube_flicker", fade(y, SR, 0.005, 0.15),
     "Tube light stuttering back on (flicker + buzz)", ["881763"], "trimmed", peak=-2)

buzz = load("553075")                     # Nox_Sound: light buzz short loop mono
emit("Power", "powercut_tube_buzz_loop",
     make_loop(filt(buzz, SR, lo=60, hi=9000), SR, 4.0, 0.2),
     "Fluorescent/tube light buzz bed (loop)", ["553075"],
     "4.0s seamless crossfade loop; 60Hz-9kHz", rms=-27)

n = int(0.55 * SR)
y = np.zeros(n)
tt = np.arange(n) / SR
for f_, a_, d_ in [(2750, 0.5, 0.05), (4130, 0.28, 0.03), (1210, 0.22, 0.09)]:
    y += a_ * np.sin(2 * np.pi * f_ * tt) * np.exp(-tt / d_)
y += 0.5 * noise(n, np.random.default_rng(7)) * np.exp(-tt / 0.004)
y += 0.22 * np.sin(2 * np.pi * 100 * tt) * np.exp(-tt / 0.03)
emit("Power", "powercut_starter_ping", fade(filt(y, SR, lo=180, hi=12000), SR, 0.0005, 0.2),
     "Tube light starter / choke ping-tick", [],
     "fully generated: damped partials 2750/4130/1210Hz + noise click + 100Hz thump",
     generated=True, peak=-4)

# =============================================================== 5. WATER PUMP
pump = load("637715")                     # kyles: motor water pump steady
emit("Appliances", "water_pump_loop",
     make_loop(filt(seg(pump, 3.0, 9.6), SR, lo=40, hi=7000), SR, 6.0, 0.35),
     "Water pump / motor running (loop)", ["637715"],
     "3.0-9.6s; 40Hz-7kHz; 6.0s seamless crossfade loop", rms=-23)

print("--- section 1 ok")

# ================================================================= 6. FOOTSTEPS
def steps(sid, count, a, b, pre, post, gap, lo, hi, quiet_first=False):
    x = load(sid)
    ons = onsets(x, SR, hop=0.008, sens=0.4, min_gap=0.14)
    ons = [t for t in ons if a <= t <= b]

    def impact(t):
        """Re-locate the real transient near a detected onset."""
        lo_s = max(0, int((t - 0.06) * SR))
        hi_s = min(len(x), int((t + 0.20) * SR))
        if hi_s - lo_s < 32:
            return t
        seg = np.abs(x[lo_s:hi_s])
        k = max(1, int(0.004 * SR))
        env = np.convolve(seg, np.ones(k) / k, mode="same")
        return (lo_s + int(np.argmax(env))) / SR

    picked = []
    for t in ons:
        t2 = impact(t)
        if all(abs(t2 - p) > gap for p in picked):
            picked.append(t2)
    if quiet_first:                       # keep the softer hits for sneaking
        picked.sort(key=lambda t: np.max(np.abs(x[int(t * SR):int(t * SR) + int(0.12 * SR)])))
    else:
        picked.sort(key=lambda t: -np.max(np.abs(x[int(t * SR):int(t * SR) + int(0.12 * SR)])))
    out = []
    for t in picked[:count]:
        s = max(0, int((t - pre) * SR))
        e = min(len(x), int((t + post) * SR))
        h = fade(x[s:e].copy(), SR, 0.002, 0.05)
        out.append(filt(h, SR, lo=lo, hi=hi))
    return out


sn = steps("197404", 5, 1.0, 27.0, 0.008, 0.30, 0.85, 90, 8000)
for i, h in enumerate(sn, 1):
    # sneak = same barefoot tile step, dumbed down: HF loss, shorter, much quieter
    h = filt(h, SR, lo=90, hi=3800)
    h = fade(h[:int(0.20 * SR)], SR, 0.002, 0.05)
    emit("Footsteps", "footstep_sneak_%d" % i, h,
         "Barefoot sneaking step on tile, variant %d" % i, ["197404"],
         "onset-centred slice; 90Hz-3.8kHz (duller than walking); tail cut to 200ms; "
         "mastered 2dB under the walk set (and for the engine: this is the quiet set)", rms=-28, cap=-8)

wl = steps("260120", 5, 1.0, 29.0, 0.008, 0.30, 0.85, 70, 8000)
for i, h in enumerate(wl, 1):
    emit("Footsteps", "footstep_walk_%d" % i, h,
         "Chappal/slipper walking step on tile, variant %d" % i, ["260120"],
         "onset-sliced 0.31s; 70Hz-8kHz; 2ms in / 50ms out", rms=-24, cap=-5)

rn = steps("170501", 6, 0.5, 17.5, 0.005, 0.24, 0.9, 65, 9000)
for i, h in enumerate(rn, 1):
    emit("Footsteps", "footstep_run_%d" % i, h,
         "Fast running step on tile, variant %d" % i, ["170501"],
         "onset-sliced 0.245s; 65Hz-9kHz; 2ms in / 50ms out", rms=-20, cap=-3)

# =============================================================== 7. AMBIENCE
city = load("509932")                     # SoundEnsemble: Delhi atmo at night
y = filt(seg(city, 14.0, 14.0 + 16.4), SR, lo=40, hi=9500)
emit("Ambience", "amb_traffic_night_loop", make_loop(y, SR, 16.0, 0.4),
     "Distant night traffic + horns of an Indian city (loop)", ["509932"],
     "14.0-30.4s; 40Hz-9.5kHz; 16.0s seamless crossfade loop", rms=-30)

dogs = load("820267")                     # IENBA: distant dogs
y = seg(dogs, 2.3, 15.2)
emit("Ambience", "amb_dogs_distant_loop", make_loop(y, SR, 12.5, 0.3),
     "Neighbourhood dogs barking far away at night (loop)", ["820267"],
     "2.3-15.2s; 12.5s seamless crossfade loop", rms=-32)

ck = load("521843")                       # MrFossy: outdoors night crickets loop
emit("Ambience", "amb_crickets_loop",
     make_loop(filt(seg(ck, 0.2, 9.7), SR, lo=300, hi=14000), SR, 9.0, 0.4),
     "Crickets at night (loop)", ["521843"],
     "0.2-9.7s; 300Hz-14kHz; 9.0s seamless crossfade loop", rms=-28)

# ================================================== 8. NEIGHBOUR TV THROUGH WALL
tv = load("761486")                       # Artem_Zaitsev: muffled music and bass
y = filt(seg(tv, 9.0, 9.0 + 13.0), SR, lo=95, hi=650, width=0.6)
y = make_loop(y, SR, 12.0, 0.4)
emit("Ambience", "neighbour_tv_through_wall_loop", y,
     "Neighbour's TV muffled through a wall: indistinct speech/music + bass (loop)",
     ["761486"], "9.0-22.0s; heavy 95Hz-650Hz wall low-pass; 12.0s seamless "
     "crossfade loop. Speech is unintelligible at this bandwidth", rms=-28)

print("--- section 2 ok")

# =================================================================== 9. ENTITY
br = load("327765")                       # MoltenMustafa: supernatural breath
y = seg(br, 6.0, 10.6)
y = fft_resample(filt(y, SR, lo=60, hi=6000), int(SR * 0.85), SR)
emit("Entity", "entity_breath", fade(y, SR, 0.02, 0.35),
     "Slow heavy breathing of the entity (one breath)", ["327765"],
     "6.0-10.6s; 60Hz-6kHz; slowed to 0.85x (pitch and time) for a heavier, unnatural breath",
     peak=-3)

# wet click / creak
rng = np.random.default_rng(3)
dur = 1.6
n = int(dur * SR)
tt = np.arange(n) / SR
y = np.zeros(n)
for k, (t0, amp) in enumerate([(0.05, 0.9), (0.62, 0.5), (1.18, 0.7)]):
    m = int(0.09 * SR)
    s = int(t0 * SR)
    click = rng.standard_normal(m) * np.exp(-np.arange(m) / (0.012 * SR))
    click = filt(click, SR, lo=600, hi=7000)
    y[s:s + m] += amp * click * 0.6
    sq = np.sin(2 * np.pi * (180 - 90 * np.arange(m) / m) * np.arange(m) / SR) \
        * np.exp(-np.arange(m) / (0.05 * SR))
    y[s:s + m] += amp * 0.25 * sq
creak = (np.sin(2 * np.pi * np.cumsum(np.linspace(150, 95, n)) / SR)
         * (0.5 + 0.5 * np.sin(2 * np.pi * 7.3 * tt)))
creak *= np.minimum(1, tt / 0.35) * np.minimum(1, (dur - tt) / 0.4) ** 2
y += 0.16 * filt(creak, SR, lo=80, hi=900)
y = filt(y, SR, lo=70, hi=9000)
emit("Entity", "entity_wet_creak", fade(y, SR, 0.002, 0.25),
     "Wet click + soft creak (entity movement / stinger layer)", [],
     "fully generated: 3 resonant noise clicks + falling 180-90Hz squelch + 150-95Hz "
     "7.3Hz-modulated creak", generated=True, peak=-4)

# low drone loop
L = 10.0
n = int(L * SR)
tt = np.arange(n) / SR
y = np.zeros(n)
for f_, a_ in [(38.9, 0.9), (39.6, 0.6), (58.3, 0.35), (77.8, 0.22), (116.6, 0.1)]:
    y += a_ * np.sin(2 * np.pi * f_ * tt + f_ * 0.7)
bed = filt(np.cumsum(rng.standard_normal(n)) * 1e-3, SR, lo=120, hi=1400)
bed = bed / (np.max(np.abs(bed)) + 1e-9)
y = y / (np.max(np.abs(y)) + 1e-9) + 0.22 * bed
y *= 0.72 + 0.28 * np.sin(2 * np.pi * (2 / L) * tt) ** 2
y += 0.06 * np.sin(2 * np.pi * 1244 * tt) * (0.5 + 0.5 * np.sin(2 * np.pi * 0.1 * tt))
emit("Entity", "entity_drone_loop", fade(y, SR, 0.05, 0.05),
     "Low dread drone (seamless loop)", [],
     "fully generated: 38.9/39.6/58.3/77.8/116.6Hz sines with beating, brown-noise bed "
     "120Hz-1.4kHz, 0.2Hz swell, faint 1244Hz shimmer; loop-safe modulation", generated=True,
     rms=-22)

# sting
dur = 3.4
n = int(dur * SR)
tt = np.arange(n) / SR
y = np.zeros(n)
for k in range(9):
    f0 = 70 + 8 * k
    ph = 2 * np.pi * np.cumsum(f0 * (1 + 2.2 * (1 - np.exp(-tt / 0.35)))) / SR
    y += (0.18 / (1 + 0.35 * k)) * np.sign(np.sin(ph)) * np.minimum(1, tt / 0.006)
burst = rng.standard_normal(n) * np.exp(-tt / 0.09)
y += 1.1 * filt(burst, SR, lo=900, hi=11000)
env = np.minimum(1, tt / 0.005) * np.exp(-tt / 0.6)
y *= env
y += 0.35 * np.sin(2 * np.pi * 55 * tt) * np.exp(-tt / 0.9)
y = filt(y, SR, lo=40, hi=13000)
y = limiter(y, -1.0)
emit("Entity", "entity_sting", y,
     "Sudden catch stinger (entity sees you / grabs you)", [],
     "fully generated: 9 detuned saw cluster 70-134Hz with upward bend, 0.9-11kHz noise "
     "burst, 55Hz sub thump, exponential tail", generated=True, peak=-3.2)

print("--- section 3 ok")

# ==================================================================== 10. PROPS
y = trim(load("181115"), SR, -55, 0.01)   # AlecCorday: metal cup drop
emit("Props", "prop_tumbler_drop", fade(y, SR, 0.001, 0.2),
     "Steel tumbler dropped on the floor (impact + rolling hits)", ["181115"],
     "trimmed", peak=-2)

y = trim(load("569286"), SR, -55, 0.005)  # EntoClash: stainless steel clatter
emit("Props", "prop_utensil_rattle", fade(y, SR, 0.001, 0.1),
     "Steel utensils/plate rattling (3 hits)", ["569286"], "trimmed", peak=-2)

y = filt(seg(load("859338"), 8.15, 9.75), SR, lo=90, hi=12000)
al = np.max(np.abs(y))                    # strip leading/trailing room tone
step = int(0.005 * SR)
while len(y) > SR // 4 and np.max(np.abs(y[:step])) < al * 0.02:
    y = y[step:]
while len(y) > SR // 4 and np.max(np.abs(y[-step:])) < al * 0.02:
    y = y[:-step]
emit("Props", "prop_pot_clang", fade(y, SR, 0.001, 0.25),
     "Large steel pot / lid clang", ["859338"], "8.15-9.75s; 90Hz-12kHz", peak=-3)

y = trim(seg(load("196151"), 0.0, 4.6), SR, -50, 0.02)
y = filt(y, SR, lo=120, hi=7500)
emit("Props", "prop_door_creak", fade(y, SR, 0.01, 0.3),
     "Wooden door creaking open", ["196151"], "0-4.6s; trimmed; 120Hz-7.5kHz", peak=-5)

y = trim(seg(load("844103"), 0.0, 5.4), SR, -50, 0.02)
emit("Props", "prop_almirah_door", fade(filt(y, SR, lo=55, hi=8000), SR, 0.01, 0.3),
     "Wooden almirah (wardrobe) door opening - dry friction creak", ["844103"],
     "0-5.4s; trimmed; 55Hz-8kHz", peak=-7)

sw = load("499771")                       # handygaber: light switch click
ons = [t for t in onsets(sw, SR, hop=0.004, sens=0.5, min_gap=0.3)
       if 0.02 < t < len(sw) / SR - 0.3]
best = max(ons, key=lambda t: np.max(np.abs(sw[int(t * SR):int(t * SR) + int(0.05 * SR)])))
y = sw[max(0, int((best - 0.01) * SR)):int((best + 0.22) * SR)]
emit("Props", "prop_light_switch", fade(y, SR, 0.001, 0.06),
     "Wall light switch click (on/off)", ["499771"],
     "single click sliced at t=%.3fs (208ms file); 1ms in / 60ms out" % best, peak=-3)

y = trim(load("410360"), SR, -55, 0.005)  # BenjaminNelan: torch click 2
emit("Props", "prop_torch_click", fade(y, SR, 0.001, 0.05),
     "Flashlight/torch button click", ["410360"], "trimmed", peak=-3)

# ================================================================= 11. HEARTBEAT
hb = load("332819")                       # loudernoises: heartbeat 80bpm
y = filt(seg(hb, 0.22, 0.22 + 7.62), SR, lo=25, hi=3500)
emit("Entity", "heartbeat_loop", make_loop(y, SR, 7.5, 0.06),
     "Heartbeat, 80bpm (seamless loop)", ["332819"],
     "0.22-7.84s (exactly 10 beats at 80bpm); 25Hz-3.5kHz; 7.5s seamless 60ms crossfade loop",
     rms=-20)

json.dump(MANIFEST, open(os.path.join(HERE, "_manifest.json"), "w", encoding="utf-8"),
          indent=1, ensure_ascii=False)
tot = sum(m["bytes"] for m in MANIFEST)
print("=== %d files, %.2f MB, %.1f s of audio" %
      (len(MANIFEST), tot / 1048576, sum(m["dur"] for m in MANIFEST)))
