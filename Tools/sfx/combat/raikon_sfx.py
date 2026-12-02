"""Raikon, the Lightning Ascendant, and the storm he walks in.

Every row has the bank.py shape (key, takes, peak dBFS, seconds, articulation,
recipe) and is mastered by generate_all.master. Layer offsets are seconds from
the gameplay event; HIT rows put their first contact at sample 0 so the crest
lands inside the 3 ms CONTACT window.

The lightning is built from what a strike physically does, nearest first:

  leader    the stepped leader: corona bursts that come faster as it nears
            the ground. Only swells (gathers, marks) get the audible build-up;
            a HIT keeps its leader micro-clustered inside the first 2 ms.
  crack     the return stroke's supersonic shock: an N-wave, an instant
            compression ramping to rarefaction in well under a millisecond.
  crackle   a tortuous channel fires many N-waves from points at different
            distances: a dense tearing rip in the first ~150 ms.
  tear      the heated channel expands and the bright rip falls in pitch.
  boom      the 42-85 Hz pressure wave that lands in the chest.
  roll      rumble from the far end of the channel and rooftop echoes,
            arriving in irregular swells.

Raikon's steel (tachi, tsuba, armour, anchor spears) and his discharges
(transformer hum, corona, arcs) are separate primitives so every move mixes its
own material story from the same family.
"""
import numpy as np
from scipy import signal

from dsp_core import RATE, TAU, Voice, attack, decay, delay, biquad, phase


# (align first contact, lock pitch). Same values as bank.py; defined here so
# bank.py can import this module without a cycle.
HIT = (True, False)
SWELL = (False, False)
TONAL_HIT = (True, True)
TONAL_SWELL = (False, True)


# ---------------------------------------------------------------- utilities

def pk(y):
    """Normalise a layer to unit peak so mix gains read as peak ratios."""
    m = np.max(np.abs(y))
    return y / m if m > 0 else y


def env(v, at, rise, length):
    """Gate opening at `at`: sine-squared rise, then a -48 dB-in-`length` decay."""
    tt = v.t - at
    live = tt >= 0
    tt = np.maximum(tt, 0)
    return np.where(live, attack(tt, max(rise, 1e-4)) * decay(np.maximum(tt - rise, 0), length), 0.)


def fade_out(v, y, tail=.22):
    """Cosine fade over the last `tail` fraction so a roll never stops dead."""
    n = len(v.t)
    k = max(2, round(n * tail))
    w = np.ones(n)
    w[-k:] = .5 + .5 * np.cos(np.linspace(0, np.pi, k))
    return y * w


def tvf(x, mode, hz, q=.707, block=96):
    """Time-varying RBJ biquad: coefficients follow `hz`, state carries across blocks."""
    hz = np.broadcast_to(np.asarray(hz, dtype=float), x.shape)
    y = np.empty_like(x)
    zi = np.zeros(2)
    for s in range(0, len(x), block):
        w = TAU * np.clip(hz[s], 25, RATE * .46) / RATE
        c, alpha = np.cos(w), np.sin(w) / (2 * q)
        if mode == "bp":
            b = np.array([alpha, 0, -alpha])
        elif mode == "lp":
            b = np.array([1, 2, 1]) * ((1 - c) / 2)
        elif mode == "hp":
            b = np.array([1, -2, 1]) * ((1 + c) / 2)
        else:
            raise ValueError(mode)
        a = np.array([1 + alpha, -2 * c, 1 - alpha])
        y[s:s + block], zi = signal.lfilter(b / a[0], a / a[0], x[s:s + block], zi=zi)
    return y


def reverse(v, y, end):
    """Play a forward layer backwards so that it finishes at `end` seconds."""
    r = y[::-1].copy()
    return _shift_left(r, max(0, len(r) - round(end * RATE)))


def _shift_left(y, n):
    out = np.zeros_like(y)
    if n < len(y):
        out[:len(y) - n] = y[n:]
    return out


def slap(v, y, taps):
    """Rooftop/eaves echoes: delayed, darker copies. taps = ((at, gain, lp_hz), ...)."""
    out = np.zeros_like(y)
    for at, gain, hz in taps:
        out += gain * delay(biquad(biquad(y, "lp", hz), "lp", hz * 1.3), at * v.rng.uniform(.94, 1.06))
    return out


# ----------------------------------------------------------- lightning core

def _add_n(y, i, n, amp):
    if i >= len(y) or n < 2:
        return
    m = min(n, len(y) - i)
    y[i:i + m] += amp * np.linspace(1, -1, n)[:m]


def nwave(v, width, at=0., amp=1.):
    """A sonic-boom N-wave: instant compression ramping through to rarefaction."""
    y = np.zeros_like(v.t)
    _add_n(y, round(at * RATE), max(2, round(width / v.pitch * RATE)), amp)
    return y


