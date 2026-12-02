"""Kuroe (Act I sub-boss — Censor of the Order) procedural combat SFX.

Soundscape pillars:
  1. Giant Calligraphy Brush: fibrous horsehair bristle whip/drag, lacquered
     bamboo shaft & metal ferrule knock, and wet-tip sumi ink snap.
  2. Heavy Viscous Sumi Ink: dark, low-mid resonant fluid formants, wet slap
     thuds, and downward-slumping multi-droplet splatter tails (distinct from
     Mizuchi's bright upward-chirping water).
  3. Censor Seal & Redaction Bolt: carved soapstone/bronze hanko seal stamp,
     solemn court-censor chime, and Phase 2 Raikon-taught crimson-ink lightning.
"""
import numpy as np

from dsp_core import RATE, TAU, attack, biquad, decay, delay, phase

# Articulation flags matching bank.py: (align first contact, lock pitch)
HIT = (True, False)
SWELL = (False, False)


# ---------------------------------------------------------------------------
# Kuroe synthesis primitives
# ---------------------------------------------------------------------------

def bamboo_shaft(v, hz=420.0, length=0.095):
    """Lacquered bamboo brush-staff and stepped bronze ferrule transient."""
    t = v.t
    p = TAU * hz * v.pitch * t
    # Hollow cylindrical wood modes with fast upper-mode damping.
    wood = (
        np.sin(p + 0.55) * decay(t, length)
        + 0.58 * np.sin(p * 1.63 + 0.35) * decay(t, length * 0.68)
        + 0.36 * np.sin(p * 2.74 + 0.80) * decay(t, length * 0.42)
        + 0.20 * np.sin(p * 4.12 + 0.20) * decay(t, length * 0.25)
    )
    ferrule = 0.22 * v.steel(hz * 3.35, length * 0.48, hardness=0.58)
    click = 0.34 * v.band(1950, 0.018, 1.35)
    return wood + ferrule + click


def bristle_drag(v, start_hz, end_hz, length, rise=0.075, q=1.55):
    """Textured horsehair bristle whip and fibrous parchment/air friction."""
    t = v.t
    core = v.air(start_hz, end_hz, length, rise, q)
    # Upper fibrous sheen with rapid irregular bristle-bundle flutter.
    flutter_rate = v.rng.uniform(42.0, 62.0)
    flutter = 0.72 + 0.28 * np.cos(TAU * flutter_rate * t + v.rng.uniform(0, TAU))
    fibres = v.air(start_hz * 1.65, end_hz * 1.45, length * 0.90, rise * 0.9, 2.0) * flutter
    # Fine dry-brush (kasure) grain texture along the stroke.
    grains = v.grains(length * 0.85, 185, 0.5 * (start_hz + end_hz) * 0.95, 0.0055)
    return 0.86 * core + 0.44 * fibres + 0.38 * grains


def ink_whip_snap(v, start_hz=1550.0, end_hz=360.0, length=0.065):
    """Wet calligraphy nib snapping saturated sumi ink off at peak velocity."""
    t = v.t
    snap = np.sin(phase(
        (end_hz + (start_hz - end_hz) * np.exp(-t / 0.009)) * v.pitch
    ) + 0.45) * decay(t, length)
    tear = 0.55 * v.band(2650, 0.024, 1.35)
    return 0.75 * snap + tear


def viscous_body(v, length, bass_start=205.0, bass_end=58.0):
    """Dark, thick resonant sumi-ink fluid mass (low-mid formants, no bright water)."""
    t = v.t
    # Undulating viscous liquid slap in the dark 220-680 Hz band.
    wobble = 0.68 + 0.32 * np.cos(TAU * v.rng.uniform(14.0, 21.0) * t + 0.5)
    dark_slosh = v.band(380, length * 0.78, 1.15) * wobble
    mid_slap = v.band(740, length * 0.52, 0.95)
    thud = v.thump(bass_start, bass_end, length * 0.68)
    return 0.82 * thud + 0.76 * dark_slosh + 0.52 * mid_slap


def ink_droplets(v, length, count=7, spread=0.72, dark=1.0):
    """Multi-droplet viscous splatter tail: downward-slumping wet contacts."""
    t = v.t
    y = np.zeros_like(t)
    # Cluster early heavy blobs then sparser trailing drops.
    offsets = np.sort(v.rng.uniform(0.012, spread, count) ** 1.15) * length
    for idx, at in enumerate(offsets):
        hz = v.rng.uniform(360.0, 920.0) * dark
        dur = v.rng.uniform(0.030, 0.058)
        # Heavy ink blobs slump downward in pitch on impact, unlike rising water bubbles.
        blob = (
            v.sweep(hz, hz * 0.40, dur * 0.78, bend=0.65)
            * attack(t, 0.0022)
            * decay(t, dur)
        )
        wet_tick = 0.38 * v.band(hz * 2.1, 0.011, 1.8)
        gain = (0.58 if idx < 2 else 0.42) * (1.0 - 0.55 * (at / max(length, 1e-4)))
        y += gain * delay(blob + wet_tick, at)
    return y


