"""Melee contact layers. Source offsets trim the lead-ins of the project's
screened takes. The gameplay event is always the first sample of the strike.
"""
from pathlib import Path

import numpy as np
from scipy.io import wavfile
from scipy.signal import fftconvolve, resample_poly

from dsp_core import RATE, attack, biquad, decay, delay


TAKES = Path(__file__).with_name("takes")


def layer(v, name, start_ms, speed, sustain, low=90, high=11000):
    """Pitch and damp a piece of foley, with gain relative to its own peak."""
    rate, raw = wavfile.read(TAKES / (name + ".wav"))
    if rate != RATE or raw.ndim != 1:
        raise ValueError(f"{name}: expected mono {RATE} Hz")
    source = raw[round(start_ms * RATE / 1000):].astype(float)
    pitched = resample_poly(source, 100, round(100 * speed * v.pitch))
    y = np.zeros_like(v.t)
    count = min(len(y), len(pitched))
    y[:count] = pitched[:count]
    y = biquad(biquad(y, "hp", low), "lp", high)
    y *= attack(v.t, .00035) * decay(v.t, sustain)
    return y / np.max(np.abs(y))


def reflections(v, dry, level, length):
    """A few milliseconds of open space before a short, diffuse return."""
    ir = v.rng.standard_normal(round(length * RATE))
    ir *= decay(np.arange(len(ir)) / RATE, length)
    ir /= np.linalg.norm(ir)
    wet = fftconvolve(dry, ir)[:len(dry)]
    return dry + level * delay(biquad(biquad(wet, "hp", 240), "lp", 4700), .018)


def strike(v, mass=1, snap=1800):
    """First compression, leather snap, then the weight behind the contact."""
    speed = v.rng.uniform(.94, 1.06) / mass
    skin = layer(v, "wpn_onikiri_hit_light_02", 0, speed, .23, 240, 6800)
    meat = layer(v, "wpn_iwakudaki_hit_blunt_01", 0, speed * 1.12, .36, 65, 1900)
    pop = v.thump(215 / mass, 77 / mass, .18 * mass)
    crack = .37 * v.band(snap, .032, .78) + .17 * v.band(3600, .015)
    dry = crack + .72 * pop + .79 * skin + delay(.86 * meat, v.rng.uniform(.003, .009))
    return reflections(v, dry, .20, .22 * mass)


def chop(v, mass=1, edge=1):
    """An edge biting into cloth and flesh. No sustained steel on a clean hit."""
    speed = v.rng.uniform(.91, 1.04) / mass
    tear = layer(v, "wpn_kagetsu_hit_light_01", 181, speed, .36, 740, 7800)
    slice_tail = layer(v, "wpn_mumei_hit_light_02", 102, speed, .46, 1200, 8400)
    cut = layer(v, "art_crimson_cut_01", 124, speed * 1.24, .40, 210, 2800)
    y = strike(v, mass, 2300 / mass) + .61 * cut
    y += edge * (.66 * tear + .54 * delay(slice_tail, v.rng.uniform(.008, .026)))
    if mass > 1:
        y += .64 * delay(layer(v, "wpn_onikiri_hit_heavy_01", 0, speed, .52, 45, 830), .012)
    return y


def wood(v, crossed=False):
    """A short shaft resonance. Two dry, slightly offset cracks on a bind."""
    y = strike(v, 1.02, 1250)
    shaft = layer(v, "wpn_mizuchi_hit_inner_02", 0, .81, .16, 260, 5200)
    if crossed:
        rebound = layer(v, "wpn_mizuchi_hit_inner_01", 0, 1.17, .085, 480, 6800)
        dry = .47 * y + 1.23 * shaft + .84 * delay(rebound, v.rng.uniform(.007, .016))
        return reflections(v, dry, .27, .18)
    return y + .86 * shaft + .28 * v.knock(420, .069)


def bind(v, speed=1, sustain=.32):
    """Hard stop at the guard, with steel audible above the low crack."""
    stop = layer(v, "def_guard_break_foe_01", 124, speed, sustain, 85, 3600)
    steel = layer(v, "def_counter_catch_01", 143, speed * .82, sustain, 540, 7500)
    return .66 * strike(v, 1.04, 2550) + .69 * stop + 1.06 * steel


def parry(v, perfect=False):
    # A fast outward scrape separates the player's deflection from a block.
    speed = v.rng.uniform(.89, 1.03)
    edge = layer(v, "def_parry_perfect_01", 29, speed, .88, 780, 7200)
    release = layer(v, "def_counter_catch_02", 74, speed, .91, 1600, 8000)
    y = bind(v, speed) + .73 * edge + .62 * delay(release, v.rng.uniform(.005, .019))
    if perfect:
        # The reward interval blooms behind the hit, with no bell attack.
        shine = layer(v, "def_parry_perfect_02", 28, 1.07, 1.6, 1200, 8500)
        notes = .076 * v.bell(86, .62) + .055 * delay(v.bell(93, .58), .028)
        y += delay(.77 * shine, .034) + attack(v.t, .065) * notes
        y += .58 * delay(v.thump(137, 51, .29), .006)
    # Put the peak on the initial guard knock so the bright edge has headroom.
    return 1.15 * v.knock(480, .012) + reflections(v, biquad(y, "lp", 8800), .29, .42 if perfect else .32)


def foe_parry(v):
    grind = layer(v, "def_guard_break_foe_02", 34, .86, .42, 225, 4600)
    iron = layer(v, "wpn_shizuka_silent_cut_big_01", 0, .51, .40, 580, 5100)
    return reflections(v, bind(v, .76) + .62 * delay(grind, .008) + .73 * iron, .22, .29)


def clash(v):
    # A second, lower collision as the blades recoil against one another.
    rebound = layer(v, "wpn_onikiri_guard_crush_02", 296, .82, .65, 450)
    iron = layer(v, "def_sword_break_01", 60, .74, .84, 390)
    weight = layer(v, "wpn_iwakudaki_hit_blunt_02", 0, .89, .55, 50, 1250)
    scrape = layer(v, "art_requiem_clone_cut_02", 34, .77, .65, 600, 7100)
    dry = (bind(v, .91) + iron + .72 * delay(weight, .006) + .61 * delay(scrape, .007)
           + .69 * delay(rebound, v.rng.uniform(.016, .026)))
    return 1.15 * v.knock(480, .012) + reflections(v, dry, .33, .36)