def crack(v, width=.00055, leader=3):
    """Return-stroke shock with the stepped leader folded into its first 2 ms."""
    y = nwave(v, width)
    for k in range(leader):
        at = v.rng.uniform(.0002, .0019)
        y += v.rng.uniform(.22, .48) * nwave(v, v.rng.uniform(.00012, .0003), at)
    return y


def crackle(v, length, rate, at=0., width=(.00012, .0011), cluster=1.8, fall=None, flip=.18):
    """Many N-waves from a tortuous channel: dense early, thinning, quietening."""
    n = max(1, round(length * rate))
    times = at + length * v.rng.random(n) ** cluster
    fall = fall or length * .6
    y = np.zeros_like(v.t)
    for tm in times:
        w = max(2, round(v.rng.uniform(*width) / v.pitch * RATE))
        amp = v.rng.uniform(.2, 1.) ** 1.5 * decay(tm - at, fall)
        if v.rng.random() < flip:
            amp = -amp
        _add_n(y, round(tm * RATE), w, amp)
    return y


def tear(v, length, hi=7800, lo=950, q=.9, at=0., rise=.0015):
    """Bright air rip whose band falls as the heated channel expands."""
    x = v.rng.standard_normal(len(v.t))
    tt = np.maximum(v.t - at, 0)
    hz = (lo + (hi - lo) * np.exp(-tt / (length * .28))) * v.pitch
    return pk(tvf(x, "bp", hz, q) * env(v, at, rise, length))


def boom(v, start, end, length, at=0., rise=.002, grit=.18, push=1.6):
    """Chest-punch pressure wave gliding from `start` to `end` Hz (42-85 Hz region)."""
    tt = np.maximum(v.t - at, 0)
    hz = end + (start - end) * np.exp(-tt / (length * .16))
    p = TAU / RATE * np.cumsum(hz * v.pitch)
    p -= p[min(round(at * RATE), len(p) - 1)]
    body = np.sin(p) + .30 * np.sin(2 * p + .3) + grit * np.sin(3 * p + .9)
    return pk(np.tanh(push * body) * env(v, at, rise, length))


def roll(v, length, start=.06, arrivals=8, lo=150, mid=460, mid_gain=.42, spread=.78):
    """Rolling rumble: irregular swells as farther parts of the channel arrive."""
    t = v.t
    e = np.zeros_like(t)
    for i in range(arrivals):
        at = start + length * spread * (i / arrivals) ** 1.35 * v.rng.uniform(.85, 1.15)
        g = v.rng.uniform(.5, 1.) * max(.08, 1 - .8 * (at - start) / length)
        rise = v.rng.uniform(.02, .07)
        e += g * env(v, at, rise, v.rng.uniform(.22, .45) * length)
    body = v.noise("lp", lo, .6) + mid_gain * v.noise("bp", mid, .7)
    return pk(biquad(body, "hp", 34) * e)


def leader(v, length, at=0., steps=14, accel=2.2, hz=3600, level=(.25, 1.)):
    """Audible stepped leader: corona bursts that quicken toward `at + length`."""
    k = np.arange(steps) / steps
    times = at + length * (1 - (1 - k) ** accel)
    ticks = np.zeros_like(v.t)
    for i, tm in enumerate(times):
        idx = min(round(tm * RATE), len(ticks) - 1)
        ticks[idx] += (level[0] + (level[1] - level[0]) * i / steps) * v.rng.uniform(.7, 1.)
    kt = v.t[:round(.009 * RATE)]
    burst = biquad(v.rng.standard_normal(kt.size), "bp", hz * v.pitch, 1.1) * decay(kt, .009)
    burst += .6 * biquad(v.rng.standard_normal(kt.size), "hp", 6500) * decay(kt, .003)
    return pk(signal.fftconvolve(ticks, burst, mode="full")[:len(ticks)])


def bolt(v, at=0., power=1., length=.9, bright=1.):
    """One complete close strike starting at `at`, as a unit-peak-ish layer."""
    c = np.zeros_like(v.t)
    _add_n(c, round(at * RATE), max(2, round(.00055 / (v.pitch * bright) * RATE)), 1.)
    rip = crackle(v, .12 * power + .03, 520 * power, at=at + .0004, fall=.05 * power + .02)
    return (c + .85 * pk(rip) + .75 * bright * tear(v, .3 * power, 8200 * bright, 1050, at=at)
            + .5 * blast(v, .1 * power, at, 900 * bright)
            + .65 * power * boom(v, 98, 45, length * .55 * power, at=at + .003))


# -------------------------------------------------------- electric family

