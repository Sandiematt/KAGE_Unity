"""Physical synthesis recipes for KAGE's weapons, rage arts, defence, unarmed,
locomotion and core combat bank rows.

Exports DEFENCE_ROWS, UNARMED_ROWS, LOCOMOTION_ROWS, WEAPONS_ROWS,
RAGE_ARTS_ROWS, and CORE_ROWS in the exact (key, variants, db, seconds,
articulation, recipe) tuple format consumed by bank.py and generate_all.py.
"""
import numpy as np

from dsp_core import RATE, TAU, attack, biquad, decay, delay, phase


# (align first contact, lock pitch)
HIT = (True, False)
SWELL = (False, False)
TONAL_HIT = (True, True)
TONAL_SWELL = (False, True)


# =============================================================================
#  PHYSICAL ACOUSTIC PRIMITIVES
# =============================================================================

def transient(v, bright=4600, crisp=.55, length=.018):
    """Immediate <2.5 ms physical contact impulse so HIT clips crest naturally
    inside the 3 ms contact window without relying on extreme master gain."""
    t = v.t
    # Cosine-started impulse guarantees non-zero energy in the first 8 samples
    # while remaining free of DC offset after the 18 Hz high-pass.
    click = np.cos(TAU * (bright * .42) * v.pitch * t) * np.exp(-t / .0016)
    presence = v.band(bright, length, 1.35)
    air_bite = v.noise("hp", max(5200, bright * 1.15)) * decay(t, length * .48)
    return .52 * click + .68 * presence + crisp * air_bite


def tamahagane(v, hz, length, hardness=1.0, tension=.042, shimmer=.22):
    """Folded-steel blade modal bank with strike-tension pitch relaxation and
    longitudinal/torsional micro-beating so rings never whistle on one FFT bin."""
    t = v.t
    bend = 1.0 + tension * np.exp(-t / .019)
    base_p = phase(hz * v.pitch * bend)
    y = np.zeros_like(t)
    modes = (
        (1.00, 1.00, 1.00),
        (1.51, .76, .88),
        (2.43, .58, .74),
        (3.19, .38, .62),
        (4.28, .31, .50),
        (5.67, .21, .39),
        (7.34, .14, .30),
    )
    for i, (ratio, gain, sustain) in enumerate(modes):
        if hz * v.pitch * ratio > RATE * .44:
            continue
        phi0 = v.rng.uniform(0.0, TAU)
        sig = np.sin(base_p * ratio + phi0)
        if shimmer > 0:
            beat_hz = 3.4 + i * 1.35 + v.rng.uniform(-.35, .35)
            sig += shimmer * np.sin(base_p * ratio + TAU * beat_hz * t + phi0 * .6)
        env = decay(t, max(.025, length * sustain / (1.0 + i * .16)))
        y += gain * (hardness ** (i / 3.2)) * sig * env
    return y


def sword_parry(v, hz, length, brightness=1.15, weight=.38):
    """Two crossed steel blades: flint-spark bevel snap, dual inharmonic steel
    bars, bronze tsuba guard knock, and chest-felt parry impulse."""
    blade_a = .74 * tamahagane(v, hz, length, brightness, .048, .28)
    blade_b = .44 * tamahagane(v, hz * 1.63, length * .64, brightness * .95, .035, .22)
    sparks = .88 * transient(v, 5600, .62, .026) + .42 * v.grains(min(.16, length * .35), 135, 6400, .0045)
    tsuba = .42 * v.knock(430, .068) + weight * v.thump(168, 62, .14)
    return blade_a + blade_b + sparks + tsuba


def bevel_cut(v, hz, length, mass=.85, sharpness=1.0):
    """Razor blade parting air and target: <2 ms edge entry, fast hasuji wind
    shear, folded-steel ring, leather/cloth parting band, and firm body mass."""
    entry = .72 * transient(v, 5100 * min(1.25, sharpness), .55 * sharpness, .022)
    shear = .56 * v.air(8400, 2250, min(.16, length * .48), .016, 1.45)
    ring = .48 * tamahagane(v, hz, length * .92, 1.08 * sharpness, .038, .18)
    flesh = .44 * v.band(1480, min(.065, length * .28), .95) + .26 * v.knock(360, .055)
    body = mass * v.thump(196, 56, min(.28, length * .74))
    return entry + shear + ring + flesh + body


def koiguchi(v):
    """Authentic Japanese scabbard lock: brass habaki tick + buffalo-horn
    koiguchi snap seating into a hollow lacquered magnolia-wood (honoki) saya."""
    snap = .75 * transient(v, 4200, .38, .013)
    wood_a = .85 * v.knock(315, .085) + .62 * v.knock(790, .062)
    horn = .58 * delay(v.knock(1480, .045) + .48 * v.band(3250, .026, 1.5), .012)
    slide = .24 * v.air(3400, 1450, .048, .08, 1.7)
    return snap + wood_a + horn + slide


def ember_burst(v, length, intensity=1.0):
    """Pressurized Kagetsu/Onikiri flame ignition: roaring combustion draft,
    crackling hot charcoal sparks, and warm low-mid fire draft."""
    roar = .52 * v.air(480, 3400, length, .055, .72) + .36 * v.band(340, length * .62, .75)
    coals = .78 * v.grains(length, 185, 3150, .0075) + .46 * v.grains(length * .8, 130, 5600, .0045)
    flare = .34 * v.thump(132, 48, min(.26, length * .55))
    return intensity * (roar + coals + flare)


def plasma_arc(v, length, snap_gain=.85):
    """High-voltage Tsubame / Swallow lightning arc: supersonic spark crack,
    FM plasma tearing, gated corona sizzle, and crisp high-air ozone ticks."""
    t = v.t
    p = phase((1850 + 1650 * np.exp(-t / .018)) * v.pitch)
    arc = np.sin(p + 2.95 * np.sin(1.47 * p) * decay(t, length * .68))
    gate = .36 + .64 * (.5 + .5 * np.cos(TAU * (62 * t + 165 * t * t))) ** 4
    corona = .76 * v.grains(length, 155, 5100, .005) + .44 * v.grains(length * .75, 110, 7600, .0035)
    crack = snap_gain * transient(v, 6100, .72, .020)
    return .66 * arc * gate * decay(t, length) + corona + crack


