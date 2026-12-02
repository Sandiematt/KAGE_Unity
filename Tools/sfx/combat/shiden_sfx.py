"""Shiden, the Last Lieutenant — Hōzōin-ryū sōjutsu yari & violet-crimson lightning SFX.

Exports ``SHIDEN_ROWS``, matching the ``(key, variants, db, seconds, articulation, recipe)``
schema of ``bank.py`` and importing only from ``dsp_core`` / ``numpy`` / ``scipy``.

Sonic identity (Raikon's disciplined lieutenant):
  - Taut white-oak (shirogashi) lacquered yari shaft knock, flex and sliding grip.
  - High-tension steel cross-guard (jūmonji) collar clack & stiff diamond-ridge point ring.
  - Supersonic 40:1 needle-point air split (N-wave Mach snap + descending cone rings).
  - Lean, higher-register violet-crimson lieutenant lightning: sharper, faster and more
    concentrated than Raikon's vast sky-thunder, with a dark lingering ionized exit.
"""
import numpy as np
from scipy import signal

from dsp_core import RATE, TAU, attack, biquad, decay, delay, phase


# (align first contact, lock pitch) — matches bank.py
HIT = (True, False)
SWELL = (False, False)


# ---------------------------------------------------------------------------
# Physical synthesis primitives (Shiden's yari + violet-crimson plasma)
# ---------------------------------------------------------------------------

def _bp(x, hz, q=1.0):
    return biquad(x, "bp", hz, q)


def _lp(x, hz, q=0.707):
    return biquad(x, "lp", hz, q)


def _hp(x, hz, q=0.707):
    return biquad(x, "hp", hz, q)


def _norm(x):
    peak = np.max(np.abs(x))
    return x / peak if peak > 1e-12 else x


def _soft(x, drive=1.75):
    """Peak-taming saturation so transient energy is dense across 0..3 ms, never a 1-sample spike."""
    return _norm(np.tanh(drive * _norm(x)))


def _air_noise(v, lo_hz=5200, hi_hz=12000):
    """Band-limited crisp air noise (keeps 5–12 kHz sparkle, removes harsh 14–22 kHz Nyquist fizz)."""
    raw = v.rng.standard_normal(v.t.size)
    return _norm(_lp(_hp(raw, lo_hz * v.pitch, 0.7), min(hi_hz * v.pitch, 14500.0), 0.75))


def nwave_snap(v, crisp_hz=4200, length=0.024):
    """Dense supersonic N-wave pressure crack at t=0 (strong samples 0..8, natural crest < 2 ms)."""
    t = v.t
    # Fast compression / rarefaction wave across the first 2.5 ms
    pulse = np.cos(TAU * 680 * v.pitch * t) * np.exp(-t / 0.0020)
    rare = -0.62 * np.sin(TAU * 1550 * v.pitch * t) * np.exp(-t / 0.0034)
    raw = v.rng.standard_normal(t.size)
    raw[:4] = np.array([1.5, 1.25, -1.15, 0.85]) * np.sign(raw[0] or 1.0)
    snap_mid = _norm(_bp(raw, crisp_hz * v.pitch, 0.72)) * decay(t, length)
    snap_hi = _norm(_lp(_hp(raw, 2800 * v.pitch, 0.7), 11500.0, 0.75)) * decay(t, length * 0.62)
    snap_air = _air_noise(v, 6000, 12000) * decay(t, length * 0.45)
    mix = 0.88 * pulse + 0.55 * rare + 0.90 * snap_mid + 0.72 * snap_hi + 0.36 * snap_air
    return _soft(mix, 2.0)


def oak_knock(v, hz=305, length=0.125, bite=1.0):
    """Dense white-oak (shirogashi) lacquered spear shaft impact & bending modes."""
    t = v.t
    f_curve = hz * v.pitch * (1.0 + 0.28 * np.exp(-t / 0.009))
    p = phase(f_curve)
    body = (
        0.92 * np.cos(p) * decay(t, length)
        + 0.70 * np.sin(p * 1.58 + 0.35) * decay(t, length * 0.70)
        + 0.48 * np.sin(p * 2.74 + 0.70) * decay(t, length * 0.45)
        + 0.24 * np.sin(p * 4.18) * decay(t, length * 0.25)
    )
    slap = _norm(_bp(v.rng.standard_normal(t.size), 1480 * v.pitch, 0.95)) * decay(t, 0.028)
    bark = _norm(_bp(v.rng.standard_normal(t.size), 640 * v.pitch, 1.15)) * decay(t, 0.056)
    return _soft(_norm(body) + bite * (0.64 * slap + 0.50 * bark), 1.65)