def sumi_ink(v, length, count=7, spread=0.74, dark=1.0):
    """Full heavy viscous sumi-ink impact and splatter."""
    return viscous_body(v, length) + 0.92 * ink_droplets(v, length, count, spread, dark)


def stone_seal_stamp(v, length=0.13):
    """Carved soapstone/bronze hanko seal stamping onto scroll and stone."""
    t = v.t
    # Immediate dense stone-on-block impact (consistent sample-0 onset).
    impact = v.thump(290, 86, length * 0.60)
    carved = v.knock(720, length * 0.44)
    mineral = 0.64 * v.band(2450, 0.024, 1.35) + 0.36 * v.band(4300, 0.014, 1.6)
    # Short resonant stone body ring.
    stone_mode = 0.36 * np.sin(TAU * 465 * v.pitch * t + 0.6) * decay(t, length * 0.72)
    return 0.78 * impact + 0.68 * carved + mineral + stone_mode


def censor_chime(v, length=0.28):
    """Solemn court-censor bronze bell interval (D4 + A4 with warm bronze overtones)."""
    root = v.bell(62, length)
    fifth = 0.54 * delay(v.bell(69, length * 0.78), 0.024)
    bronze = 0.38 * v.steel(1180, length * 0.60, hardness=0.62)
    return root + fifth + bronze


def crimson_arc(v, length=0.24):
    """Sub-boss Raikon-taught crimson static threaded inside wet sumi ink."""
    t = v.t
    # Crisp high-voltage plasma snap + tearing mid-presence discharge.
    crack = 1.15 * v.spark(0.026, 5600) + 0.92 * v.band(3200, 0.058, 1.15)
    arc = 1.18 * v.electric(length)
    sizzle = 0.58 * v.grains(length * 0.94, 165, 4200, 0.006) * decay(t, length)
    return crack + arc + sizzle


# ---------------------------------------------------------------------------
# Individual Kuroe ability recipes
# ---------------------------------------------------------------------------

def _tell_seal(v):
    """Carved stone/bronze seal stamp + solemn censor chime + single ink bead."""
    stamp = 0.76 * stone_seal_stamp(v, 0.12)
    chime = 1.05 * delay(censor_chime(v, 0.29), 0.008)
    bead = 0.32 * delay(
        v.sweep(640, 290, 0.036, 0.65) * attack(v.t, 0.002) * decay(v.t, 0.045),
        0.095,
    )
    paper = 0.30 * v.air(2600, 1250, 0.14, 0.05, 1.7)
    return stamp + chime + bead + paper


def _brush_down(v):
    """Downward kesa-uchi brush cut / low floor sweep: shaft snap + bristle drag + ink fling."""
    onset = 0.82 * bamboo_shaft(v, 440, 0.085) + 0.68 * ink_whip_snap(v, 1620, 360, 0.055)
    drag = 0.95 * bristle_drag(v, 3550, 490, 0.28, rise=0.055, q=1.5)
    fling = 0.84 * delay(sumi_ink(v, 0.22, count=6, spread=0.72, dark=0.95), 0.052)
    return onset + drag + fling


def _brush_up(v):
    """Rising gyaku-kesa brush cut: crisp upward bristle flick + rising ink spray."""
    onset = 0.72 * bamboo_shaft(v, 520, 0.072) + 0.76 * ink_whip_snap(v, 1950, 580, 0.048)
    drag = 0.95 * bristle_drag(v, 680, 3950, 0.27, rise=0.085, q=1.55)
    # Bright rising bristle-tip whip at peak velocity so the upward motion reads clearly.
    tip_flick = 0.64 * delay(v.air(1850, 4400, 0.15, 0.06, 1.65), 0.042)
    spray = 0.78 * delay(sumi_ink(v, 0.20, count=6, spread=0.68, dark=1.08), 0.045)
    return onset + drag + tip_flick + spray


def _ink_cut(v):
    """Censure Ichimonji execution & Phase 2 ink-blade eruption: decisive seal-slash."""
    onset = (
        0.85 * bamboo_shaft(v, 385, 0.105)
        + 0.72 * stone_seal_stamp(v, 0.085)
        + 0.78 * ink_whip_snap(v, 2150, 420, 0.062)
    )
    stroke = 0.94 * bristle_drag(v, 4150, 510, 0.30, rise=0.040, q=1.45)
    ink_burst = 0.96 * delay(sumi_ink(v, 0.29, count=8, spread=0.78, dark=0.92), 0.036)
    seal_ring = 0.32 * delay(v.plate(340, 0.24, buckle=0.14), 0.015)
    return onset + stroke + ink_burst + seal_ring