def sky_raijin(v, length):
    """Monumental close-range sky-lightning detonation (RAIJIN):
    1) <2.5 ms supersonic N-wave shock crack + crossed twin-fang steel ring
    2) Tearing mid-band plasma channel expansion + high-voltage arc storm
    3) Controlled 34-145 Hz chest-punching shockwave (balanced so highs stay crisp)
    4) Multi-stroke secondary thunderclaps + rolling rooftop thunder tail."""
    n_wave = 1.28 * transient(v, 5800, .88, .028) + .82 * v.band(2450, .095, .9)
    fangs = .52 * tamahagane(v, 1740, .42, 1.2, .055, .26) + .38 * tamahagane(v, 2310, .34, 1.15, .05, .24)
    plasma = .92 * plasma_arc(v, .44, .45) + .58 * v.air(4800, 920, .38, .025, 1.15)
    # Primary chest shockwave + tearing low-mid thunder body
    chest = .72 * v.thump(146, 34, .68) + .54 * v.band(320, .38, .75) + .44 * v.rumble(length * .78)
    # Secondary stepped thunder strokes and rolling rooftop reflections
    stroke_2 = .58 * delay(plasma_arc(v, .28, .65) + .45 * v.band(1650, .14, .85), .088)
    stroke_3 = .42 * delay(v.thump(96, 36, .52) + .55 * v.band(580, .26, .7) + .38 * v.grains(.42, 95, 3800, .007), .21)
    tail_mod = .65 + .35 * np.sin(TAU * (5.2 * v.t + .7))
    tail = .48 * delay((v.rumble(length * .74) + .34 * v.band(240, length * .55, .65)) * tail_mod, .32)
    return n_wave + fangs + plasma + chest + stroke_2 + stroke_3 + tail


def hydro_burst(v, length, pressure=1.0):
    """Pressurized Mizuchi water lash: wet surface slap, turbulent spray sweep,
    and resonant cavitation bubble bursts."""
    t = v.t
    slap = .48 * transient(v, 3600, .42, .018) + .42 * v.band(1350, min(.09, length * .3), .9)
    spray = .58 * v.air(780, 5200, length, .05, .85)
    for at, hz in zip((.018, .062, .135, .24, .37, .52), (540, 820, 660, 1240, 960, 1480)):
        if length * at >= length * .88:
            continue
        dur = min(.082, length * .24)
        bubble = v.sweep(hz, hz * 2.55, dur) * attack(t, .002) * decay(t, dur)
        spray += .34 * delay(bubble, length * at)
    undertow = .36 * v.thump(148, 54, min(.26, length * .55))
    return pressure * (slap + spray + undertow)


def iron_chain(v, length, density=1.0):
    """Forged kusarigama chain links clattering and whipping taut."""
    y = .38 * transient(v, 4900, .45, .015)
    offsets = (0.0, .055, .125, .21, .31, .43, .57, .73)
    pitches = (1320, 1940, 1080, 2460, 1580, 2180, 1240, 1820)
    for i, (at, hz) in enumerate(zip(offsets, pitches)):
        jitter_at = min(.92, max(0.0, at * v.rng.uniform(.90, 1.08)))
        link = (.68 * tamahagane(v, hz, min(.14, length * .26), .95, .025, .14)
                + .34 * v.band(3800 + (i % 3) * 750, .016, 1.7))
        y += density * (1.0 - at * .82) * delay(link, length * jitter_at)
    return y


def granite_crush(v, length, seismic=1.0):
    """Iwakudaki granite-and-iron maul fracture: sharp rock-split transient,
    crushing mid-band boulder grind, and scattering gravel shards."""
    crack = .82 * transient(v, 3400, .48, .024) + .64 * v.knock(460, .075)
    boulder = .68 * v.band(780, length * .62, .68) + .84 * v.grains(length, 88, 520, .026)
    gravel = .62 * v.grains(length * .88, 115, 1950, .011) + .38 * v.grains(length * .7, 95, 3850, .006)
    quake = seismic * (.78 * v.thump(134, 32, min(.62, length * .82)) + .46 * v.rumble(length * .88))
    return crack + boulder + gravel + quake


def shockwave(v, length):
    """Seismic sub-bass shock + mid-band pressure crack."""
    return (.88 * v.thump(144, 34, length * .82) + .54 * v.rumble(length)
            + .56 * v.band(840, length * .30, .8) + .44 * transient(v, 3800, .40, .020))


def glass_fracture(v, length):
    """Tempered HUD glass crack + crystalline shard cascade + frame thump."""
    snap = .95 * transient(v, 6400, .78, .020) + .64 * v.knock(585, .075)
    pane = .62 * v.band(2350, .068, 1.2) + .38 * v.thump(162, 56, min(.24, length * .55))
    return snap + pane + .84 * v.shards(length)


def crescent_wave(v, length, hz):
    """Projected wind-steel crescent arc."""
    edge = .54 * v.air(900, 4800, length, .14, 1.3) + .36 * v.air(5800, 2100, length * .65, .08, 1.6)
    formant = .58 * v.sweep(hz, hz * 2.45, length * .64) * attack(v.t, .020) * decay(v.t, length * .92)
    sing = .30 * delay(tamahagane(v, 1380, length * .58, .92, .02, .25), length * .18)
    return edge + formant + sing


def martial_blow(v, start, end, length, crack_hz, snap_amt=.58):
    """Full-spectrum martial arts strike: chest/bone thump, mid-band gi/leather
    smack, and crisp knuckle/shin transient so unarmed blows never sound muffled."""
    impact = snap_amt * transient(v, max(2800, crack_hz * 1.9), .42, .018)
    body = .86 * v.thump(start, end, length) + .48 * v.knock(crack_hz * .32, length * .38)
    smack = .56 * v.band(crack_hz, .052, .92) + .34 * v.band(3400, .024, 1.2)
    return impact + body + smack


def footstep(v, hz, length, grit):
    """Tabi/sandal contact on stone rooftop/road with subtle sole slap & grit."""
    sole = .36 * transient(v, 2400, .24, .012) + .44 * v.knock(295, length * .55)
    step = .84 * v.thump(hz, 58, length) + grit * (.65 * v.band(1250, length * .48) + .45 * v.grains(length * .75, 110, 2100, .008))
    return sole + step


