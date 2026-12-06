"""Small numpy-only DSP helpers (no scipy in this environment)."""
import numpy as np


# ---------------------------------------------------------------- io helpers
def to_mono(x):
    if x.ndim > 1:
        return x.mean(axis=1).astype(np.float64)
    return x.astype(np.float64)


def fft_resample(x, sr_in, sr_out):
    """Whole-signal resample via spectrum truncation/zero-pad (brickwall AA)."""
    if sr_in == sr_out:
        return x.copy()
    n_in = len(x)
    n_out = int(round(n_in * sr_out / sr_in))
    X = np.fft.rfft(x)
    n_spec = n_out // 2 + 1
    Y = np.zeros(n_spec, dtype=complex)
    k = min(len(X), n_spec)
    Y[:k] = X[:k]
    return np.fft.irfft(Y, n=n_out) * (n_out / n_in)


def db(x):
    return 20.0 * np.log10(max(float(np.max(np.abs(x))), 1e-12))


# ------------------------------------------------------------------ filters
def spectral_mask(x, sr, lo=None, hi=None, width=0.25):
    """Zero-phase smooth band filter. lo/hi in Hz, width = transition fraction."""
    n = len(x)
    f = np.fft.rfftfreq(n, 1.0 / sr)
    m = np.ones_like(f)
    if hi is not None:
        w = max(hi * width, 12.0)
        m *= 1.0 / (1.0 + np.exp((f - hi) / (w / 4.0)))
    if lo is not None:
        w = max(lo * width, 12.0)
        m *= 1.0 / (1.0 + np.exp((lo - f) / (w / 4.0)))
    return m


def filt(x, sr, lo=None, hi=None, width=0.25):
    m = spectral_mask(x, sr, lo, hi, width)
    return np.fft.irfft(np.fft.rfft(x) * m, n=len(x))


def bandpass(x, sr, lo, hi, width=0.4):
    return filt(x, sr, lo, hi, width)


# --------------------------------------------------------------- envelopes
def fade(x, sr, fin=0.005, fout=0.03):
    n = len(x)
    a, b = int(fin * sr), int(fout * sr)
    y = x.copy()
    if a > 0:
        y[:a] *= np.linspace(0, 1, a)
    if b > 0:
        y[-b:] *= np.linspace(1, 0, b) ** 1.5
    return y


def trim(x, sr, thresh_db=-45.0, pad=0.02):
    """Trim leading/trailing near-silence."""
    win = max(1, int(0.01 * sr))
    n = len(x) // win
    if n == 0:
        return x
    r = np.array([np.sqrt(np.mean(x[i * win:(i + 1) * win] ** 2)) for i in range(n)])
    thr = 10 ** (thresh_db / 20.0)
    idx = np.where(r > thr)[0]
    if len(idx) == 0:
        return x
    s = max(0, idx[0] * win - int(pad * sr))
    e = min(len(x), (idx[-1] + 1) * win + int(pad * sr))
    return x[s:e]


def normalize_peak(x, target_db=-1.0):
    p = np.max(np.abs(x))
    if p < 1e-9:
        return x
    return x * (10 ** (target_db / 20.0) / p)


def normalize_rms(x, target_db=-23.0):
    r = np.sqrt(np.mean(x ** 2))
    if r < 1e-9:
        return x
    return x * (10 ** (target_db / 20.0) / r)


def limiter(x, ceiling_db=-1.0):
    c = 10 ** (ceiling_db / 20.0)
    return np.tanh(x / c) * c if np.max(np.abs(x)) > c else x


# ------------------------------------------------------------------- loops
def make_loop(x, sr, length_s, xfade_s=0.25):
    """Return exactly length_s of x (x must be >= length+xfade long) that loops
    seamlessly by cross-fading the material just past the cut into the head."""
    L = int(length_s * sr)
    X = int(xfade_s * sr)
    if len(x) < L + X:
        raise ValueError("source too short for loop")
    out = x[:L].copy()
    t = np.linspace(0, 1, X)
    fo = 0.5 - 0.5 * np.cos(np.pi * t)          # 0 -> 1
    out[:X] = x[:X] * fo + x[L:L + X] * (1 - fo)
    return out


# --------------------------------------------------------------- onset pick
def onsets(x, sr, hop=0.01, sens=0.35, min_gap=0.12):
    h = max(1, int(hop * sr))
    n = len(x) // h
    if n < 4:
        return []
    e = np.array([np.sqrt(np.mean(x[i * h:(i + 1) * h] ** 2)) for i in range(n)])
    e = np.maximum(e, 1e-9)
    d = np.maximum(np.diff(np.log(e)), 0)
    if d.size == 0:
        return []
    thr = max(np.percentile(d, 96) * sens, 0.12)
    out = []
    for i in range(1, len(d) - 1):
        if d[i] > thr and d[i] >= d[i - 1] and d[i] >= d[i + 1]:
            if out and (i - out[-1]) * hop < min_gap:
                if d[i] > d[out[-1]]:
                    out[-1] = i
                continue
            out.append(i)
    return [i * hop for i in out]


def slice_hit(x, sr, t, pre=0.01, post=0.30):
    s = max(0, int((t - pre) * sr))
    e = min(len(x), int((t + post) * sr))
    return x[s:e].copy()


# ----------------------------------------------------------- microloop / tone
def ad_env(n, sr, a=0.005, d=0.2, curve=3.0):
    A = max(1, int(a * sr))
    D = max(1, int(d * sr))
    e = np.zeros(n)
    e[:A] = np.linspace(0, 1, A)
    k = min(D, n - A)
    if k > 0:
        e[A:A + k] = np.linspace(1, 0, k) ** curve
    return e


def sine(f, sr, dur, phase=0.0):
    t = np.arange(int(dur * sr)) / sr
    return np.sin(2 * np.pi * f * t + phase)


def noise(n, rng=None):
    return (rng or np.random.default_rng(0)).standard_normal(n)


def pink_noise(n, rng=None):
    w = np.fft.rfft(noise(n, rng))
    f = np.arange(len(w), dtype=float)
    f[0] = 1.0
    w /= np.sqrt(f)
    y = np.fft.irfft(w, n=n)
    return y / (np.max(np.abs(y)) + 1e-12)