def shaft_slide(v, length=0.08, up=True):
    """Gauntleted grip sliding taut along the black-lacquered yari shaft."""
    start, end = (1150, 3100) if up else (2900, 960)
    friction = _norm(v.air(start, end, length, 0.14, 1.35))
    wood_rub = _norm(_bp(v.rng.standard_normal(v.t.size), 820 * v.pitch, 1.5)) * attack(v.t, 0.007) * decay(v.t, length * 0.88)
    return _soft(0.76 * friction + 0.44 * wood_rub, 1.5)


def yari_collar(v, hz=1160, length=0.18, shimmer=0.16):
    """Iron ferrule & jūmonji cross-guard metallic clack (rich, stiff, zero narrowband whistle)."""
    t = v.t
    ratios = (0.74, 1.0, 1.51, 2.28, 3.38, 4.65)
    gains = (0.50, 0.68, 0.64, 0.52, 0.34, 0.18)
    y = np.zeros_like(t)
    for i, (r, g) in enumerate(zip(ratios, gains)):
        freq = hz * v.pitch * r
        if freq > RATE * 0.34:
            continue
        f_inst = freq * (1.0 + 0.028 * np.exp(-t / 0.015))
        ph = phase(f_inst) + v.rng.uniform(0.0, TAU)
        mod = 0.62 * np.sin(ph) + 0.38 * np.sin(ph * 1.012 + 0.7) + shimmer * np.sin(ph + TAU * (9.0 + i * 2.7) * t)
        y += g * mod * decay(t, length / (1.0 + i * 0.40))
    clink = _norm(_bp(v.rng.standard_normal(t.size), min(hz * 2.3, 5600) * v.pitch, 0.95)) * decay(t, 0.025)
    return _soft(0.84 * _norm(y) + 0.56 * clink, 1.6)


def needle_steel(v, hz=2050, length=0.22):
    """Stiff diamond-section yari point ring: bright gleam without narrowband resonance or hiss."""
    t = v.t
    ratios = (0.56, 0.84, 1.0, 1.48, 2.22, 3.24)
    gains = (0.48, 0.56, 0.64, 0.58, 0.44, 0.26)
    y = np.zeros_like(t)
    for i, (r, g) in enumerate(zip(ratios, gains)):
        freq = hz * v.pitch * r
        if freq > RATE * 0.32:
            continue
        f_inst = freq * (1.0 + 0.024 * np.exp(-t / 0.016))
        ph = phase(f_inst) + v.rng.uniform(0.0, TAU)
        s = 0.58 * np.sin(ph) + 0.42 * np.sin(ph * 1.009 + 1.1)
        y += g * s * decay(t, length / (1.0 + i * 0.32))
    edge_air = _norm(_bp(v.rng.standard_normal(t.size), 5200 * v.pitch, 0.82)) * decay(t, min(0.070, length * 0.40))
    sheen = _air_noise(v, 6400, 11500) * decay(t, min(0.042, length * 0.25))
    return _soft(0.84 * _norm(y) + 0.52 * edge_air + 0.24 * sheen, 1.6)


def corona_crackle(v, length, density=185, hi_hz=6200, mid_hz=3050, width=0.0055):
    """High-voltage electrostatic violet corona: discrete sparkling micro-arcs, minimal broadband hiss."""
    t = v.t
    n_hi = max(4, round(length * density))
    n_mid = max(3, round(length * density * 0.65))

    def _layer(n, hz, w, skew=1.05):
        u = v.rng.uniform(0.0, 1.0, n) ** skew
        times = u * length
        ticks = np.zeros_like(t)
        idx = np.minimum((times * RATE).astype(int), t.size - 1)
        amps = v.rng.uniform(0.45, 1.0, n) * v.rng.choice((-1.0, 1.0), n) * decay(times, length * 2.0)
        np.add.at(ticks, idx, amps)
        kt = t[:max(3, round(w * RATE))]
        k_freq = hz * v.pitch * (1.35 - 0.58 * np.minimum(kt / max(w, 1e-4), 1.0))
        kern = np.cos(phase(k_freq)) * decay(kt, w)
        return _norm(signal.fftconvolve(ticks, kern, mode="full")[:t.size])

    hi = _layer(n_hi, hi_hz, width * 0.75, 1.0)
    mid = _layer(n_mid, mid_hz, width * 1.25, 0.92)
    hiss = _air_noise(v, 5400, 11500) * decay(t, length * 0.65)
    return _soft(0.76 * hi + 0.72 * mid + 0.22 * hiss, 1.65)


