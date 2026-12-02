"""Hisame (Act I Sub-Boss III — the Rain Courier) combat SFX recipes.

Soundscape identity:
- Iron-ribbed tessen war fans: cascaded steel-rib snap, rivet lock, taut oiled-silk/paper
  snap, and razor-thin high-velocity air slices.
- Cold rain & storm cleave: high-density crystalline rain-sheet shimmer and fine droplets
  (cleanly distinct from Garan's low gravel and Kuroe's thick viscous ink).
- Mist veil, Kocho butterfly vault & atemi: breathy cold-vapor hiss with frosty shimmer,
  and a dense folded-iron tessen rib strike on atemi.
"""
import numpy as np

from dsp_core import RATE, TAU, attack, biquad, decay, delay, phase


# (align first contact, lock pitch) — matches bank.py
HIT = (True, False)
SWELL = (False, False)


def tessen_ribs(v, length, spread=1.0, brightness=1.0):
    """Iron-ribbed war fan snapping open: pivot click, cascaded steel ribs,
    rivet lock, taut oiled-silk snap, and a razor-thin high-velocity air slice.
    """
    t = v.t
    # Immediate iron pivot & outer-guard click at t=0 for crisp HIT onset
    onset = (.72 * v.knock(980, .036)
             + .34 * v.spark(.017, 6800)
             + .56 * v.steel(1540, .072, .95 * brightness))

    # Five thin steel ribs fanning out rapidly, ending on a crisp iron rivet lock
    rib_specs = (
        (1180, .64, .005),
        (1470, .60, .012),
        (1810, .56, .020),
        (2190, .50, .029),
        (2620, .44, .038),
    )
    ribs = np.zeros_like(t)
    for hz, gain, at in rib_specs:
        ribs += gain * delay(v.steel(hz, .065, .88 * brightness), at * spread)

    # Rivet lock clack + taut oiled-washi / silk pleat snap
    lock_at = .040 * spread
    silk_snap = delay(.76 * v.band(2950, .038, 1.45) + .52 * v.band(5400, .024, 1.85), .026 * spread)
    rivet_lock = delay(.60 * v.knock(1420, .030) + .32 * v.spark(.015, 7200), lock_at)

    # Razor-thin high-velocity air slice trailing the open fan
    slice_air = delay(v.air(6500, 1900, max(.09, length * .76), .055, 2.25), .028 * spread)

    return onset + ribs + silk_snap + rivet_lock + .80 * slice_air


def cold_rain(v, length, density=220, shimmer=1.0, soft_onset=False):
    """High-density crystalline rain-sheet shimmer and fine cold droplets."""
    t = v.t
    grain_env = attack(t, .012) if soft_onset else 1.0
    sheet = (.58 * v.air(2500, 6300, length, .07, 1.35)
             + .68 * grain_env * v.grains(length, density, 5450, .0042)
             + .48 * shimmer * grain_env * v.grains(length * .90, density * .72, 7650, .0031))

    # Fine crystalline water droplets (bright, short, cold pings)
    drops = np.zeros_like(t)
    for at, hz in ((.02, 1620), (.08, 2240), (.16, 1890), (.27, 2760), (.41, 2080)):
        dur = min(.048, length * .19)
        ping = v.sweep(hz, hz * 1.65, dur, .6) * attack(t, .0015) * decay(t, dur)
        drops += .28 * shimmer * delay(ping, length * at)

    return sheet + drops


def cold_mist(v, length, high=3700, low=960, frost=0.35):
    """Breathy sinking cold-vapor hiss with subtle frosty upper shimmer."""
    t = v.t
    vapor = v.air(high, low, length, .13, .95)
    raw = biquad(v.rng.standard_normal(t.size), "hp", 4700 * v.pitch)
    raw /= np.sqrt(np.mean(raw * raw))
    frost_hiss = raw * attack(t, length * .11) * decay(np.maximum(0, t - length * .11), length * .78)
    shimmer = frost * attack(t, .012) * v.grains(length * .86, 135, 6250, .0048)
    return .78 * vapor + .34 * frost_hiss + shimmer


def _tell_fan(v):
    # Glint tell: crisp steel-rib pivot flick + bright iron shimmer + cold crystalline bell
    return (.86 * v.steel(2040, .21, .72, .24)
            + .48 * v.knock(1360, .034)
            + .24 * v.spark(.016, 7400)
            + .58 * delay(v.bell(88, .19), .028))


def _mist_static(v):
    # Crouch static before Lightning Cut & Inazuma Step: cold mist laced with needle-thin crimson sparks
    t = v.t
    p = phase((2150 + 950 * np.exp(-t / .028)) * v.pitch)
    needle_arc = np.sin(p + 1.9 * np.sin(1.47 * p) * decay(t, .18)) * attack(t, .035) * decay(t, .22)
    return (.58 * cold_mist(v, .24, 3400, 1450, .25)
            + .64 * attack(t, .014) * v.grains(.23, 175, 4950, .0045)
            + .42 * needle_arc)


def _mist_burst(v):
    # Smoke bomb detonation & Kocho landing: soft pressure-pop into cold sinking mist + rain needles
    pop = .52 * v.thump(210, 68, .095) * attack(v.t, .008) + .46 * attack(v.t, .008) * v.band(620, .09, .85)
    return pop + .95 * delay(cold_mist(v, .33, 3100, 740, .42), .014) + .45 * delay(cold_rain(v, .28, 170, .75, soft_onset=True), .032)