def hum(v, hz, drive=3., at=0., rise=.02, length=1., edge=0.):
    """Transformer hum: clipped fundamental plus magnetostrictive even harmonics.

    `edge` adds the hard-clipped buzz above 900 Hz that keeps a hum audible on
    small speakers, where the fundamental itself is lost."""
    p = TAU * hz * v.pitch * v.t
    y = pk(np.tanh(drive * np.sin(p)) + .55 * np.sin(2 * p + .2) + .22 * np.sin(4 * p + .7))
    if edge:
        y = y + edge * pk(biquad(np.tanh(14 * np.sin(p)), "hp", 900))
    return pk(y * env(v, at, rise, length))


def blast(v, length, at=0., hz=850, q=.5):
    """The broadband mid-range 'whump' of air thrown outward by a discharge."""
    return pk(v.noise("bp", hz, q) * env(v, at, .0008, length))


def corona(v, mains=100, hp=4200, spit=60, length=1.):
    """High-voltage corona: hiss gated at each half-cycle, with sparse spits."""
    am = np.abs(np.sin(np.pi * mains * v.t)) ** 6
    hiss = v.noise("hp", hp) * (.25 + .75 * am)
    return pk(hiss + 2.2 * v.grains(length, spit, 6400, .0018))


def arc(v, length, hz=2600, at=0., rate=260):
    """A live arc: broadband buzz under a chaotic, spiky conduction gate."""
    g = biquad(v.rng.standard_normal(len(v.t)), "lp", 70)
    g = np.maximum(0, g / (np.std(g) + 1e-12) + .35) ** 2
    buzz = v.noise("bp", hz, .6) + .55 * v.noise("hp", 5200)
    y = pk(buzz * g) + .8 * pk(crackle(v, length, rate, at=at, width=(.00008, .0004), cluster=1.1))
    return pk(y * env(v, at, .002, length))


def whine(v, start, end, span, at=0., length=None):
    """Capacitor charge whine sliding from `start` to `end` Hz over `span`."""
    tt = np.maximum(v.t - at, 0)
    prog = np.minimum(tt / span, 1) ** .7
    hz = start * (end / start) ** prog
    p = TAU / RATE * np.cumsum(hz * v.pitch)
    y = np.sin(p) + .35 * np.sin(2 * p) + .18 * np.sin(3 * p + .4)
    return y * env(v, at, span * .8, length or span * .6) if length else y * (tt >= 0)


def suck(v, length, end=None, hi=6500, lo=260):
    """Inward vacuum: noise swelling as its band collapses downward, cut dead at `end`."""
    end = end or length * .92
    x = v.rng.standard_normal(len(v.t))
    prog = np.clip(v.t / end, 0, 1)
    hz = hi * (lo / hi) ** prog * v.pitch
    y = tvf(x, "bp", hz, 1.1)
    grow = prog ** 2.6
    cut = np.where(v.t <= end, 1., np.exp(-(v.t - end) / .012))
    return pk(y * grow * cut)


# ------------------------------------------------------------ steel family

def tamahagane(v, hz, length, hard=1., shimmer=.0, beat=1.0063):
    """Folded steel: inharmonic bar modes doubled a few cents apart so they beat."""
    ring = v.steel(hz, length, hard, shimmer) + .55 * v.steel(hz * beat, length * .82, hard)
    tick = nwave(v, .00012) + .5 * v.band(7400, .006, 1.4)
    return pk(ring) + .55 * pk(tick)


def odachi_air(v, length, lo=360, hi=2500, rise=.38, flutter=27):
    """A long heavy blade moving: swelling air plus the flat of the blade's flutter."""
    whoosh = v.air(lo, hi, length, rise, 1.05)
    t = v.t
    vwom = (v.sweep(88, 165, length * .6) * (.55 + .45 * np.cos(TAU * flutter * t))
            * attack(t, length * rise) * decay(np.maximum(0, t - length * rise), length * .55))
    return pk(whoosh) + .42 * pk(vwom)


def vacuum_shear(v, length, hi=8200, lo=1300, implode=.34):
    """Iaijutsu shear: a razor air rip, then the vacuum behind the edge closes."""
    rip = v.air(hi, lo, length * .7, .03, 1.6)
    close = v.thump(165, 52, length * .35)
    return pk(rip) + .5 * pk(delay(close, length * implode))


def plunge(v, at, hz=480, power=1.):
    """A storm spear driven into stone: steel bite, plate flex, ground thud, spark."""
    y = (pk(nwave(v, .0003)) + .7 * pk(v.plate(hz, .22, .22)) + .55 * pk(v.knock(hz * 1.55, .07))
         + .8 * power * pk(v.thump(170, 52, .22)) + .35 * pk(v.grains(.18, 110, 900, .02)))
    return delay(y, at)


# ------------------------------------------------------------------- recipes