def violet_arc(v, length, base_hz=400, sweep_top=2400, restrike_hz=72, grit=1.0):
    """Shiden's signature violet-crimson plasma arc: leaner & higher-register than Raikon's storm."""
    t = v.t
    f_arc = (base_hz + sweep_top * np.exp(-t / 0.017)) * v.pitch
    p = phase(f_arc)
    fm = np.sin(p + 2.4 * np.sin(1.47 * p) * decay(t, length * 0.64)
                + 1.15 * np.sin(2.93 * p) * decay(t, length * 0.38))
    core = np.tanh(2.2 * fm)
    # 3-frame visual restrike gating
    gate = 0.36 + 0.64 * (0.5 + 0.5 * np.cos(TAU * (restrike_hz * t + 120.0 * t * t))) ** 2.4
    plasma = _norm(_lp(_hp(core * gate, 240, 0.7), 10500, 0.75) * decay(t, length))
    tear_mid = _norm(_bp(v.rng.standard_normal(t.size), 1650 * v.pitch, 0.65)) * gate * decay(t, length * 0.84)
    tear_hi = _norm(_bp(v.rng.standard_normal(t.size), 3650 * v.pitch, 0.75)) * gate * decay(t, length * 0.76)
    crackle = corona_crackle(v, length, density=190, hi_hz=6400, mid_hz=3250, width=0.0052)
    return _soft(
        0.82 * plasma
        + 0.74 * grit * tear_mid
        + 0.58 * grit * tear_hi
        + 0.64 * crackle,
        1.75,
    )


def mach_needle(v, length=0.28, steel_hz=2220, punch_lo=62, punch_gain=0.68):
    """40:1 Hōzōin-ryū needle-point thrust: N-wave snap + 3 Mach cone rings + taut oak drive."""
    t = v.t
    crack = nwave_snap(v, crisp_hz=4100, length=0.024)
    drive = _norm(v.thump(195, punch_lo, length * 0.52)) if punch_gain > 0 else np.zeros_like(t)
    wood = oak_knock(v, 330, length * 0.44, bite=0.95)
    # Razor-fast downward Doppler air split (6.8 kHz -> 1.05 kHz)
    shear = _norm(v.air(6800, 1050, min(0.21, length * 0.78), 0.015, 1.15))
    # Three concentric Mach cone rings leaving the spear point (0, 14, 30 ms)
    cones = np.zeros_like(t)
    for at, hz, gain in ((0.0, 4400, 0.58), (0.014, 2750, 0.54), (0.030, 1600, 0.48)):
        ring = _norm(_bp(v.rng.standard_normal(t.size), hz * v.pitch, 1.1)) * decay(t, 0.040)
        cones += gain * delay(ring, at)
    tip = needle_steel(v, steel_hz, length * 0.82)
    return _soft(
        1.12 * crack
        + punch_gain * drive
        + 0.72 * wood
        + 0.82 * shear
        + 0.56 * _norm(cones)
        + 0.64 * tip,
        1.55,
    )


def umbra_tail(v, length=0.40, sub_hz=48, with_tone=True):
    """Dark lingering ionized-smoke & scorch exit behind Shiden's heavy violet-crimson blasts."""
    t = v.t
    raw = v.rng.standard_normal(t.size)
    sub = _norm(_hp(_lp(raw, 150, 0.75), 34, 0.75)) * decay(t, length)
    dark_air = _norm(_bp(raw, 520 * v.pitch, 0.62)) * attack(t, 0.016) * decay(t, length * 0.90)
    sizzle = _norm(_bp(v.rng.standard_normal(t.size), 3000 * v.pitch, 0.75)) * attack(t, 0.012) * decay(t, length * 0.74)
    cool_sparks = corona_crackle(v, length * 0.88, density=75, hi_hz=5600, mid_hz=2600, width=0.006)
    sub_tone = _norm(v.thump(sub_hz * 2.3, sub_hz, length * 0.66)) if with_tone else np.zeros_like(t)
    return _soft(
        0.66 * sub
        + (0.50 if with_tone else 0.0) * sub_tone
        + 0.62 * dark_air
        + 0.36 * sizzle
        + 0.30 * cool_sparks,
        1.55,
    )


