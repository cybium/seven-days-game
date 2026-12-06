"""QA the staged set: decodes, levels, leading silence, loop-seam discontinuity."""
import os, sys, glob
import numpy as np
import soundfile as sf

BASE = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
LOOPS = {"fan_hum_loop", "inverter_hum_loop", "powercut_tube_buzz_loop", "water_pump_loop",
         "amb_traffic_night_loop", "amb_dogs_distant_loop", "amb_crickets_loop",
         "neighbour_tv_through_wall_loop", "entity_drone_loop", "heartbeat_loop"}


def db(v):
    return 20 * np.log10(max(v, 1e-12))


print("%-44s %6s %6s %6s %6s %7s %6s" % ("file", "dur", "pkdB", "rmsdB", "lead", "seam", "cent"))
bad = []
for p in sorted(glob.glob(os.path.join(BASE, "[A-Z]*", "*.ogg"))):
    x, sr = sf.read(p, dtype="float64", always_2d=True)
    ch = x.shape[1]
    x = x.mean(axis=1)
    name = os.path.basename(p)[:-4]
    pk = db(np.max(np.abs(x)))
    rms = db(np.sqrt(np.mean(x ** 2)))
    win = int(0.005 * sr)
    lead = 0
    for i in range(0, len(x) - win, win):
        if np.max(np.abs(x[i:i + win])) > 10 ** (-45 / 20):
            lead = i / sr * 1000
            break
    # loop seam: discontinuity relative to the signal's own step size
    seam = ""
    if name in LOOPS:
        d = abs(x[-1] - x[0])
        typ = np.percentile(np.abs(np.diff(x)), 99.9) + 1e-9
        seam = "%.2f" % (d / typ)
        if d / typ > 3:
            bad.append((name, "seam %.1f" % (d / typ)))
    seg = x[:min(len(x), sr)]
    S = np.abs(np.fft.rfft(seg * np.hanning(len(seg))))
    f = np.fft.rfftfreq(len(seg), 1 / sr)
    cent = np.sum(f * S) / (np.sum(S) + 1e-12)
    print("%-44s %6.2f %6.1f %6.1f %6.0f %7s %6.0f" %
          (os.path.relpath(p, BASE)[:-4], len(x) / sr, pk, rms, lead, seam, cent))
    if ch != 1:
        bad.append((name, "channels=%d" % ch))
    if sr != 44100:
        bad.append((name, "sr=%d" % sr))
    if pk > -0.5:
        bad.append((name, "peak %.1f" % pk))
    if rms < -48:
        bad.append((name, "too quiet %.1f" % rms))
    if not np.all(np.isfinite(x)):
        bad.append((name, "NaN"))

print("\nISSUES:", bad if bad else "none")
