"""Attack and resonance pass on the shipped Foley plates. No runtime DSP per voice."""
import numpy as np
from scipy.ndimage import maximum_filter1d, uniform_filter1d
from scipy.signal import butter, resample_poly, sosfilt

RATE = 48000
TAU = 2 * np.pi
A = "boss_akari_"
T = "boss_takashi_"
GIANT = T + "susanoo_"
DOMAIN = T + "domain_"
TITANS = {GIANT + k for k in "wave burst fist cleave ribs sweep rake closes flings stagger".split()}
BLOOM = {"def_parry_perfect", "kind_perfectchime", "def_guard_broken_player", "def_guard_break_foe"}
GUARDS = {"def_block_blade", "def_block_blunt", "kind_block"}
RINGS = {A + k for k in "ring_clang_light ring_clang_mid ring_clang_heavy blade_catch ring_burst".split()}
DUEL = {T + k for k in "one_knock one_break one_slam flow_steel deflect_palm deflect_steel".split()}
CUTS = {DOMAIN + k for k in ("tear", "judgment", "sticks", "deck")}
CONTACTS = TITANS | BLOOM | GUARDS | RINGS | DUEL | CUTS | {"kind_clang", "kind_foeparry", "def_parry_kage", "def_parry_foe"}
PASSES = {A + k for k in "wrist ring_whip ring_return tell_gold tell_crimson purple_plant ring_hold ring_tail heart_gather".split()}
PASSES.update({GIANT + "glint", GIANT + "gold", DOMAIN + "line", DOMAIN + "dives", DOMAIN + "dives_02", DOMAIN + "dives_03", DOMAIN + "breaks"})


def register(cue, layer):
    def add(key, count, db, *layers):
        cue("Boss", key, count, db, *layers)
    add(T + "deflect_palm", 2, -4, layer("wood", 0, .66), layer("thump", -3, .93), layer("snap", -6, 1.22))
    add(T + "deflect_steel", 2, -4, layer("ring", 0, .69, length=255), layer("lock", -2, .76), layer("wood", -3, .81))
    # Same bank key as the existing unsuffixed dive. Keep its GUID.
    for n, speed in enumerate((1.05, 1.37), 2):
        add(DOMAIN + f"dives_{n:02d}", 1, -9, layer("saya", -3, speed),
            layer("edge", 0, speed, 0, 860, 9600 + n * 1300, 260, 177))
    add(GIANT + "gold", 2, -8, layer("saya", -2, 1.23), layer("sing", -4, 1.35, length=190))


def peak(x):
    return np.max(np.abs(resample_poly(x, 4, 1, axis=0, window=("kaiser", 8.6))))


def ceiling(pcm):
    # Preserve unrelated takes bit-for-bit unless their reconstructed peak exceeds the limit.
    if np.max(np.abs(pcm.astype(float))) < 12000:
        return pcm
    p = peak(pcm.astype(float))
    if p <= 32768 * 10 ** (-1.05 / 20):
        return pcm
    return np.rint(pcm * (32768 * 10 ** (-1.25 / 20) / p)).astype("<i2")


def filt(y, hz, mode="lowpass"):
    return sosfilt(butter(3, hz, btype=mode, fs=RATE, output="sos"), y)


def sweep(t, start, end, seconds):
    return np.sin(TAU * (end * t + (start - end) * seconds * (1 - np.exp(-t / seconds))))


def impact(y, key, t, rng):
    giant, bloom, guard = key in TITANS, key in BLOOM, key in GUARDS
    palm = key == T + "deflect_palm" or key.startswith(T + "one_")
    glass = key == A + "blade_catch"
    heavy = giant or bloom or key.endswith(("heavy", "burst", "slam", "break", "deck"))
    # High-pass the plate separately. The centred oscillator owns the low octave.
    y = filt(y, 115, "highpass")
    if giant:
        y = filt(y, [2100, 5300], "bandstop")
    elif guard or palm:
        y = filt(y, 1600 if guard else 2650)
    y /= max(abs(y))
    freq = 5620 if giant else 3150 if guard else rng.uniform(3670, 4460)
    click = (np.cos(TAU * freq * t) + .54 * np.sin(TAU * (freq + 713) * t)) * np.exp(-610 * t)
    y += click * (.24 if guard else .67)
    start, end = (90, 43) if giant else (110, 55) if heavy else (129, 92)
    weight = sweep(t, start, end, .049) * (1 - np.exp(-780 * t))
    y += weight * (.68 if heavy and key in DUEL else .88 if heavy else .62) * np.exp((-6 if heavy else -11) * t)
    # Keep the original steel dominant. The returned ring has a second glass rim.
    hz = 2240 if glass else 278 if guard or palm else 177 if giant else 1340
    y += (.38 if glass else .18) * (np.sin(TAU * hz * t) + .63 * np.sin(TAU * hz * 1.83 * t)) * np.exp(-11 * t)
    side = np.zeros_like(t)
    if giant or bloom:
        mode = 236 if giant else 1820
        side = .36 * (sweep(t, mode * 1.14, mode, .06) + .65 * np.sin(TAU * mode * 1.513 * t))
        side *= (1 - np.exp(-95 * t)) * np.exp(-6.8 * t)
    # Ride broad peaks of the original take, leaving the first few ms independent.
    env = maximum_filter1d(abs(y) + abs(side), 480)
    env = uniform_filter1d(env, 192)
    ride = 1 / np.maximum(.53, env) ** .78
    y *= ride
    side *= ride
    out = np.column_stack((y + side, y - side)) if giant or bloom else y[:, None]
    out *= np.clip((t[-1] - t) / .038, 0, 1)[:, None]
    # Keep the first millisecond tactile on dense takes. For sparse ones raise
    # the decay, not the peak. No sample clipping or full-band hard limiting.
    front = np.max(abs(out[:192]))
    lift = max(1, .92 * np.max(abs(out)) / front)
    out *= (1 + (lift - 1) * np.clip((.006 - t) / .002, 0, 1))[:, None]
    for _ in range(8):
        crest = np.max(abs(out)) / np.sqrt(np.mean(out ** 2))
        if crest > 3.72:
            # A local gain ride raises the quiet portions without moving the attack.
            envelope = maximum_filter1d(np.max(abs(out), axis=1), 288)
            out *= (1 + .36 * (1 - uniform_filter1d(envelope, 96) / envelope.max()))[:, None]
        elif crest < 2.68:
            out *= (1 + .17 * np.exp(-t / .003))[:, None]
        else:
            break
    return out