def lieutenant_bolt(v, length=0.34, sub_lo=46, arc_hz=420, weight=1.0):
    """Single crisp purple-black lieutenant lightning bolt: razor snap, violet rip, grounded thump."""
    crack = nwave_snap(v, crisp_hz=4100, length=0.028)
    plasma = violet_arc(v, length * 0.88, base_hz=arc_hz, sweep_top=2550, restrike_hz=76, grit=1.15)
    boom = _norm(v.thump(158, sub_lo, length * 0.70))
    rip = _norm(_bp(v.rng.standard_normal(v.t.size), 1320 * v.pitch, 0.58)) * decay(v.t, length * 0.58)
    scorch = umbra_tail(v, length, sub_hz=sub_lo)
    return (
        1.04 * crack
        + 0.96 * plasma
        + 0.78 * weight * boom
        + 0.84 * rip
        + 0.58 * weight * scorch
    )


# ---------------------------------------------------------------------------
# Move & cue recipes
# ---------------------------------------------------------------------------

def _tell_tip(v):
    """Silver four-point glint on the Vanguard Yari point + crisp violet spark & collar flick."""
    crack = nwave_snap(v, crisp_hz=4400, length=0.015)
    collar = yari_collar(v, 1340, 0.18, shimmer=0.14)
    tip = needle_steel(v, 2240, 0.22)
    wood_shift = oak_knock(v, 430, 0.072, bite=0.65)
    spark = corona_crackle(v, 0.17, density=145, hi_hz=6500, mid_hz=3400, width=0.005)
    air_glint = _norm(v.air(1950, 6200, 0.14, 0.05, 1.15))
    return _soft(
        0.52 * crack
        + 0.90 * collar
        + 0.88 * tip
        + 0.62 * wood_shift
        + 0.56 * delay(spark, 0.005)
        + 0.46 * air_glint,
        1.75,
    )


def _charge_tip(v):
    """Static gathering on the spearhead: rising high-register violet coil, smoke draw-in, sparks."""
    t = v.t
    length = 0.42
    prog = np.minimum(t / length, 1.0) ** 0.92
    f_a = (230.0 * (610.0 / 230.0) ** prog) * v.pitch
    f_b = (390.0 * (1020.0 / 390.0) ** prog) * v.pitch
    p_a = phase(f_a)
    p_b = phase(f_b)
    coil = (
        0.62 * np.tanh(1.9 * np.sin(p_a + 1.55 * np.sin(1.98 * p_a)))
        + 0.48 * np.tanh(1.7 * np.sin(p_b + 1.20 * np.sin(2.53 * p_b)))
    )
    coil_gate = 0.52 + 0.48 * np.cos(TAU * (26.0 * t + 54.0 * t * t))
    coil_env = _norm(v.rise(_lp(coil * coil_gate, 9500, 0.75), length))

    suction = _norm(v.air(380, 3600, length, 0.74, 0.95))
    crackle_raw = corona_crackle(v, length, density=210, hi_hz=6400, mid_hz=3200, width=0.0052)
    crackle = _norm(crackle_raw * (0.26 + 0.88 * attack(t, length * 0.68)) * decay(np.maximum(0.0, t - length * 0.76), length * 0.25))
    sub_hum = _norm(_bp(v.rng.standard_normal(t.size), 210 * v.pitch, 0.9)) * attack(t, length * 0.64) * decay(np.maximum(0.0, t - length * 0.74), length * 0.26)
    return _soft(
        0.74 * coil_env
        + 0.84 * suction
        + 0.68 * crackle
        + 0.52 * sub_hum,
        1.5,
    )


def _spear_bind(v):
    """Maki-Otoshi cross-guard beat: heavy white-oak shaft knock, iron jūmonji clack, violet whip."""
    crack = nwave_snap(v, crisp_hz=3600, length=0.020)
    shaft = oak_knock(v, 300, 0.17, bite=1.12)
    collar = yari_collar(v, 990, 0.22, shimmer=0.18)
    down_whip = _norm(v.air(4400, 740, 0.20, 0.04, 1.05))
    arc = violet_arc(v, 0.21, base_hz=440, sweep_top=1950, restrike_hz=84, grit=0.95)
    punch = _norm(v.thump(182, 66, 0.13))
    return _soft(
        0.78 * crack
        + 1.02 * shaft
        + 0.92 * collar
        + 0.52 * punch
        + 0.72 * down_whip
        + 0.68 * delay(arc, 0.009),
        1.65,
    )