def _ink_slam(v):
    """Shomen-uchi overhead brush smash: heavy wet thud + splash crown + puddle blades."""
    impact = (
        1.12 * v.blow(148, 38, 0.44, 1180)
        + 0.78 * bamboo_shaft(v, 320, 0.12)
        + 0.56 * ink_whip_snap(v, 1780, 380, 0.055)
        + 0.48 * v.rumble(0.46)
    )
    crown = 1.24 * sumi_ink(v, 0.44, count=9, spread=0.76, dark=0.92)
    erupt = 0.78 * delay(sumi_ink(v, 0.35, count=8, spread=0.74, dark=0.98), 0.095)
    return impact + crown + erupt


def _charge_ink(v):
    """Viscous sumi ink soaking inward into the brush bristles before heavy abilities."""
    t = v.t
    # Dark upward-pulling viscous liquid formant + saturated bristle squelch.
    pull = v.air(240, 960, 0.42, rise=0.58, q=1.45)
    soak = v.rise(
        0.65 * v.noise("bp", 480, 1.1) * (0.65 + 0.35 * np.cos(TAU * 13.0 * t))
        + 0.45 * v.grains(0.40, 115, 1380, 0.012),
        0.41,
    )
    drops = 0.62 * delay(ink_droplets(v, 0.32, count=5, spread=0.70, dark=0.85), 0.06)
    glint = 0.22 * v.rise(v.steel(1320, 0.36, hardness=0.48), 0.38)
    return 0.85 * pull + 0.78 * soak + drops + glint


def _ink_wave(v):
    """Bokuseki Wave crescent launch: sweeping ink sheet + rolling bristle whoosh."""
    t = v.t
    arc_low = v.air(360, 1850, 0.41, rise=0.18, q=1.55)
    arc_high = 0.56 * v.air(2450, 740, 0.36, rise=0.14, q=1.75)
    # Resonant flying-crescent core hum.
    crescent = (
        0.42 * v.sweep(235, 510, 0.28, bend=0.72)
        * attack(t, 0.024)
        * decay(t, 0.36)
    )
    shed = 0.82 * delay(sumi_ink(v, 0.32, count=7, spread=0.75, dark=0.94), 0.045)
    return 0.90 * arc_low + arc_high + crescent + shed


def _ink_splat(v):
    """Bokuseki Wave impact: immediate wet pressure slap + heavy multi-droplet splatter."""
    slap = (
        0.86 * v.thump(230, 62, 0.20)
        + 0.62 * bamboo_shaft(v, 465, 0.065)
        + 0.72 * ink_whip_snap(v, 1650, 340, 0.050)
    )
    splatter = 1.38 * sumi_ink(v, 0.30, count=9, spread=0.78, dark=0.94)
    return slap + splatter


def _redaction_bolt(v):
    """Thunder Redaction (Phase 2): iron censor seal stamp + crimson lightning + ink eruption."""
    # <3 ms iron gavel + supersonic crimson plasma crack.
    seal_gavel = (
        0.74 * stone_seal_stamp(v, 0.14)
        + 1.05 * delay(v.plate(252, 0.40, buckle=0.18), 0.004)
        + 1.15 * crimson_arc(v, 0.30)
    )
    # Chest-punching sub-boss thunder pressure wave right behind the gavel crack.
    thunder_body = (
        1.25 * delay(v.thump(144, 38, 0.54), 0.007)
        + 0.88 * delay(v.rumble(0.60), 0.008)
        + 0.56 * delay(v.thump(86, 36, 0.42), 0.115)
    )
    # Explosive sumi puddle eruption + shredded paper-slip flutter.
    ink_erupt = 1.32 * delay(sumi_ink(v, 0.50, count=10, spread=0.78, dark=0.92), 0.030)
    paper_shred = 0.78 * delay(v.grains(0.38, 145, 3150, 0.007), 0.052)
    return seal_gavel + thunder_body + ink_erupt + paper_shred


# ---------------------------------------------------------------------------
# Exported manifest rows for bank.py (Boss folder)
# Tuple format: (key, variants, db, seconds, articulation, recipe)
# ---------------------------------------------------------------------------

KUROE_ROWS = (
    ("boss_kuroe_tell_seal", 2, -5.6, .32, HIT, _tell_seal),
    ("boss_kuroe_brush_down", 2, -2.9, .34, HIT, _brush_down),
    ("boss_kuroe_brush_up", 2, -3.0, .30, HIT, _brush_up),
    ("boss_kuroe_ink_cut", 2, -2.4, .40, HIT, _ink_cut),
    ("boss_kuroe_ink_slam", 2, -1.6, .56, HIT, _ink_slam),
    ("boss_kuroe_charge_ink", 2, -6.0, .44, SWELL, _charge_ink),
    ("boss_kuroe_ink_wave", 2, -3.3, .44, SWELL, _ink_wave),
    ("boss_kuroe_ink_splat", 2, -2.7, .32, HIT, _ink_splat),
    ("boss_kuroe_redaction_bolt", 2, -1.5, .68, HIT, _redaction_bolt),
)