def polish(key, pcm, db, take):
    if key not in CONTACTS | PASSES:
        return ceiling(pcm)
    rng = np.random.default_rng([*key.encode(), take])
    y = pcm.astype(float) / max(abs(pcm.astype(float)))
    # A different cutoff on every take, including WebGL where source filters are unavailable.
    y = filt(y, (9400, 12500, 7900)[take % 3])
    if key in CONTACTS:
        ms = (172 if key.endswith("clang_light") else 440 if key in TITANS | BLOOM or key == DOMAIN + "deck" else 312 if key in {"def_parry_kage", "kind_clang"}
              else 186 if key in DUEL | GUARDS | CUTS else 242)
        n = ms * 48
        t = np.arange(n) / RATE
        x = impact(np.pad(y[:n], (0, max(0, n - len(y)))), key, t, rng)
        db = min(db, -4 if key in TITANS else -3 if key in BLOOM else -3.5)
    else:
        if key.startswith(DOMAIN + "dives"):
            y = np.pad(y[:12480], (0, max(0, 12480 - len(y))))
        if key in {A + "ring_tail", A + "ring_whip", A + "wrist"}:
            y = y[:(410 if key.endswith("tail") else 165) * 48]
        t = np.arange(len(y)) / RATE
        u = t / t[-1]
        if key != DOMAIN + "breaks":
            y = filt(y, 120, "highpass")
        if key in {A + "wrist", A + "ring_whip", A + "ring_return"}:
            apex = .036 if key != A + "ring_return" else .056
            air = filt(rng.standard_normal(len(t)), [650, 7800], "bandpass")
            y += (.28 * air + .13 * sweep(t, 1900, 560, .055)) * np.exp(-((t - apex) / .032) ** 2)
            z = np.maximum(0, t - apex)
            y += .44 * (np.sin(TAU * 2940 * z) + .6 * np.sin(TAU * 950 * z)) * np.exp(-310 * z)
        if key in {A + "tell_gold", A + "tell_crimson", A + "purple_plant", A + "ring_hold", A + "ring_whip"}:
            hz = 1880 if key.endswith("crimson") else 2210
            y += .23 * (np.sin(TAU * hz * t) + .72 * np.sin(TAU * hz * 1.94 * t)) * np.exp(-8 * t)
        if key == A + "heart_gather":
            y += .92 * sweep(t, 41, 84, .39) * np.sin(np.pi * u) ** 1.7
        if key in {GIANT + "glint", GIANT + "gold"}:
            red = key.endswith("glint")
            y += .62 * sweep(t, 375 if red else 880, 2470 if red else 1400, .085) * np.exp(-6 * t)
            if red:
                y += .51 * np.sin(TAU * 2840 * t) * np.exp(-((t - .153) / .034) ** 2)
        if key == DOMAIN + "line":
            y += .34 * sweep(t, 6120, 4150, .027) * np.exp(-14 * t)
        if key.startswith(DOMAIN + "dives"):
            y += .27 * sweep(t, 820, 3040, .015) * np.exp(-34 * t)
            y += .47 * sweep(t, 3350, 770, .19) * np.sin(np.pi * u ** 2) ** 2
        if key == DOMAIN + "breaks":
            y += .83 * np.cos(TAU * 4550 * t) * np.exp(-440 * t)
        x = (y * np.clip((t[-1] - t) / .021, 0, 1))[:, None]
    x -= x.mean(axis=0)
    x[-1] = 0
    x *= 32768 * 10 ** (min(-1.5, db) / 20) / peak(x)
    return np.rint(x.squeeze()).astype("<i2")