def _pierce(v):
    """Hōzōin-ryū probe thrust & charging launch: 40:1 supersonic needle + lean violet static."""
    needle = mach_needle(v, length=0.29, steel_hz=2240, punch_lo=64, punch_gain=0.72)
    arc = violet_arc(v, 0.24, base_hz=410, sweep_top=2100, restrike_hz=78, grit=0.90)
    slide = shaft_slide(v, 0.072, up=True)
    snap0 = nwave_snap(v, crisp_hz=3900, length=0.018)
    return _soft(1.12 * needle + 0.55 * snap0 + 0.66 * delay(arc, 0.002) + 0.44 * slide, 1.50)


def _storm_pierce(v):
    """Ō-Tsuki / Hold-the-Line / Raijin Lance climax: black-violet lance wrapped in twin bolts."""
    # Single phase-coherent sub-piston (punch_gain=0 inside needle, with_tone=False in tail) so takes never phase-cancel!
    needle = mach_needle(v, length=0.38, steel_hz=1960, punch_lo=52, punch_gain=0.0)
    snap0 = nwave_snap(v, crisp_hz=4200, length=0.022)
    piston = _norm(v.thump(168, 45, 0.30))
    # Twin wrapping bolts firing tightly down the 2.6 m lance beam (+16 ms and +52 ms)
    bolt_a = violet_arc(v, 0.34, base_hz=370, sweep_top=2500, restrike_hz=72, grit=1.12)
    bolt_b = _soft(0.65 * nwave_snap(v, crisp_hz=4400, length=0.022) + 0.90 * violet_arc(v, 0.30, base_hz=440, sweep_top=2100, restrike_hz=86, grit=1.02), 1.65)
    beam_exit = umbra_tail(v, 0.44, sub_hz=46, with_tone=False)
    return (
        1.14 * needle
        + 0.72 * snap0
        + 0.82 * piston
        + 0.88 * delay(bolt_a, 0.016)
        + 0.74 * delay(bolt_b, 0.052)
        + 0.68 * delay(beam_exit, 0.024)
    )


def _low_sweep(v):
    """Suriage low shin sweep: lacquered oak skimming stone floor, dust rush, scraped violet sparks."""
    crack = nwave_snap(v, crisp_hz=3200, length=0.020)
    shaft = oak_knock(v, 275, 0.16, bite=1.05)
    low_body = _norm(v.thump(156, 56, 0.20))
    sweep_air = _norm(v.air(2900, 460, 0.32, 0.045, 0.95))
    scrape = _norm(v.grains(0.26, 165, 2250, 0.008) + 0.70 * v.grains(0.24, 115, 890, 0.015))
    arc = violet_arc(v, 0.24, base_hz=385, sweep_top=1900, restrike_hz=72, grit=0.92)
    return _soft(
        0.72 * crack
        + 0.90 * shaft
        + 0.62 * low_body
        + 0.92 * sweep_air
        + 0.60 * scrape
        + 0.66 * delay(arc, 0.010),
        1.55,
    )


def _rising_fang(v):
    """Suriage · Ō-Nagi rising diagonal fang: ascending blade-energy crescent + upward lightning rip."""
    t = v.t
    crack = nwave_snap(v, crisp_hz=4300, length=0.022)
    collar = yari_collar(v, 1300, 0.20, shimmer=0.18)
    rise_air = _norm(v.air(580, 5800, 0.38, 0.08, 1.02))
    f_up = (310.0 * (1450.0 / 310.0) ** np.minimum(t / 0.24, 1.0)) * v.pitch
    p_up = phase(f_up)
    fang_core = np.tanh(2.1 * np.sin(p_up + 1.9 * np.sin(1.52 * p_up) * decay(t, 0.26)))
    fang_gate = 0.38 + 0.62 * (0.5 + 0.5 * np.cos(TAU * (66.0 * t + 145.0 * t * t))) ** 2.4
    fang_arc = _norm(_lp(_hp(fang_core * fang_gate, 240, 0.7), 10500, 0.75) * decay(t, 0.32))
    punch = _norm(v.thump(172, 56, 0.20))
    sparks = corona_crackle(v, 0.36, density=190, hi_hz=6400, mid_hz=3400, width=0.0052)
    tail = umbra_tail(v, 0.36, sub_hz=54)
    return (
        0.92 * crack
        + 0.70 * collar
        + 0.56 * punch
        + 0.96 * rise_air
        + 0.86 * fang_arc
        + 0.66 * delay(sparks, 0.012)
        + 0.46 * delay(tail, 0.040)
    )