def prism_chord(v):
    """Concert-locked D major ninth crystal-bell cascade for legendary Rage Arts."""
    notes = ((62, 0.0, .62), (69, .018, .50), (78, .038, .58), (85, .063, .44), (88, .092, .40), (93, .122, .26))
    y = .22 * attack(v.t, .035) * v.air(2400, 7200, .45, .25, 1.8)
    for note, at, gain in notes:
        y += gain * delay(v.bell(note, 1.10 - at), at)
    return y


# =============================================================================
#  DEFENCE, PARRIES, CLASHES & OFFENSIVE ACCENTS (17 keys)
# =============================================================================

DEFENCE_ROWS = (
    # SfxBankTests invariant: def_parry_kage MUST keep db = -0.5
    ("def_parry_kage", 3, -.5, .65, HIT, lambda v:
        sword_parry(v, 1490, .65, 1.22, .42) + .26 * tamahagane(v, 2235, .44, 1.05, .03, .24)),

    # TONAL_HIT invariant: concert-locked D6 + A6 + D7 sword-bell harmonics
    ("def_parry_perfect", 2, -.5, .85, TONAL_HIT, lambda v:
        .68 * sword_parry(v, 1567.98, .26, 1.18, .34)
        + .92 * v.bell(86, .85) + .66 * delay(v.bell(93, .77), .024) + .34 * delay(v.bell(98, .62), .052)),

    # Foe parrying Kage: lower, heavier iron-plate menace + crimson bevel rasp
    ("def_parry_foe", 2, -.8, .55, HIT, lambda v:
        sword_parry(v, 695, .52, 1.26, .58) + .54 * v.plate(520, .34, .18) + .38 * v.band(1420, .13, 1.1)),

    ("def_block_blade", 3, -3, .25, HIT, lambda v:
        .78 * tamahagane(v, 985, .22, .88, .035, .16) + .68 * v.knock(465, .095)
        + .72 * transient(v, 4900, .52, .022) + .36 * v.thump(165, 68, .12)),

    ("def_block_blunt", 2, -3.5, .22, HIT, lambda v:
        .82 * v.thump(152, 62, .20) + .78 * v.knock(265, .15)
        + .48 * v.band(1280, .072, .95) + .42 * transient(v, 2900, .30, .016)),

    ("def_answer_tell", 1, -5, .35, HIT, lambda v:
        .82 * tamahagane(v, 2440, .35, .76, .025, .22) + .48 * transient(v, 5800, .45, .015)),

    ("def_counter_catch", 2, -2, .45, HIT, lambda v:
        .85 * sword_parry(v, 1780, .22, 1.12, .35)
        + delay(.62 * martial_blow(v, 212, 68, .30, 1950, .48) + .42 * tamahagane(v, 1120, .34, 1.0, .03, .18)
                + .38 * v.air(5200, 1650, .18, .04, 1.4), .064)),

    ("def_guard_break_foe", 2, -1, .70, HIT, lambda v:
        .82 * transient(v, 4400, .58, .024) + .88 * v.armour_break(268, .70, 44)
        + .52 * v.shards(.52)),

    ("def_guard_broken_player", 1, -1, .90, HIT, lambda v:
        .88 * transient(v, 3900, .55, .026) + .86 * v.armour_break(176, .90, 34)
        + .62 * delay(v.plate(136, .78, .22) * (.72 + .28 * np.cos(TAU * 6.2 * v.t)), .062)
        + .48 * v.shards(.64)),

    ("def_perfect_dodge", 2, -1.5, .65, SWELL, lambda v:
        .86 * v.air(680, 6100, .24, .14, 1.55) + .34 * v.sweep(920, 380, .20) * decay(v.t, .22)
        + delay(.68 * v.bell(88, .52) + .38 * v.bell(95, .48) + .24 * v.air(3200, 7400, .28, .2, 1.9), .115)),

    ("def_rage_countered", 1, -1, .85, HIT, lambda v:
        1.08 * glass_fracture(v, .78) + .82 * shockwave(v, .80)
        + .54 * sword_parry(v, 610, .54, 1.25, .45) + .40 * delay(v.plate(420, .48, .24), .11)),

    ("def_sword_break", 1, -1, .85, HIT, lambda v:
        .95 * transient(v, 5800, .75, .024) + .92 * tamahagane(v, 1210, .16, 1.38, .065, .20)
        + .68 * v.band(3200, .065, 1.25) + .44 * v.thump(168, 56, .22) + .82 * delay(v.shards(.70), .072)),

    # TONAL_HIT invariant
    ("combat_ko", 1, -1, 1.20, TONAL_HIT, lambda v:
        .86 * martial_blow(v, 147, 36.71, .54, 1620, .66)
        + .84 * v.gong(38, 1.20) + .38 * delay(v.bell(50, 1.02), .035) + .34 * delay(v.bell(57, .92), .065)),

    ("off_counter_hit", 2, -4.5, .25, HIT, lambda v:
        .82 * martial_blow(v, 224, 82, .16, 1880, .58) + .54 * tamahagane(v, 1660, .24, 1.08, .035, .20)),

    ("off_crit_accent", 2, -4.5, .25, HIT, lambda v:
        .88 * plasma_arc(v, .19, .82) + .58 * tamahagane(v, 2180, .24, 1.12, .04, .22) + .32 * v.thump(185, 68, .13)),

    ("off_whiff_punish", 2, -4.5, .20, HIT, lambda v:
        .78 * transient(v, 5400, .52, .016) + .84 * tamahagane(v, 2560, .20, .82, .03, .18) + .48 * v.knock(1380, .045)),

    ("proj_kunai_throw", 2, -4, .18, SWELL, lambda v:
        .84 * v.air(1650, 7200, .14, .085, 1.95)
        + .48 * v.sweep(2750, 1320, .115) * decay(v.t, .17)
        + .32 * tamahagane(v, 3120, .11, .72, .02, .12)),
)


# =============================================================================
#  UNARMED & HILT STRIKES (5 keys)
# =============================================================================