def phase_shift(v):
    # The arena takes a breath, then the storm-gong is struck under a sky boom.
    inhale = suck(v, .40, .30, 5200, 300)
    gong = v.gong(38, 1.55) * attack(v.t, .012)
    hit = (1.15 * pk(gong) + .8 * boom(v, 92, 36.71, 1.1, rise=.006) + .5 * pk(v.bell(57, 1.2))
           + .3 * pk(v.bell(62, 1.0)) + .3 * pk(v.bell(74, .7)) + .35 * roll(v, 1.1, .08, 6, 140, 420)
           + .3 * crackle(v, .2, 300, fall=.1) + .25 * tear(v, .3, 6000, 1200))
    return fade_out(v, .6 * inhale + delay(hit, .30), .2)


def thunder_strike(v):
    length = 1.85
    c = crack(v)
    rip = pk(crackle(v, .17, 700, at=.0006, fall=.07))
    rip_air = tear(v, .4, 8600, 1000)
    chest = boom(v, 104, 44, length * .5, at=.004) + .6 * boom(v, 76, 41, length * .42, at=.048, rise=.01)
    tail = roll(v, length, .07, 9, 150, 520, .55)
    echoes = slap(v, rip + .6 * rip_air, ((.085, .5, 3000), (.16, .36, 1900), (.27, .26, 1100), (.42, .16, 700)))
    glow = arc(v, .22, 3100)
    return fade_out(v, c + .95 * rip + .85 * rip_air + .6 * blast(v, .14, 0, 800) + .72 * pk(chest)
                    + .62 * tail + .5 * pk(echoes) + .22 * glow, .2)


def sky_bolt(v):
    # Close, crack-forward bolt for marks and verdicts: less roll, more rip.
    c = crack(v, .00045, 4)
    rip = pk(crackle(v, .13, 900, at=.0004, fall=.055))
    return fade_out(v, c + 1.0 * rip + .85 * tear(v, .28, 9200, 1300) + .55 * blast(v, .1, 0, 950)
                    + .65 * boom(v, 96, 46, .42, at=.003) + .38 * roll(v, .7, .05, 5, 170, 560, .55)
                    + .35 * pk(slap(v, rip, ((.07, .5, 2800), (.14, .3, 1500)))), .25)


def swing(v):
    trail = pk(v.grains(.16, 150, 3600, .006))
    return odachi_air(v, .34) + .22 * delay(trail, .1)


def spark(v):
    return (.45 * crack(v, .0003, 1) + .9 * pk(crackle(v, .08, 900, fall=.04, width=(.00008, .0004)))
            + 1.0 * arc(v, .18, 3400) + .35 * pk(v.spark(.03, 6900)) + .25 * blast(v, .04, 0, 1800, .8))


def tell_steel(v):
    # Blockable: a cold, clean folded-steel ring. A small tick, no electricity.
    ring = v.steel(1410, .34, .62, .12) + .55 * v.steel(1410 * 1.0063, .28, .62)
    tick = pk(v.knock(780, .03)) + .4 * pk(v.band(7400, .005, 1.4))
    return fade_out(v, pk(ring) + .35 * tick, .25)


def tell_eye(v):
    # Unguardable: a crimson glint. A rising chirp into a beating minor-second
    # crystal an octave above the steel tell.
    t = v.t
    chirp = v.sweep(2600, 7200, .04) * attack(t, .0015) * decay(t, .06)
    sheen = v.air(4800, 11000, .12, .14, 2.0)
    crystal = v.bell(96, .22) + .85 * v.bell(97, .19) + .3 * v.bell(103, .12)
    return fade_out(v, .8 * pk(chirp) + .6 * pk(sheen) + pk(delay(crystal, .014)), .2)


def tell_aura(v):
    # Unblockable: a transformer surge and corona, with a downward sub sag.
    t = v.t
    sag = v.sweep(190, 62, .12) * attack(t, .006) * decay(t, .25)
    surge = hum(v, 62, 4., 0, .05, .23, edge=.7)
    shape = attack(t, .03) * decay(t, .25)
    return fade_out(v, .8 * pk(sag) + .8 * surge + .75 * corona(v, 124, 3800, 90, .25) * shape, .2)


def charge_blade(v):
    t = v.t
    rise = attack(t, .2) * decay(np.maximum(0, t - .2), .1)
    return (.7 * hum(v, 113, 3.2, 0, .2, .3, edge=.6) + .6 * pk(whine(v, 340, 980, .24)) * rise
            + .65 * corona(v, 113, 4200, 110, .29) * rise + .4 * pk(v.grains(.28, 130, 3500, .008)))


def boot_static(v):
    t = v.t
    shape = attack(t, .02) * decay(t, .22)
    return (pk(v.grains(.22, 160, 820, .012)) + .8 * pk(crackle(v, .2, 300, width=(.00008, .0003), cluster=1.2))
            + .5 * pk(v.noise("bp", 3200, .7)) * shape + .3 * pk(v.air(1400, 520, .2, .1)))