def _spear_shock(v):
    """Vanguard Break ShidenStrikeRow: 3 marching purple-black lightning strikes (0, 50, 100 ms climax)."""
    s1 = (
        1.05 * lieutenant_bolt(v, length=0.30, sub_lo=50, arc_hz=440, weight=0.82)
        + 0.72 * oak_knock(v, 290, 0.14, bite=1.1)
        + 0.62 * yari_collar(v, 1060, 0.16)
        + 0.48 * _norm(v.stone(0.18))
    )
    s2 = 0.88 * lieutenant_bolt(v, length=0.34, sub_lo=46, arc_hz=390, weight=0.88)
    s3 = (
        1.10 * lieutenant_bolt(v, length=0.60, sub_lo=40, arc_hz=340, weight=1.12)
        + 0.54 * _norm(v.stone(0.32))
        + 0.64 * umbra_tail(v, 0.64, sub_hz=42)
    )
    return _norm(s1) + delay(_norm(s2), 0.050) * 0.82 + delay(_norm(s3), 0.100) * 0.94


def _vanguard_wave(v):
    """Vanguard Raijin Arc projectile flight (SWELL interlocking smoothly behind StormPierceCue on f29)."""
    t = v.t
    length = 0.60
    env = attack(t, 0.030) * decay(np.maximum(0.0, t - 0.030), length * 0.92)
    rush_hi = _norm(v.air(1150, 4900, 0.30, 0.16, 1.15))
    rush_lo = _norm(v.air(2300, 430, length, 0.14, 0.92))
    f_wave = (290.0 + 470.0 * np.sin(np.minimum(t / 0.44, 1.0) * np.pi) * np.exp(-t / 0.40)) * v.pitch
    p = phase(f_wave)
    core = np.tanh(2.0 * np.sin(p + 1.9 * np.sin(1.48 * p) * decay(t, length * 0.80)))
    core_sig = _norm(_lp(_hp(core, 185, 0.7), 10500, 0.75) * env)
    skim = _norm(_hp(_lp(v.rng.standard_normal(t.size), 240, 0.75), 38, 0.75)) * env
    bolts = np.zeros_like(t)
    for idx, at in enumerate((0.044, 0.108, 0.172, 0.242, 0.322, 0.415)):
        amp = 0.76 * (0.87 ** idx)
        tap = 0.54 * nwave_snap(v, crisp_hz=4400 - idx * 200, length=0.016) + 0.76 * corona_crackle(v, 0.070, density=195, hi_hz=6300, mid_hz=3100, width=0.0048)
        bolts += amp * delay(_norm(tap), at)
    return (
        0.74 * rush_hi
        + 0.78 * rush_lo
        + 0.74 * core_sig
        + 0.78 * skim
        + 0.74 * _norm(bolts)
    )


def _brace_set(v):
    """Brace (KAMAE) low spear set: iron butt-cap plant, oak grip lock, coiled lethal static."""
    crack = nwave_snap(v, crisp_hz=3400, length=0.016)
    plant = _norm(v.thump(182, 66, 0.15))
    shaft = oak_knock(v, 310, 0.15, bite=1.08)
    grit = _norm(_bp(v.rng.standard_normal(v.t.size), 1250 * v.pitch, 0.85)) * decay(v.t, 0.058)
    slide = shaft_slide(v, 0.068, up=False)
    lock = yari_collar(v, 1160, 0.22, shimmer=0.16)
    t = v.t
    f_hum = (320.0 + 115.0 * np.exp(-t / 0.16)) * v.pitch
    p = phase(f_hum)
    hum = np.tanh(1.7 * np.sin(p + 1.35 * np.sin(2.0 * p))) * (0.60 + 0.40 * np.cos(TAU * 36.0 * t))
    hum_env = _norm(_lp(_hp(hum, 210, 0.7), 9000, 0.75) * attack(t, 0.030) * decay(np.maximum(0.0, t - 0.030), 0.30))
    sparks = corona_crackle(v, 0.30, density=135, hi_hz=6200, mid_hz=3200, width=0.0052)
    return _soft(
        0.62 * crack
        + 0.90 * shaft
        + 0.62 * plant
        + 0.56 * grit
        + 0.58 * delay(slide, 0.008)
        + 0.92 * delay(lock, 0.014)
        + 0.56 * delay(hum_env, 0.022)
        + 0.56 * delay(sparks, 0.022),
        1.6,
    )