UNARMED_ROWS = (
    ("unarmed_punch_hit", 3, -3, .16, HIT, lambda v:
        martial_blow(v, 164, 52, .16, 1820, .64)),

    ("unarmed_punch_heavy", 2, -1.5, .32, HIT, lambda v:
        martial_blow(v, 122, 34, .31, 1340, .76) + .44 * v.band(2950, .058, 1.05) + .26 * delay(v.knock(240, .14), .022)),

    ("unarmed_kick_hit", 3, -3, .20, HIT, lambda v:
        martial_blow(v, 138, 44, .20, 1240, .60) + .46 * v.knock(215, .14) + .28 * v.air(2400, 780, .085, .04, 1.2)),

    ("unarmed_kick_heavy", 2, -1.5, .36, HIT, lambda v:
        martial_blow(v, 120, 35, .35, 1420, .74) + .54 * v.knock(185, .20)
        + .34 * v.air(2800, 680, .13, .035, 1.15) + .26 * delay(v.thump(96, 40, .23), .030)),

    ("unarmed_hilt_hit", 2, -3, .18, HIT, lambda v:
        martial_blow(v, 184, 62, .17, 1740, .68) + .58 * tamahagane(v, 810, .14, .88, .035, .15) + .36 * v.plate(540, .11, .16)),
)


# =============================================================================
#  LOCOMOTION, FOOTWORK & THROWS (15 keys)
# =============================================================================

LOCOMOTION_ROWS = (
    ("move_dash_ground", 3, -3.5, .22, SWELL, lambda v:
        .88 * v.air(520, 2850, .22, .20, 1.25) + .28 * v.grains(.15, 120, 1450, .009) + .22 * v.thump(128, 64, .09)),

    ("move_dash_air", 2, -3.5, .22, SWELL, lambda v:
        .92 * v.air(1280, 5200, .22, .18, 1.75) + .28 * v.sweep(680, 1420, .14) * decay(v.t, .18)),

    ("move_backstep", 2, -4, .22, SWELL, lambda v:
        .86 * v.air(1850, 560, .22, .12, 1.0) + .32 * v.grains(.14, 130, 1280, .009)),

    ("move_shadow_slide", 2, -4, .28, SWELL, lambda v:
        .86 * v.air(1260, 340, .28, .15, 1.15) + .34 * v.air(3900, 1550, .24, .20, 1.5) + .24 * v.grains(.20, 110, 980, .010)),

    ("move_jump", 2, -6.5, .14, SWELL, lambda v:
        .82 * v.air(490, 1480, .14, .11, .95) + .36 * v.thump(142, 82, .085) + .22 * v.knock(320, .045)),

    ("move_air_jump", 2, -6.5, .18, SWELL, lambda v:
        .88 * v.air(940, 3100, .18, .14, 1.35) + .24 * v.sweep(520, 1060, .11) * decay(v.t, .14)),

    ("move_land_light", 2, -7, .12, HIT, lambda v:
        footstep(v, 138, .12, .22)),

    ("move_land_heavy", 2, -5, .22, HIT, lambda v:
        footstep(v, 158, .22, .44) + .34 * granite_crush(v, .13, .25)),

    ("move_heavy_step", 3, -6, .15, HIT, lambda v:
        footstep(v, 148, .15, .34) + .28 * delay(v.knock(255, .068), .024)),

    ("move_skid", 2, -7, .22, SWELL, lambda v:
        .84 * v.air(2050, 610, .22, .11, .9) + .58 * v.grains(.19, 155, 1120, .010) + .28 * v.grains(.16, 120, 2650, .006)),

    # SfxBankTests invariant: body_bounce MUST keep db = -7.5
    ("body_bounce", 2, -7.5, .22, HIT, lambda v:
        footstep(v, 112, .12, .22) + .50 * delay(footstep(v, 126, .11, .16), .086)),

    ("body_down", 2, -7, .20, HIT, lambda v:
        footstep(v, 104, .16, .20) + .28 * delay(v.air(1150, 520, .12, .10, .95), .048)),

    ("throw_grab", 2, -4, .18, HIT, lambda v:
        .58 * transient(v, 3400, .38, .016) + .78 * v.knock(315, .13)
        + .64 * v.band(1680, .095, .95) + .54 * v.thump(176, 78, .17)),

    ("throw_slam", 1, -1.5, .40, HIT, lambda v:
        .92 * martial_blow(v, 136, 34, .39, 1180, .75) + .64 * granite_crush(v, .26, .35)),

    ("throw_nograb", 1, -5, .18, HIT, lambda v:
        .52 * transient(v, 3600, .34, .014) + .84 * v.knock(425, .12)
        + .38 * delay(v.knock(288, .10), .036) + .42 * v.band(1380, .055, 1.1)),
)


# =============================================================================
#  WEAPONS — 9 FAMILIES & SHOP STYLES (32 keys: 28 existing + 4 new)
#  Strictly zero _swing, _draw_fast, _thrust, or _lash_chain keys!
# =============================================================================