def blade_static(v):
    t = v.t
    body = attack(t, .03) * decay(np.maximum(0, t - .2), .1)
    return (pk(hum(v, 100, 4.5, 0, .03, 2., edge=.9) * body) + .6 * corona(v, 100, 4400, 90, .3) * body
            + .45 * pk(crackle(v, .3, 150, width=(.00006, .0002), cluster=1.)))


def blade_arc(v):
    return fade_out(v, .45 * crack(v, .00035, 2) + .8 * pk(crackle(v, .08, 800, fall=.04))
                    + .4 * tamahagane(v, 2210, .24, .7) + .95 * arc(v, .2, 2900)
                    + .3 * hum(v, 113, 3, 0, .005, .16, edge=.8), .2)


def blade_ignite(v):
    # StormKindling: the sky's bolt lands on the tachi and the blade sings with it.
    c = crack(v)
    rip = pk(crackle(v, .14, 700, at=.0005, fall=.06))
    ring = tamahagane(v, 980, .95, 1.1, .25, 1.009)
    live = arc(v, .7, 2700) * (.6 + .4 * np.cos(TAU * 9 * v.t))
    buzz = hum(v, 100, 4., .02, .05, .8, edge=.8)
    return fade_out(v, c + .9 * rip + .75 * tear(v, .3, 8400, 1200) + .5 * blast(v, .1, 0, 900)
                    + .7 * boom(v, 98, 45, .5, at=.003) + .6 * ring + .38 * live + .3 * buzz
                    + .35 * roll(v, 1.0, .06, 6, 160, 520, .55), .22)


def cloud_gather(v):
    t = v.t
    L = .95
    swell = attack(t, L * .82) * decay(np.maximum(0, t - L * .82), L * .18)
    under = pk(v.noise("lp", 120, .7) + .35 * v.noise("bp", 460))
    intra = roll(v, L, .05, 5, 130, 420, .45, .7)  # intracloud grumble
    steps = leader(v, L * .75, .12, 13, 2.4, 3400, (.15, 1.))
    return (.8 * under * swell + .45 * intra + .75 * steps + .6 * corona(v, 100, 4200, 60, L) * swell
            + .3 * hum(v, 93, 2.6, 0, L * .6, L, edge=.6))


def ground_wave(v):
    travel = pk(crackle(v, .44, 520, at=.01, cluster=1., fall=.4))
    return (.7 * boom(v, 150, 55, .32) + .85 * pk(v.air(320, 2800, .47, .12, .95)) + .75 * travel
            + .5 * arc(v, .36, 2400) + .45 * tear(v, .3, 6800, 900, at=.02, rise=.01) + .3 * blast(v, .08))


def slam_fissure(v):
    c = crack(v, .0006, 2)
    rubble = v.stone(.6) + .7 * delay(v.stone(.4), .09)
    return fade_out(v, c + .9 * pk(v.blow(140, 36, .55, 1180)) + .75 * boom(v, 88, 42, .7, at=.004)
                    + .8 * pk(rubble) + .75 * pk(delay(crackle(v, .16, 650, fall=.07), .012))
                    + .6 * tear(v, .26, 7200, 1000, at=.01) + .45 * blast(v, .12, 0, 700)
                    + .45 * roll(v, .9, .07, 6, 140, 460, .5), .2)


def arc_detonate(v):
    return fade_out(v, crack(v, .0005, 3) + .95 * pk(crackle(v, .12, 800, at=.0005, fall=.05))
                    + .75 * tear(v, .24, 8000, 1100) + .5 * blast(v, .08, 0, 1000)
                    + .65 * boom(v, 120, 52, .3, at=.002) + .4 * arc(v, .18, 3000)
                    + .3 * roll(v, .5, .04, 4, 170, 560, .55), .25)


def palm_release(v):
    plasma = v.air(600, 3600, .32, .04, .9)
    return (pk(v.blow(188, 54, .32, 1520)) + .62 * crack(v, .0005, 2) + .75 * pk(plasma)
            + .6 * boom(v, 110, 48, .3, at=.003) + .75 * pk(crackle(v, .14, 600, at=.002, fall=.07))
            + .45 * arc(v, .3, 2500) + .4 * blast(v, .09, 0, 1100))


def overload_pull(v):
    # The arena's air is dragged inward toward him: collapsing band, rising sub, quickening
    # reverse crackle, and an abrupt dead stop.
    L = .9
    end = .84
    t = v.t
    gate = np.where(t <= end, 1., np.exp(-(t - end) / .01))
    grow = np.clip(t / end, 0, 1)
    sub = whine(v, 34, 92, end) * grow ** 1.6 * gate
    grit = reverse(v, crackle(v, .7, 360, cluster=1.3, fall=.45), end) * gate
    return (pk(suck(v, L, end, 8000, 220)) + .8 * pk(sub) + .55 * pk(grit)
            + .38 * hum(v, 58, 4.5, 0, end * .9, 3., edge=.6) * grow ** 2 * gate
            + .4 * reverse(v, tear(v, .4, 8000, 900), end) * gate)