def _brace_thrust(v):
    """Brace Thrust (guaranteed counter-hit CRITICAL): spring-loaded lethal lightning spear snap."""
    # Unified sub-piston for take-to-take sub-bass consistency (zero phase cancellation!)
    needle = mach_needle(v, length=0.33, steel_hz=2380, punch_lo=54, punch_gain=0.0)
    crit_snap = nwave_snap(v, crisp_hz=4900, length=0.020)
    crit_steel = needle_steel(v, 2450, 0.30)
    arc = violet_arc(v, 0.34, base_hz=440, sweep_top=2750, restrike_hz=88, grit=1.12)
    piston = _norm(v.thump(186, 50, 0.25))
    tail = umbra_tail(v, 0.36, sub_hz=50, with_tone=False)
    return (
        1.10 * needle
        + 0.80 * crit_snap
        + 0.80 * crit_steel
        + 0.78 * piston
        + 0.92 * delay(arc, 0.006)
        + 0.56 * delay(tail, 0.024)
    )


def _guard_stance(v):
    """Hold the Line (Phase 2 counter stance): armoured dō/collar ward lock + crimson-violet barrier."""
    crack = nwave_snap(v, crisp_hz=3600, length=0.018)
    armour = _norm(0.62 * _norm(v.plate(460, 0.25, 0.22)) + 0.58 * _norm(v.plate(690, 0.21, 0.18)))
    collar = yari_collar(v, 1140, 0.26, shimmer=0.22)
    shaft = oak_knock(v, 305, 0.14, bite=0.95)
    weight = _norm(v.thump(170, 62, 0.18))
    ward = needle_steel(v, 1680, 0.30)
    barrier = violet_arc(v, 0.32, base_hz=350, sweep_top=1850, restrike_hz=64, grit=0.95)
    return _soft(
        0.58 * crack
        + 0.88 * armour
        + 0.92 * collar
        + 0.80 * shaft
        + 0.56 * weight
        + 0.74 * delay(ward, 0.008)
        + 0.74 * delay(barrier, 0.014),
        1.65,
    )


# ---------------------------------------------------------------------------
# Exported bank rows (exact bank.py schema: key, variants, db, seconds, art, fn)
# ---------------------------------------------------------------------------

SHIDEN_ROWS = (
    # Existing 9 keys (exact original names & variant counts so zero WAVs are orphaned)
    ("boss_shiden_tell_tip",      2, -5.5, 0.24, HIT,   _tell_tip),
    ("boss_shiden_charge_tip",    2, -6.0, 0.42, SWELL, _charge_tip),
    ("boss_shiden_spear_shock",   2, -1.3, 0.78, HIT,   _spear_shock),
    ("boss_shiden_pierce",        2, -2.6, 0.30, HIT,   _pierce),
    ("boss_shiden_storm_pierce",  2, -1.8, 0.48, HIT,   _storm_pierce),
    ("boss_shiden_rising_fang",   1, -2.2, 0.42, HIT,   _rising_fang),
    ("boss_shiden_vanguard_wave", 1, -2.4, 0.62, SWELL, _vanguard_wave),
    ("boss_shiden_spear_bind",    1, -2.8, 0.26, HIT,   _spear_bind),
    ("boss_shiden_low_sweep",     1, -3.0, 0.34, HIT,   _low_sweep),

    # New dedicated keys for Shiden's signature stances & critical brace trigger
    ("boss_shiden_brace_set",     2, -4.2, 0.36, HIT,   _brace_set),
    ("boss_shiden_brace_thrust",  2, -1.6, 0.42, HIT,   _brace_thrust),
    ("boss_shiden_guard_stance",  2, -3.6, 0.38, HIT,   _guard_stance),
)