WEAPONS_ROWS = (
    # ---- 1. Mumei (Plain Folded Tamahagane Katana + Crescent / Mikazuki) ----
    ("wpn_mumei_hit_light", 3, -3, .22, HIT, lambda v:
        bevel_cut(v, 1560, .22, .74, 1.05)),

    ("wpn_mumei_hit_heavy", 2, -1.5, .38, HIT, lambda v:
        bevel_cut(v, 1060, .38, 1.05, 1.15) + .54 * martial_blow(v, 138, 46, .27, 1520, .52)),

    ("wpn_mumei_mikazuki_cast", 1, -2.5, .75, SWELL, lambda v:
        crescent_wave(v, .75, 198) + .36 * tamahagane(v, 1320, .48, .95, .025, .24) * attack(v.t, .06)
        + .36 * delay(v.bell(69, .48) + .42 * v.bell(81, .36), .18)),

    ("wpn_mumei_mikazuki_hit", 2, -1.5, .46, HIT, lambda v:
        bevel_cut(v, 1180, .44, 1.12, 1.22) + .48 * crescent_wave(v, .38, 330)
        + .34 * tamahagane(v, 1760, .36, 1.05, .035, .26)),

    ("wpn_katana_crescent_cast", 1, -3, .50, SWELL, lambda v:
        crescent_wave(v, .50, 466) + .52 * v.air(2600, 7400, .21, .09, 1.55)
        + .28 * tamahagane(v, 1640, .28, .9, .02, .20) * attack(v.t, .03)),

    # ---- 2. Kagetsu (Crimson Folded Steel + Searing Ember Ignition) ----
    ("wpn_kagetsu_hit_light", 3, -3, .25, HIT, lambda v:
        bevel_cut(v, 1290, .23, .78, 1.08) + .84 * ember_burst(v, .25, .92)),

    ("wpn_kagetsu_hit_heavy", 2, -1.5, .45, HIT, lambda v:
        bevel_cut(v, 910, .42, 1.08, 1.18) + .96 * ember_burst(v, .44, 1.05) + .46 * v.thump(124, 39, .33)),

    ("wpn_kagetsu_iai_counter", 1, -1.5, .55, HIT, lambda v:
        .82 * transient(v, 5600, .65, .020) + .74 * tamahagane(v, 1760, .19, 1.15, .045, .22)
        + .58 * v.air(2200, 7600, .095, .035, 1.65)
        + delay(.92 * bevel_cut(v, 1180, .43, .95, 1.18) + .94 * ember_burst(v, .45, 1.0), .058)),

    # ---- 3. Shizuka (Surgical Cold-Steel Iaijutsu + Lacquered Honoki Saya) ----
    ("wpn_shizuka_hit_light", 3, -3, .24, HIT, lambda v:
        .88 * transient(v, 6400, .68, .018) + .72 * tamahagane(v, 2240, .23, 1.12, .032, .22)
        + .62 * v.air(8800, 2850, .13, .015, 1.75) + .58 * v.thump(182, 62, .16)),

    ("wpn_shizuka_hit_heavy", 2, -1.5, .38, HIT, lambda v:
        .94 * transient(v, 6200, .74, .022) + .82 * tamahagane(v, 1680, .36, 1.18, .042, .26)
        + .68 * v.air(8600, 2100, .19, .018, 1.65) + .76 * martial_blow(v, 152, 48, .28, 1780, .45)),

    ("wpn_shizuka_saya_click", 2, -4.5, .18, HIT, lambda v:
        koiguchi(v) + .18 * v.knock(380, .16)),

    ("wpn_shizuka_silent_cut_small", 1, -3.5, .30, HIT, lambda v:
        .92 * transient(v, 6800, .78, .018) + .68 * tamahagane(v, 2960, .26, .88, .028, .24)
        + .82 * delay(v.air(8600, 3200, .16, .028, 2.05) + .32 * v.thump(165, 64, .14), .044)),

    ("wpn_shizuka_silent_cut_big", 1, -1.5, .65, HIT, lambda v:
        1.05 * bevel_cut(v, 2320, .32, .52, 1.25) + .52 * v.air(7800, 1350, .18, .02, 1.6)
        + delay(.76 * shockwave(v, .48) + .48 * tamahagane(v, 1160, .38, 1.0, .04, .22), .128)),

    ("wpn_shizuka_iai_counter", 1, -1.5, .55, HIT, lambda v:
        1.02 * bevel_cut(v, 2120, .48, .72, 1.22) + .44 * v.air(8400, 2600, .14, .018, 1.8)
        + .86 * delay(koiguchi(v), .096)),

    # ---- 4. Tsubame (Twin Lightning Blades — Paired Micro-Strikes & High-Voltage Arc) ----
    ("wpn_tsubame_hit_light", 3, -3, .20, HIT, lambda v:
        .82 * bevel_cut(v, 1960, .18, .48, 1.15)
        + .46 * delay(tamahagane(v, 2380, .13, .95, .03, .18) + .38 * transient(v, 6400, .5, .012), .019)
        + .88 * plasma_arc(v, .18, .65)),

    ("wpn_tsubame_hit_heavy", 2, -1.8, .35, HIT, lambda v:
        .92 * bevel_cut(v, 1920, .18, .66, 1.18) + .62 * plasma_arc(v, .16, .68)
        + delay(.86 * bevel_cut(v, 1580, .28, .82, 1.15) + .84 * plasma_arc(v, .28, .55), .045)),

    ("wpn_tsubame_dash_cancel", 2, -3, .22, SWELL, lambda v:
        .88 * v.air(1050, 6800, .21, .095, 1.95) + .74 * plasma_arc(v, .17, .35)
        + .32 * v.sweep(1680, 3400, .13) * attack(v.t, .015) * decay(v.t, .18)),

    # TONAL_SWELL invariant: concert-locked A-major/fifth dynamo surge into electric chime
    ("wpn_tsubame_storm_max", 1, -2.5, .90, TONAL_SWELL, lambda v:
        v.rise(.72 * v.bell(57, 2.6) + .46 * v.bell(64, 2.2)
               + .68 * v.noise("bp", 2650, 1.2) * (.48 + .52 * np.cos(TAU * 38 * v.t))
               + .55 * v.grains(.65, 155, 5200, .005), .64)
        + delay(.78 * plasma_arc(v, .22, .65) + .92 * v.bell(81, .34) + .54 * v.bell(88, .32), .56)),

    # ---- 5. Mizuchi (Water Spear — Ash Shaft, Hydro-Blade & Pressurized Sweet-Spot Tip) ----
    ("wpn_mizuchi_hit_inner", 2, -3.5, .20, HIT, lambda v:
        .68 * transient(v, 2850, .32, .015) + .82 * v.knock(285, .18) + .58 * v.knock(690, .085)
        + .52 * v.band(1480, .052, 1.05) + .46 * v.thump(145, 56, .15)),

    ("wpn_mizuchi_hit_normal", 3, -3, .26, HIT, lambda v:
        .84 * bevel_cut(v, 1480, .23, .72, 1.05) + 1.02 * hydro_burst(v, .26, .95)),

    ("wpn_mizuchi_hit_tip", 2, -1.5, .38, HIT, lambda v:
        .96 * transient(v, 6200, .75, .022) + .88 * tamahagane(v, 2260, .36, 1.15, .045, .24)
        + .46 * tamahagane(v, 3390, .24, .95, .03, .20)
        + 1.08 * hydro_burst(v, .37, 1.1) + .68 * v.thump(184, 54, .24)),

    ("wpn_mizuchi_counter_riposte", 1, -1.8, .55, HIT, lambda v:
        .88 * sword_parry(v, 1440, .28, 1.12, .42)
        + delay(.82 * bevel_cut(v, 1790, .36, .78, 1.12) + 1.10 * hydro_burst(v, .43, 1.05), .092)),

    # ---- 6. Yamigama (Chain Sickle — Clattering Iron Links, Hooked Bite & Inward Reap) ----
    ("wpn_yamigama_hit_hook", 2, -3, .28, HIT, lambda v:
        .88 * bevel_cut(v, 1280, .23, .82, 1.12) + .78 * iron_chain(v, .28, .95)),

    ("wpn_yamigama_hit_reap", 2, -1.5, .45, HIT, lambda v:
        .94 * bevel_cut(v, 810, .38, 1.18, 1.18) + .84 * iron_chain(v, .45, 1.08)
        + .52 * v.air(4200, 680, .34, .038, 1.35) + .48 * v.thump(144, 40, .32)),

    # ---- 7. Onikiri (Heavy Oni Cleaver — Executioner Iron Slab, Guard Crush & Spark Drag) ----
    ("wpn_onikiri_hit_light", 3, -2.5, .28, HIT, lambda v:
        .88 * martial_blow(v, 156, 44, .26, 1380, .72)
        + .76 * tamahagane(v, 495, .28, 1.05, .05, .18) + .46 * v.plate(365, .22, .18)),

    ("wpn_onikiri_hit_heavy", 2, -1.2, .55, HIT, lambda v:
        .94 * martial_blow(v, 128, 33, .48, 1260, .84)
        + .82 * tamahagane(v, 385, .52, 1.15, .06, .22) + .54 * v.plate(285, .42, .24)
        + .82 * ember_burst(v, .49, .95)),

    ("wpn_onikiri_guard_crush", 2, -1.5, .55, HIT, lambda v:
        .92 * sword_parry(v, 610, .34, 1.25, .65) + .84 * v.thump(142, 38, .44)
        + .62 * v.plate(415, .38, .28) + .64 * v.air(680, 3600, .48, .16, 1.15)
        + .76 * v.grains(.52, 135, 3900, .008)),

    ("wpn_onikiri_spark_drag", 2, -5.0, .20, SWELL, lambda v:
        .74 * v.air(920, 3400, .20, .12, 1.25) + .68 * v.grains(.19, 165, 4600, .0055)
        + .48 * v.grains(.18, 110, 1650, .011) + .32 * tamahagane(v, 740, .15, .95, .03, .16) * attack(v.t, .02)),

    # ---- 8. Iwakudaki (Earthbreaker Warhammer — Granite Maul, Seismic Slam & Anvil Bell) ----
    ("wpn_iwakudaki_hit_blunt", 3, -1.5, .40, HIT, lambda v:
        .88 * martial_blow(v, 124, 34, .39, 980, .78) + .96 * granite_crush(v, .38, .72)
        + .44 * v.plate(335, .28, .20)),

    ("wpn_iwakudaki_ground_slam", 2, -1, .85, HIT, lambda v:
        .86 * martial_blow(v, 146, 30, .54, 1240, .82) + .84 * shockwave(v, .82)
        + 1.05 * granite_crush(v, .84, .85) + .48 * delay(granite_crush(v, .46, .45), .14)),

    ("wpn_iwakudaki_counter_anvil", 1, -1.2, .70, HIT, lambda v:
        .92 * sword_parry(v, 525, .62, 1.26, .58) + .52 * tamahagane(v, 790, .48, 1.1, .035, .22)
        + delay(.82 * martial_blow(v, 132, 33, .46, 1140, .72) + .78 * granite_crush(v, .50, .65), .145)),

    # ---- 9. Heavy Tachi (1.5m Odachi — Raikon & Order Tachi Cleave) ----
    ("wpn_tachi_hit_heavy", 2, -1.5, .42, HIT, lambda v:
        1.02 * bevel_cut(v, 790, .42, 1.18, 1.18) + .58 * tamahagane(v, 535, .38, 1.08, .05, .22)
        + .38 * v.plate(390, .28, .18)),
)