def finisher(v):
    c = crack(v, .0006, 3)
    blade = pk(v.cut(1720, .42, .4))
    blast_ = (pk(v.plate(264, .7)) * .45 + .75 * boom(v, 96, 38, 1.0, at=.04, rise=.004)
              + .85 * tear(v, .45, 8800, 900, at=.035) + .5 * blast(v, .14, .035, 800))
    rip = pk(crackle(v, .22, 650, at=.0005, fall=.09))
    return fade_out(v, c + .65 * blade + .8 * rip + blast_ + .55 * roll(v, 1.6, .1, 9, 140, 500, .55)
                    + .4 * pk(slap(v, rip, ((.1, .5, 2800), (.19, .32, 1700), (.31, .22, 950)))), .2)


def blink(v):
    t = v.t
    zip_ = v.air(1100, 7200, .15, .1, 2.1)
    drop = v.sweep(1500, 480, .11) * decay(t, .15)
    return pk(zip_) + .4 * pk(drop) + .4 * pk(crackle(v, .05, 700, width=(.00006, .0002)))


def mantle(v):
    t = v.t
    L = .66
    swell = attack(t, L * .45) * decay(np.maximum(0, t - L * .45), L * .5)
    return (.65 * hum(v, 118, 3.5, 0, .2, L, edge=.7) * swell + .8 * pk(v.air(500, 3600, L, .4))
            + .55 * corona(v, 118, 4200, 90, L) * swell + .6 * delay(arc(v, .3, 2700), .3)
            + .45 * delay(boom(v, 120, 55, .28), .3) + .35 * delay(crackle(v, .2, 400, fall=.12), .3))


def redline_guard(v):
    return (.8 * pk(v.plate(530, .36)) + .6 * tamahagane(v, 1180, .3, .9) + .55 * pk(v.knock(720, .06))
            + .75 * arc(v, .26, 2600) + .6 * pk(v.thump(180, 64, .2)) + .35 * blast(v, .05, 0, 1300))


def charge_palm(v):
    t = v.t
    rise = attack(t, .34) * decay(np.maximum(0, t - .34), .08)
    converge = reverse(v, crackle(v, .34, 320, cluster=1.3, fall=.2), .36)
    return (.7 * pk(whine(v, 280, 1150, .34)) * rise + .55 * hum(v, 141, 3, 0, .3, .42, edge=.6) * rise
            + .55 * corona(v, 141, 4400, 80, .42) * rise + .6 * pk(converge) + .3 * pk(v.air(1540, 3900, .4, .6)))


def arc_slice(v):
    return (.4 * crack(v, .0003, 1) + vacuum_shear(v, .3, 8600, 1500) + .45 * tamahagane(v, 1670, .26, .9)
            + .6 * arc(v, .18, 3200))


def arc_wheel(v):
    t = v.t
    spin = (.5 + .5 * np.cos(TAU * 17 * t)) ** 2
    return (pk(v.air(700, 3300, .27, .3)) * (.4 + .6 * spin) + .65 * arc(v, .24, 2800) * (.3 + .7 * spin)
            + .3 * pk(v.chain(.2)))


def mark_static(v):
    t = v.t
    shape = attack(t, .015) * decay(np.maximum(0, t - .12), .1)
    return (pk(crackle(v, .22, 320, width=(.00006, .00025), cluster=1.)) + .45 * hum(v, 175, 3, 0, .015, 1., edge=.9) * shape
            + .55 * corona(v, 175, 4400, 100, .24) * shape + .25 * tamahagane(v, 1830, .1, .58))


def anchor(v):
    return (plunge(v, 0, 465, 1.) + .55 * arc(v, .2, 2800) + .3 * pk(v.grains(.2, 130, 1400, .01)))


def tether(v):
    t = v.t
    taut = whine(v, 520, 1350, .3) * attack(t, .03) * decay(t, .35)
    return (pk(v.chain(.24)) + .7 * pk(v.air(640, 2610, .35, .12)) + .45 * pk(taut)
            + .35 * arc(v, .3, 2400))


def air_shear(v):
    return vacuum_shear(v, .31, 7600, 900, .3) + .4 * pk(v.sweep(560, 245, .21) * decay(v.t, .29))


def ground_scrape(v):
    return pk(v.air(1580, 470, .24, .09)) + .65 * pk(v.grains(.22, 140, 830, .016)) + .2 * pk(v.grains(.2, 90, 2400, .004))