def _smoke_lob(v):
    # Agile smoke-bomb throw: taut wrist-flick air arc + canister tap + sizzling burning fuse
    canister = .42 * v.knock(840, .034) * attack(v.t, .006)
    arc_air = .78 * v.air(1480, 5350, .17, .11, 1.9)
    fuse = .52 * delay(attack(v.t, .010) * v.grains(.20, 205, 6850, .0034) + .36 * v.band(5200, .15, 1.4), .022)
    return canister + arc_air + fuse


def _fan_cut(v):
    # Open-fan slash: crisp tessen rib cascade + silk snap + razor air cut + light mist edge
    return tessen_ribs(v, .27, spread=1.0, brightness=1.05) + .32 * delay(cold_mist(v, .19, 4400, 1650, .25), .045)


def _storm_fan(v):
    # Storm fan slash (Lightning Cut & Inazuma Step): fierce twin-rib snap + cold rain sheet + crimson bite
    return (tessen_ribs(v, .35, spread=.88, brightness=1.18)
            + .64 * v.steel(1860, .25, 1.05, .20)
            + .68 * delay(cold_rain(v, .31, 240, 1.05), .025)
            + .36 * delay(v.electric(.16), .035))


def _fan_wheel(v):
    # Twin-fan cross-sweep vortex: staggered dual tessen snaps braided into a whirling rain vortex
    first = tessen_ribs(v, .22, spread=.85, brightness=1.0)
    second = delay(tessen_ribs(v, .24, spread=.92, brightness=1.12), .078)
    vortex = delay(.58 * v.air(1250, 4800, .26, .16, 1.8) + .48 * cold_rain(v, .25, 210, .9), .045)
    return first + .78 * second + vortex


def _blink_mist(v):
    # Kocho butterfly vault takeoff & Inazuma mist-ghost dash: breathy cold vapor + silk-wing slip + ice shimmer
    wing = .76 * v.air(4200, 1280, .19, .14, 1.95)
    vapor = .64 * cold_mist(v, .21, 4600, 1400, .58)
    rib_whisper = .32 * delay(v.steel(2480, .09, .62), .018)
    return wing + vapor + rib_whisper


def _rain_gust(v):
    # Shigure Fan Gust projectile flight: whirling cold rain-wind crescent
    shear = .82 * v.air(920, 4850, .33, .14, 1.65)
    spin = .34 * v.sweep(640, 1380, .24, .65) * attack(v.t, .022) * decay(v.t, .28)
    return shear + spin + .76 * cold_rain(v, .31, 250, 1.1, soft_onset=True)


def _rain_cut(v):
    # Rain Gust impact: razor cold-steel cut + crystalline rain-droplet burst
    return (v.cut(2280, .23, .34)
            + .36 * v.spark(.022, 7100)
            + .88 * cold_rain(v, .24, 245, 1.15))


def _rain_cleave(v):
    # Inazuma delayed slash detonation: steel-rib snap + crimson bolt + biting storm-rain cleave burst
    lead = tessen_ribs(v, .24, spread=.80, brightness=1.15) + .88 * v.electric(.21)
    burst = (.98 * cold_rain(v, .43, 275, 1.2)
             + .88 * v.thump(158, 44, .36)
             + .68 * v.cut(1940, .34, .45)
             + .44 * cold_mist(v, .40, 3900, 920, .5))
    return lead + delay(burst, .068)


def _atemi(v):
    # Closed-fan iron-rib point strike: dense folded-iron knock + pinpoint air-jet & water-needle flick
    iron = (v.knock(680, .11)
            + .78 * v.plate(1120, .14, .08)
            + .34 * v.spark(.018, 6600)
            + .44 * v.thump(240, 92, .085))
    jet = delay(.58 * v.air(2400, 5600, .15, .06, 2.0) + .36 * cold_rain(v, .14, 180, .85), .016)
    return iron + jet


HISAME_ROWS = (
    ("boss_hisame_tell_fan", 2, -5.7, .24, HIT, _tell_fan),
    ("boss_hisame_mist_static", 1, -6.4, .25, SWELL, _mist_static),
    ("boss_hisame_mist", 2, -3.4, .36, SWELL, _mist_burst),
    ("boss_hisame_smoke_lob", 2, -4.2, .24, SWELL, _smoke_lob),
    ("boss_hisame_fan_cut", 2, -3.0, .28, HIT, _fan_cut),
    ("boss_hisame_storm_fan", 2, -2.4, .38, HIT, _storm_fan),
    ("boss_hisame_fan_wheel", 1, -3.2, .36, HIT, _fan_wheel),
    ("boss_hisame_blink_mist", 2, -5.4, .22, SWELL, _blink_mist),
    ("boss_hisame_rain_gust", 2, -3.4, .34, SWELL, _rain_gust),
    ("boss_hisame_rain_cut", 2, -2.7, .26, HIT, _rain_cut),
    ("boss_hisame_rain_cleave", 1, -1.6, .56, HIT, _rain_cleave),
    ("boss_hisame_atemi", 1, -3.0, .21, HIT, _atemi),
)