# =============================================================================
#  RAGE ARTS & THUNDER FINISHER (28 keys: 27 existing + 1 new)
# =============================================================================

RAGE_ARTS_ROWS = (
    ("art_cutin_freeze", 1, -1.5, .75, SWELL, lambda v:
        .88 * v.air(740, 7100, .22, .62, 1.65) + .36 * tamahagane(v, 1880, .24, .95, .02, .2) * attack(v.t, .12)
        + delay(.86 * shockwave(v, .53) + .48 * v.bell(76, .44) + .28 * v.bell(88, .34), .205)),

    # TONAL_SWELL invariant
    ("art_legendary_prism", 1, -3.5, 1.10, TONAL_SWELL, prism_chord),

    ("hud_screen_crack", 1, -2, .35, HIT, lambda v:
        glass_fracture(v, .33) + .48 * delay(transient(v, 6800, .65, .022), .028)),

    ("hud_screen_shatter", 1, -.8, 1.25, HIT, lambda v:
        1.05 * glass_fracture(v, .84) + .84 * delay(v.shards(.96), .16)
        + .58 * v.thump(168, 46, .42) + .36 * delay(v.shards(.62), .38)),

    # ---- Crimson Moon (Kagetsu) ----
    ("art_crimson_cut", 3, -2.5, .40, HIT, lambda v:
        .94 * bevel_cut(v, 1240, .37, .88, 1.15) + .92 * ember_burst(v, .40, 1.0)
        + .38 * v.air(4800, 1420, .24, .04, 1.35)),

    ("art_crimson_finisher", 1, -.8, 1.40, HIT, lambda v:
        1.08 * bevel_cut(v, 1080, .58, 1.15, 1.22) + .78 * ember_burst(v, .55, 1.0)
        + delay(.92 * shockwave(v, 1.14) + 1.05 * ember_burst(v, 1.15, 1.1) + .42 * tamahagane(v, 720, .82, 1.1, .04, .24), .130)),

    # ---- Silent Moon (Shizuka) ----
    # TONAL_SWELL invariant
    ("art_silent_stillness", 1, -4.5, 1.00, TONAL_SWELL, lambda v:
        attack(v.t, .078) * (v.bell(90, 1.00) + .24 * v.bell(97, .80) + .14 * v.bell(102, .62))),

    ("art_silent_draw", 1, -2, .55, HIT, lambda v:
        .88 * koiguchi(v) + .76 * v.air(2100, 8200, .14, .04, 1.85)
        + delay(.96 * bevel_cut(v, 2460, .46, .48, 1.25), .058)),

    ("art_silent_lattice", 3, -4, .22, HIT, lambda v:
        .88 * transient(v, 6800, .75, .018) + .64 * tamahagane(v, 2840, .21, .82, .025, .22)
        + .44 * v.air(8200, 3900, .09, .022, 2.1)),

    # TONAL_HIT invariant: 8 simultaneous surgical cuts + solemn temple bonsho bell
    ("art_silent_fall", 1, -.8, 1.50, TONAL_HIT, lambda v:
        1.15 * transient(v, 6400, .85, .026) + .88 * bevel_cut(v, 1840, .30, .65, 1.22)
        + .68 * delay(bevel_cut(v, 2580, .22, .38, 1.20), .018)
        + delay(.96 * v.gong(45, 1.44) * attack(v.t, .028) + .42 * v.bell(57, 1.18) + .36 * v.thump(128, 36, .58), .040)),

    # ---- Thousand Swallows (Tsubame — Storm Charge, Lightning Bolts & RAIJIN Finisher) ----
    ("art_swallow_charge", 1, -3.5, .85, SWELL, lambda v:
        v.rise(.62 * v.sweep(132, 528, .76) + .44 * v.sweep(264, 1056, .76)
               + .95 * v.grains(.84, 210, 4400, .007) + .62 * v.grains(.82, 145, 7200, .004)
               + .48 * v.air(850, 5600, .82, .35, 1.5), .85)
        + .42 * delay(tamahagane(v, 2480, .22, 1.0, .02, .22), .31)),

    ("art_swallow_bolt", 3, -2.5, .28, HIT, lambda v:
        .96 * plasma_arc(v, .24, .88) + .78 * bevel_cut(v, 1860, .26, .68, 1.18)
        + .44 * v.air(1650, 6800, .13, .03, 1.65)),

    ("art_swallow_raijin", 1, -.8, 1.65, HIT, lambda v:
        sky_raijin(v, 1.65)),

    # ---- Hell Splitter (Onikiri) ----
    ("art_hell_aura", 1, -4, .95, SWELL, lambda v:
        .92 * ember_burst(v, .88, 1.0) + .72 * v.air(340, 1580, .95, .36, .82) + .46 * v.thump(104, 48, .58)),

    ("art_hell_impact", 1, -.8, 1.45, HIT, lambda v:
        1.05 * martial_blow(v, 144, 33, .76, 1180, .85) + .84 * tamahagane(v, 420, .68, 1.15, .055, .24)
        + 1.02 * ember_burst(v, 1.38, 1.05) + .72 * delay(shockwave(v, 1.10) + .55 * granite_crush(v, .72, .45), .125)),

    ("art_hell_pillar", 2, -2, .75, HIT, lambda v:
        .92 * martial_blow(v, 138, 40, .48, 1280, .76) + .96 * ember_burst(v, .72, 1.0)
        + .78 * v.air(380, 3800, .68, .22, .95) + .42 * granite_crush(v, .44, .35)),

    # ---- Rising Water Dragon (Mizuchi) ----
    ("art_water_gather", 1, -4, .95, SWELL, lambda v:
        v.rise(.78 * v.noise("bp", 960, .9) * (.64 + .36 * np.sin(TAU * 6.2 * v.t))
               + .52 * v.noise("bp", 3100, 1.1) + .36 * v.sweep(140, 340, .85), .95)
        + .78 * delay(hydro_burst(v, .55, .95), .26)),

    ("art_water_dragon_burst", 1, -1.5, 1.20, SWELL, lambda v:
        1.05 * hydro_burst(v, 1.16, 1.05) + .84 * v.air(240, 2250, 1.20, .20, 1.55)
        + .52 * v.sweep(92, 245, .68) * attack(v.t, .035) * decay(v.t, 1.15)
        + .38 * v.thump(132, 44, .58) * attack(v.t, .04)),

    ("art_water_coil_hit", 2, -3, .35, HIT, lambda v:
        1.12 * hydro_burst(v, .35, 1.0) + .78 * martial_blow(v, 176, 58, .24, 1980, .62)),

    ("art_water_crash", 1, -.8, 1.45, HIT, lambda v:
        1.05 * martial_blow(v, 148, 33, .68, 1320, .82) + .88 * shockwave(v, 1.05)
        + 1.15 * hydro_burst(v, 1.30, 1.05) + .58 * delay(v.air(3200, 780, 1.15, .09, .78), .19)),

    # ---- Reaper's Requiem (Yamigama) ----
    ("art_requiem_dark", 1, -4, .95, SWELL, lambda v:
        .88 * v.air(720, 220, .95, .44, 2.4) + .56 * v.air(1240, 410, .89, .48, 1.85)
        + .34 * v.rise(v.sweep(126, 68, .86) + .35 * v.grains(.82, 85, 1850, .009), .95)),

    ("art_requiem_chains", 1, -2.5, .65, SWELL, lambda v:
        .68 * v.air(680, 3400, .34, .42, 1.35) + .92 * iron_chain(v, .52, 1.05)
        + delay(.76 * tamahagane(v, 940, .24, 1.1, .04, .18) + .78 * transient(v, 5600, .65, .026), .41)),

    ("art_requiem_clone_cut", 3, -2.5, .35, HIT, lambda v:
        .92 * bevel_cut(v, 860, .34, .84, 1.15) + .52 * iron_chain(v, .28, .85)
        + .46 * v.air(2150, 440, .32, .065, 2.2)),

    ("art_requiem_finisher", 1, -.8, 1.45, HIT, lambda v:
        1.08 * bevel_cut(v, 780, .52, 1.15, 1.25) + .72 * bevel_cut(v, 1160, .42, .75, 1.18)
        + .78 * iron_chain(v, .56, 1.1)
        + delay(.92 * shockwave(v, 1.12) + .64 * v.air(3600, 420, .95, .06, 1.5)
                + .48 * tamahagane(v, 465, .88, 1.08, .045, .26), .078)),

    # ---- Earthsplitter (Iwakudaki) ----
    ("art_earth_rise", 1, -4, 1.10, SWELL, lambda v:
        v.rise(.84 * v.noise("bp", 112, .85) + .58 * v.noise("bp", 440, .9)
               + 1.12 * v.grains(1.08, 96, 840, .024) + .52 * v.grains(1.02, 110, 2450, .009), 1.10)),

    ("art_earth_smash", 1, -.8, 1.45, HIT, lambda v:
        1.06 * martial_blow(v, 154, 29, .84, 1120, .86) + .92 * shockwave(v, 1.26)
        + 1.14 * granite_crush(v, 1.38, .92) + .48 * v.plate(310, .62, .24)
        + .58 * delay(granite_crush(v, .84, .55), .38)),

    ("art_earth_wave", 2, -2, .80, HIT, lambda v:
        .86 * granite_crush(v, .48, .75) + .68 * v.thump(132, 38, .44)
        + .76 * delay(granite_crush(v, .46, .55), .175) + .54 * delay(granite_crush(v, .40, .40), .35)),

    # ---- Thousand Shadows (Generic / Bare-Hands / Tachi Rage Art) ----
    ("art_shadows_cut", 3, -2.5, .28, HIT, lambda v:
        .92 * bevel_cut(v, 1680, .23, .64, 1.15)
        + .62 * delay(bevel_cut(v, 1260, .19, .44, 1.10), .049)
        + .38 * v.air(2850, 720, .22, .05, 1.45)),
)