def ascension(v):
    # Phase 3 storm-break: four bolts spiral in, each brighter, then the sky drops.
    L = 1.9
    t = v.t
    y = np.zeros_like(t)
    for i, (at, p, b) in enumerate(((0, .78, .95), (.15, .82, 1.0), (.32, .88, 1.06), (.52, 1., 1.12))):
        y += (.75 + .08 * i) * bolt(v, at, p, .9, b)
    spiral = v.air(400, 4200, .55, .7, 1.4) * (.55 + .45 * np.cos(TAU * (6 * t + 9 * t * t)))
    drop = boom(v, 82, 34, 1.1, at=.55, rise=.01, push=2.)
    return fade_out(v, crack(v) + .8 * pk(y) + .35 * pk(spiral) + .75 * drop
                    + .6 * roll(v, L, .6, 10, 140, 480, .5) + .4 * pk(slap(v, y, ((.11, .5, 2600), (.23, .3, 1400)))), .2)


def bolt_volley(v):
    # Final Overload release: five bolts land as one orchestrated barrage.
    L = 1.7
    y = np.zeros_like(v.t)
    for at, p, b in ((0, .9, 1.0), (.045, .7, 1.08), (.095, .74, .94), (.15, .8, 1.12), (.21, 1., .9)):
        y += bolt(v, at, p, .85, b)
    mass = boom(v, 88, 36, 1.0, at=.21, rise=.008, push=2.1)
    return fade_out(v, crack(v) + .85 * pk(y) + .75 * mass + .62 * roll(v, L, .25, 10, 140, 480, .5)
                    + .4 * pk(slap(v, y, ((.1, .5, 2800), (.2, .32, 1600), (.33, .2, 900)))), .2)


def zenith(v):
    # ZenithGuillotine: the column falls like a blade and splits the floor.
    fall = v.air(9000, 900, .14, .05, 1.7)
    edge = tamahagane(v, 1290, .5, 1.05, .2)
    floor = boom(v, 96, 40, .8, at=.09, rise=.003, push=2.)
    return fade_out(v, .7 * crack(v, .0004, 2) + .8 * pk(fall) + .55 * edge + .85 * delay(bolt(v, 0, 1., .8, 1.), .09)
                    + .7 * floor + .6 * pk(delay(v.stone(.45), .09)) + .45 * roll(v, 1.0, .14, 6, 140, 480, .5), .22)


def drag(v):
    # FulminationDrag: the tip furrows stone, throwing grinding sparks and a live arc.
    t = v.t
    L = .7
    shape = attack(t, .06) * decay(np.maximum(0, t - .45), .22)
    screech = np.sin(phase((2350 + 1100 * biquad(v.rng.standard_normal(t.size), "lp", 30)) * v.pitch))
    grind = v.grains(L, 260, 900, .012) + .8 * v.grains(L, 200, 480, .025)
    return (pk(grind) * shape + .1 * pk(screech) * shape + .5 * pk(crackle(v, L, 300, cluster=1., fall=L)) * shape
            + .45 * arc(v, L, 2600) * shape + .45 * pk(v.noise("lp", 260)) * shape + .3 * pk(v.noise("bp", 700, .6)) * shape)


def mirage_sever(v):
    y = np.zeros_like(v.t)
    for at, g, hz in ((0, .85, 1820), (.07, .9, 1610), (.15, 1., 1420)):
        cut = .4 * crack(v, .0003, 1) + vacuum_shear(v, .2, 8600, 1500) + .45 * tamahagane(v, hz, .2, .9)
        y += g * delay(cut, at)
    return pk(y) + .6 * boom(v, 130, 50, .3, at=.2, rise=.004) + .35 * delay(arc(v, .25, 3000), .15)


def cage_lock(v):
    y = sum(plunge(v, at, hz, p) for at, hz, p in ((0, 470, .9), (.045, 520, .85), (.095, 445, .9), (.15, 495, 1.)))
    t = v.t
    lock = hum(v, 110, 4., .17, .05, .4, edge=.8) * (.7 + .3 * np.cos(TAU * 12 * t))
    return (pk(y) + .45 * lock + .45 * delay(arc(v, .4, 2500), .15)
            + .3 * corona(v, 110, 4400, 70, .6) * env(v, .17, .05, .4))


def sheathe(v):
    # Noto: koiguchi click at the cue, habaki seats a breath later, the tsuba rings.
    click = pk(v.knock(1350, .04)) + .6 * pk(v.knock(620, .06)) + .3 * nwave(v, .00015)
    seat = delay(.6 * pk(v.knock(980, .035)), .019)
    ring = v.steel(2900, .26, .6) + .5 * v.steel(2900 * 1.007, .2, .6)
    return fade_out(v, click + seat + .35 * pk(delay(ring, .019)) + .2 * pk(v.band(3800, .05)), .25)


def distant_thunder(v):
    # Far strike: air has eaten the crack; a muffled rip, then long irregular rolling.
    L = v.length
    first = .04 + .08 * v.rng.random()
    rip = biquad(crackle(v, .5, 140, at=first, width=(.0018, .006), fall=.3), "lp", 900)
    main = boom(v, 68, 38, L * .35, at=first + .03, rise=.05, push=1.3)
    tail = roll(v, L * .92, first + .05, 13, 120, 330, .35, .7)
    swell2 = roll(v, L * .55, first + L * (.3 + .12 * v.rng.random()), 6, 110, 300, .3, .6)
    echo = slap(v, rip, ((.21, .5, 700), (.47, .35, 500), (.9, .25, 380)))
    return fade_out(v, .45 * pk(rip) + .6 * main + 1.0 * tail + .55 * swell2 + .3 * pk(echo), .3)


RAIKON_ROWS = (
    ("boss_phase_shift", 1, -1.5, 1.60, TONAL_SWELL, phase_shift),
    ("boss_raikon_thunder_strike", 3, -1, 1.85, HIT, thunder_strike),
    ("boss_raikon_swing", 3, -3.5, .34, SWELL, swing),
    ("boss_raikon_spark", 3, -5, .20, HIT, spark),

    # Raikon: three-colour telegraphs
    ("boss_raikon_tell_steel", 2, -6, .19, HIT, tell_steel),
    ("boss_raikon_tell_eye", 1, -5.5, .24, SWELL, tell_eye),
    ("boss_raikon_tell_aura", 1, -6, .25, SWELL, tell_aura),
    # charges and static
    ("boss_raikon_charge_blade", 2, -6.5, .29, SWELL, charge_blade),
    ("boss_raikon_boot_static", 2, -7, .24, SWELL, boot_static),
    ("boss_raikon_blade_static", 2, -7, .32, SWELL, blade_static),
    ("boss_raikon_blade_arc", 2, -4.8, .26, HIT, blade_arc),
    ("boss_raikon_blade_ignite", 1, -1.5, 1.10, HIT, blade_ignite),
    ("boss_raikon_cloud_gather", 2, -6, .95, SWELL, cloud_gather),
    ("boss_raikon_charge_palm", 1, -5.5, .42, SWELL, charge_palm),
    ("boss_raikon_mark_static", 1, -6.2, .24, SWELL, mark_static),
    ("boss_raikon_mantle", 1, -3.3, .66, SWELL, mantle),
    ("boss_raikon_overload_pull", 1, -5.5, .90, SWELL, overload_pull),
    # discharges and strikes
    ("boss_raikon_ground_wave", 2, -2.8, .48, SWELL, ground_wave),
    ("boss_raikon_slam_fissure", 2, -1.6, .90, HIT, slam_fissure),
    ("boss_raikon_arc_detonate", 2, -2.2, .50, HIT, arc_detonate),
    ("boss_raikon_palm_release", 1, -2, .42, HIT, palm_release),
    ("boss_raikon_sky_bolt", 2, -1.6, .80, HIT, sky_bolt),
    ("boss_raikon_ascension", 1, -.8, 1.90, HIT, ascension),
    ("boss_raikon_bolt_volley", 1, -.8, 1.70, HIT, bolt_volley),
    ("boss_raikon_zenith", 1, -1.2, 1.00, HIT, zenith),
    ("boss_raikon_finisher", 1, -1, 1.60, HIT, finisher),
    # steel and martial
    ("boss_raikon_arc_slice", 2, -2.9, .30, HIT, arc_slice),
    ("boss_raikon_mirage_sever", 2, -2.4, .50, HIT, mirage_sever),
    ("boss_raikon_redline_guard", 1, -3, .38, HIT, redline_guard),
    ("boss_raikon_sheathe", 2, -4.2, .32, HIT, sheathe),
    ("boss_raikon_anchor", 1, -2.6, .31, HIT, anchor),
    ("boss_raikon_cage_lock", 1, -2.4, .60, HIT, cage_lock),
    ("boss_raikon_tether", 1, -3.4, .35, SWELL, tether),
    ("boss_raikon_arc_wheel", 1, -3.5, .27, SWELL, arc_wheel),
    ("boss_raikon_air_shear", 2, -3.3, .31, SWELL, air_shear),
    ("boss_raikon_drag", 2, -3.6, .70, SWELL, drag),
    ("boss_raikon_blink", 2, -5.2, .17, SWELL, blink),
    ("boss_raikon_ground_scrape", 1, -5.4, .24, SWELL, ground_scrape),
)

# Ambience/amb_thunder_distant_01.wav and _02.wav: mono, longer than the 2.4 s
# combat limit (SfxBankTests allows amb_ clips up to 10.5 s).
AMB_THUNDER_ROWS = (
    ("amb_thunder_distant", 2, -2.5, 6.5, SWELL, distant_thunder),
)