# =============================================================================
#  CORE — GENERIC SfxKind FALLBACK BANK (21 keys)
# =============================================================================

CORE_ROWS = (
    ("kind_clashring", 2, -.5, .70, HIT, lambda v:
        sword_parry(v, 1180, .70, 1.22, .48) + .62 * tamahagane(v, 1715, .58, 1.08, .042, .26)),

    ("kind_clang", 2, -1, .55, HIT, lambda v:
        sword_parry(v, 1240, .55, 1.15, .38)),

    ("kind_foeparry", 2, -1, .45, HIT, lambda v:
        sword_parry(v, 670, .45, 1.28, .54) + .46 * v.band(1520, .12, 1.05)),

    # TONAL_HIT invariant
    ("kind_perfectchime", 1, -1, .75, TONAL_HIT, lambda v:
        .42 * transient(v, 6200, .55, .016) + .95 * v.bell(88, .75)
        + .60 * v.bell(95, .56) + .32 * delay(v.bell(100, .44), .028)),

    # TONAL_HIT invariant
    ("kind_gong", 1, -1.5, 1.60, TONAL_HIT, lambda v:
        .52 * transient(v, 2800, .35, .020) + .94 * v.gong(43, 1.60)
        + .42 * v.knock(294, .14) + .36 * v.thump(118, 42, .46)),

    # TONAL_HIT invariant
    ("kind_ko", 1, -1, 1.10, TONAL_HIT, lambda v:
        .84 * martial_blow(v, 134, 32.70, .52, 1380, .68) + .92 * v.gong(36, 1.10)),

    ("kind_shatter", 2, -1.5, .60, HIT, lambda v:
        .78 * transient(v, 4500, .55, .022) + .88 * v.armour_break(232, .60, 46) + .46 * v.shards(.46)),

    ("kind_hitheavy", 2, -1.5, .35, HIT, lambda v:
        martial_blow(v, 126, 36, .35, 1420, .74) + .42 * v.knock(218, .18)),

    ("kind_ultimate", 1, -2, .70, SWELL, lambda v:
        crescent_wave(v, .35, 247) + delay(.88 * shockwave(v, .48), .198)),

    # TONAL_HIT invariant
    ("kind_counter", 1, -2, .45, TONAL_HIT, lambda v:
        .52 * transient(v, 5600, .52, .018) + .94 * v.bell(81, .45) + .62 * v.bell(88, .33)),

    ("kind_crescent", 1, -2.5, .45, SWELL, lambda v:
        crescent_wave(v, .45, 349)),

    ("kind_slash", 3, -2.5, .22, HIT, lambda v:
        bevel_cut(v, 1380, .22, .68, 1.08)),

    ("kind_hit", 3, -3, .16, HIT, lambda v:
        martial_blow(v, 172, 56, .16, 1620, .62)),

    ("kind_thud", 2, -3, .25, HIT, lambda v:
        martial_blow(v, 138, 46, .25, 960, .48) + .36 * v.knock(196, .15)),

    ("kind_block", 2, -3.5, .18, HIT, lambda v:
        .64 * transient(v, 4200, .42, .016) + .74 * v.knock(480, .15)
        + .66 * tamahagane(v, 825, .14, .82, .03, .15) + .36 * v.band(1780, .055)),

    ("kind_swordwhoosh", 3, -4, .24, SWELL, lambda v:
        .88 * v.air(780, 4900, .24, .28, 1.75) + .38 * v.air(5800, 1820, .21, .34, 1.45)),

    ("kind_grab", 1, -4, .18, HIT, lambda v:
        .55 * transient(v, 3300, .35, .015) + .78 * v.knock(355, .16)
        + .52 * v.thump(174, 70, .14) + .48 * v.band(1340, .088)),

    ("kind_punishconfirm", 1, -4.5, .18, HIT, lambda v:
        .74 * transient(v, 5800, .55, .015) + .84 * tamahagane(v, 2240, .18, .78, .03, .18)),

    ("kind_timeslice", 1, -2, .50, SWELL, lambda v:
        .86 * v.air(1280, 6600, .23, .16, 1.95)
        + .68 * delay(tamahagane(v, 2260, .39, .82, .025, .32), .082)),

    ("kind_whoosh", 3, -3.5, .26, SWELL, lambda v:
        .92 * v.air(620, 2480, .26, .24, 1.12)),

    ("kind_land", 2, -6.5, .14, HIT, lambda v:
        footstep(v, 144, .14, .24)),
)
