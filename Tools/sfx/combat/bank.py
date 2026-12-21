"""The KAGE combat score. Each row holds key, takes, peak dBFS, seconds,
articulation and a recipe. Layer offsets are measured from the gameplay event.
"""
import numpy as np

from dsp_core import attack, decay, delay
from impacts import bind, chop, clash, foe_parry, layer, parry, strike, wood


# (align first contact, lock pitch)
HIT = (True, False)
SWELL = (False, False)
TONAL_HIT = (True, True)
TONAL_SWELL = (False, True)


def scabbard(v):
    return v.knock(870, .095) + .53 * v.band(2870, .038) + .28 * delay(v.knock(1340, .07), .014)


def fracture(v, length):
    return v.knock(545, .09) + .68 * v.band(2050, .062) + .81 * v.shards(length)


def shock(v, length):
    return v.thump(139, 37, length * .85) + .52 * v.rumble(length) + .51 * v.band(780, length * .32)


def thunder(v, length):
    return (v.electric(.17) + .68 * v.band(2200, .13) + shock(v, length * .72)
            + .48 * delay(v.rumble(length * .72), .11) + .28 * delay(v.thump(82, 38, length * .5), .24))


def wave(v, length, hz):
    return (v.air(700, 3950, length, .17) + .62 * v.sweep(hz, hz * 2.5, length * .65)
            * attack(v.t, .022) * decay(v.t, length) + .22 * delay(v.steel(1260, length * .59), length * .24))


def foot(v, hz, length, grit):
    return v.thump(hz, 64, length) + .41 * v.knock(285, length * .57) + grit * v.band(1080, length * .50)


def prism(v):
    # D major ninth, spread into ascending registers like light splitting.
    return sum(gain * delay(v.bell(note, 1.10 - at), at) for note, at, gain in (
        (62, 0, .64), (69, .018, .49), (78, .038, .58), (85, .063, .42), (88, .092, .38)))


DEFENCE = (
    ("def_parry_kage", 3, -.5, .43, HIT, parry),
    ("def_parry_perfect", 2, -.5, .65, TONAL_HIT, lambda v: parry(v, perfect=True)),
    ("def_parry_foe", 2, -.8, .36, HIT, foe_parry),
    ("def_block_blade", 3, -3, .21, HIT, lambda v: bind(v, .83, .13)),
    ("def_block_blunt", 2, -3.5, .22, HIT, lambda v: strike(v, 1.14, 970)),
    ("def_bokken", 3, -2, .24, HIT, lambda v: wood(v, crossed=True)),
    ("def_answer_tell", 1, -5, .29, HIT, lambda v:
        layer(v, "def_answer_tell_01", 1, 1.14, .51, 1200) + .31 * v.spark(.014)),
    ("def_counter_catch", 2, -2, .42, HIT, lambda v:
        bind(v, 1.08) + delay(.79 * chop(v, .93), .066)),
    ("def_guard_break_foe", 2, -1, .70, HIT, lambda v: v.armour_break(264, .70, 45)),
    ("def_guard_broken_player", 1, -1, .90, HIT, lambda v:
        v.armour_break(173, .90, 34) + .66 * delay(v.plate(132, .80, .21)
        * (.74 + .26 * np.cos(2 * np.pi * 6 * v.t)), .065)),
    ("def_perfect_dodge", 2, -1.5, .65, SWELL, lambda v:
        v.air(690, 5700, .23) + delay(.65 * v.bell(88, .52) + .32 * v.bell(95, .48), .12)),
    ("def_rage_countered", 1, -1, .85, HIT, lambda v:
        1.15 * fracture(v, .79) + shock(v, .81) + .37 * delay(v.steel(580, .50), .12)),
    ("def_sword_break", 1, -1, .85, HIT, lambda v:
        v.steel(1170, .135, 1.35) + v.band(3300, .061) + .72 * delay(v.shards(.69), .085)),
    ("combat_ko", 1, -1, 1.20, TONAL_HIT, lambda v:
        v.blow(147, 36.71, .56, 1590) + .81 * v.gong(38, 1.20) + .33 * delay(v.bell(57, .94), .062)),
    ("off_counter_hit", 2, -9, .25, HIT, lambda v:
        .38 * v.band(1450, .026) + layer(v, "def_guard_break_foe_02", 21, 1.08, .31, 180, 4900)),
    ("off_crit_accent", 2, -9, .25, HIT, lambda v:
        .38 * v.spark(.024) + layer(v, "off_crit_accent_01", 42, 1.08, .29, 1100)),
    ("off_whiff_punish", 2, -11, .20, HIT, lambda v:
        .38 * v.band(2850, .021) + layer(v, "off_whiff_punish_02", 12, .88, .27, 930)),
    ("proj_kunai_throw", 2, -4, .18, SWELL, lambda v:
        v.air(1600, 6900, .14, .09, 2) + .46 * v.sweep(2600, 1350, .115) * decay(v.t, .18)),
)

UNARMED = (
    ("unarmed_punch_hit", 3, -3, .16, HIT, lambda v: strike(v, .88, 1950)),
    ("unarmed_punch_heavy", 2, -1.5, .32, HIT, lambda v:
        strike(v, 1.12, 1520) + .80 * layer(v, "wpn_iwakudaki_hit_blunt_02", 0, 1.14, .45)),
    ("unarmed_kick_hit", 3, -3, .20, HIT, lambda v:
        strike(v, 1.06, 1120) + .45 * layer(v, "def_guard_break_foe_01", 129, 1.21, .20)),
    ("unarmed_kick_heavy", 2, -1.5, .36, HIT, lambda v:
        strike(v, 1.28, 1180) + .92 * layer(v, "def_guard_break_foe_01", 131, .89, .54)),
    ("unarmed_hilt_hit", 2, -3, .18, HIT, lambda v:
        strike(v, .93) + .54 * layer(v, "wpn_onikiri_hit_light_01", 0, .78, .12)),
)


LOCOMOTION = (
    ("move_dash_ground", 3, -3.5, .22, SWELL, lambda v: v.air(500, 2600, .22, .23)),
    ("move_dash_air", 2, -3.5, .22, SWELL, lambda v: v.air(1250, 4900, .22, .20, 1.8)),
    ("move_backstep", 2, -4, .22, SWELL, lambda v: v.air(1780, 570, .22, .13, .95)),
    ("move_shadow_slide", 2, -4, .28, SWELL, lambda v: v.air(1200, 335, .28) + .22 * v.air(3600, 1650, .25, .24)),
    ("move_jump", 2, -6.5, .14, SWELL, lambda v: v.air(480, 1300, .14, .12, .9) + .29 * v.thump(135, 87, .09)),
    ("move_air_jump", 2, -6.5, .18, SWELL, lambda v: v.air(900, 2800, .18) + .16 * v.sweep(510, 970, .11) * decay(v.t, .14)),
    ("move_land_light", 2, -7, .12, HIT, lambda v: foot(v, 135, .12, .15)),
    ("move_land_heavy", 2, -5, .22, HIT, lambda v: foot(v, 155, .22, .36) + .24 * v.stone(.11)),
    ("move_heavy_step", 3, -6, .15, HIT, lambda v: foot(v, 147, .15, .25) + .24 * delay(v.knock(245, .07), .025)),
    ("move_skid", 2, -7, .22, SWELL, lambda v: v.air(1950, 615, .22, .12, .85) + .51 * v.grains(.18, 140, 810, .011)),
    ("body_bounce", 2, -7.5, .22, HIT, lambda v: foot(v, 106, .12, .11) + .48 * delay(foot(v, 122, .12, .08), .088)),
    ("body_down", 2, -7, .20, HIT, lambda v: foot(v, 100, .16, .09) + .20 * delay(v.air(970, 530, .125), .052)),
    ("throw_grab", 2, -4, .18, HIT, lambda v: v.knock(307, .14) + .58 * v.band(1600, .106) + .49 * v.thump(170, 85, .18)),
    ("throw_slam", 1, -1.5, .40, HIT, lambda v: v.blow(132, 36, .40, 1020) + .52 * v.stone(.21)),
    ("throw_nograb", 1, -5, .18, HIT, lambda v: v.knock(419, .13) + .33 * delay(v.knock(285, .11), .037) + .30 * v.band(1230, .055)),
)

WEAPONS = (
    ("wpn_bokken_hit", 2, -2, .22, HIT, wood),
    ("wpn_mumei_hit_light", 3, -3, .22, HIT, chop),
    ("wpn_mumei_hit_heavy", 2, -1.5, .38, HIT, lambda v: chop(v, 1.24, 1.08)),
    ("wpn_mumei_mikazuki_cast", 1, -2.5, .75, SWELL, lambda v: wave(v, .75, 196) + .34 * delay(v.bell(69, .49), .19)),
    ("wpn_katana_crescent_cast", 1, -3, .50, SWELL, lambda v: wave(v, .50, 466) + .48 * v.air(2800, 7100, .19)),
    ("wpn_kagetsu_hit_light", 3, -3, .25, HIT, lambda v:
        chop(v, .96, .64) + .52 * v.fire(.25) + .56 * layer(v, "wpn_kagetsu_hit_heavy_01", 118, 1.19, .42)),
    ("wpn_kagetsu_hit_heavy", 2, -1.5, .45, HIT, lambda v:
        chop(v, 1.17) + .52 * layer(v, "wpn_kagetsu_hit_heavy_01", 116, .84, .62) + .32 * v.fire(.38)),
    ("wpn_kagetsu_iai_counter", 1, -1.5, .55, HIT, lambda v:
        bind(v, 1.17, .16) + delay(chop(v, 1.06) + .42 * v.fire(.39), .063)),
    ("wpn_shizuka_saya_click", 2, -4.5, .18, HIT, lambda v: scabbard(v) + .13 * v.knock(410, .18)),
    ("wpn_shizuka_silent_cut_small", 1, -3.5, .30, HIT, lambda v:
        v.spark(.021) + .60 * v.steel(2980, .26, .55) + .81 * delay(v.air(8100, 3700, .16, .03, 2), .048)),
    ("wpn_shizuka_silent_cut_big", 1, -1.5, .65, HIT, lambda v:
        v.cut(2310, .32, .42) + delay(shock(v, .50), .135)),
    ("wpn_shizuka_iai_counter", 1, -1.5, .47, HIT, lambda v:
        chop(v, .91, 1.28) + .47 * delay(scabbard(v), .095)),
    ("wpn_tsubame_hit_light", 3, -3, .20, HIT, lambda v:
        chop(v, .79, 1.24) + .48 * v.electric(.16)),
    ("wpn_tsubame_hit_heavy", 2, -1.8, .35, HIT, lambda v:
        chop(v, .85) + delay(.79 * chop(v, 1.04) + .39 * v.electric(.21), .045)),
    ("wpn_tsubame_dash_cancel", 2, -3, .22, SWELL, lambda v: v.air(960, 6200, .22, .11, 2) + .64 * v.electric(.16)),
    ("wpn_tsubame_storm_max", 1, -2.5, .90, TONAL_SWELL, lambda v:
        v.rise(.81 * v.bell(57, 3) + v.noise("bp", 2300) * (.5 + .5 * np.cos(2*np.pi*36*v.t)), .65)
        + delay(.70 * v.electric(.17) + v.bell(81, .32) + .44 * v.bell(88, .32), .58)),
    ("wpn_mizuchi_hit_inner", 2, -3.5, .20, HIT, wood),
    ("wpn_mizuchi_hit_normal", 3, -3, .26, HIT, lambda v:
        chop(v, .97, .58) + .75 * layer(v, "art_water_coil_hit_01", 0, 1.14, .51, 360)),
    ("wpn_mizuchi_hit_tip", 2, -1.5, .38, HIT, lambda v:
        chop(v, 1.09) + .72 * layer(v, "wpn_mizuchi_hit_tip_01", 87, 1.13, .46, 710)
        + .49 * layer(v, "art_water_coil_hit_02", 0, 1, .53, 530)),
    ("wpn_mizuchi_counter_riposte", 1, -1.8, .55, HIT, lambda v:
        parry(v) + delay(.80 * chop(v) + .74 * v.water(.42), .10)),
    ("wpn_yamigama_hit_hook", 2, -3, .28, HIT, lambda v:
        chop(v, .95, .43) + .83 * delay(layer(v, "wpn_yamigama_hit_hook_01", 37, .80, .59), .017)),
    ("wpn_yamigama_hit_reap", 2, -1.5, .45, HIT, lambda v:
        chop(v, 1.12) + .83 * layer(v, "wpn_yamigama_hit_reap_01", 128, .95, .58)
        + .35 * delay(layer(v, "wpn_yamigama_hit_hook_01", 37, 1.12, .36), .056)),
    ("wpn_onikiri_hit_light", 3, -2.5, .28, HIT, lambda v:
        chop(v, 1.14, .68) + .59 * layer(v, "wpn_onikiri_hit_light_01", 0, .73, .19)),
    ("wpn_onikiri_hit_heavy", 2, -1.2, .55, HIT, lambda v:
        chop(v, 1.39, .76) + .89 * layer(v, "wpn_onikiri_hit_heavy_02", 28, .90, .60) + .29 * v.fire(.39)),
    ("wpn_onikiri_guard_crush", 2, -1.5, .55, HIT, lambda v:
        foe_parry(v) + .75 * delay(v.stone(.34), .037)),
    ("wpn_iwakudaki_hit_blunt", 3, -1.5, .40, HIT, lambda v:
        strike(v, 1.38, 920) + layer(v, "wpn_iwakudaki_hit_blunt_02", 0, .88, .58)
        + .72 * delay(layer(v, "art_earth_smash_01", 268, 1.19, .48), .012)),
    ("wpn_iwakudaki_ground_slam", 2, -1, .85, HIT, lambda v:
        v.blow(144, 32, .54, 1200) + shock(v, .82) + 1.19 * v.stone(.85)),
    ("wpn_iwakudaki_counter_anvil", 1, -1.2, .70, HIT, lambda v:
        clash(v) + delay(strike(v, 1.37, 1100) + .63 * v.stone(.49), .150)),
    ("wpn_tachi_hit_heavy", 2, -1.5, .42, HIT, lambda v:
        chop(v, 1.26, .78) + .72 * layer(v, "wpn_tachi_hit_heavy_01", 0, .84, .48, 440)),
)


RAGE_ARTS = (
    ("art_cutin_freeze", 1, -1.5, .75, SWELL, lambda v:
        v.air(760, 6800, .22, .67, 1.7) + delay(shock(v, .53) + .45 * v.bell(76, .42), .208)),
    ("art_legendary_prism", 1, -3.5, 1.10, TONAL_SWELL, prism),
    ("hud_screen_crack", 1, -2, .35, HIT, lambda v: fracture(v, .33) + .45 * delay(v.spark(.025), .026)),
    ("hud_screen_shatter", 1, -.8, 1.25, HIT, lambda v:
        fracture(v, .82) + .80 * delay(v.shards(.95), .18) + .42 * v.thump(174, 64, .32)),
    ("art_crimson_cut", 3, -2.5, .40, HIT, lambda v: v.cut(1240, .37) + .93 * v.fire(.40) + .32 * v.air(4600, 1470, .23)),
    ("art_crimson_finisher", 1, -.8, 1.40, HIT, lambda v:
        v.cut(1080, .59, 1.2) + .67 * v.fire(.53) + delay(1.13 * shock(v, 1.16) + v.fire(1.15), .135)),
    ("art_silent_stillness", 1, -4.5, 1.00, TONAL_SWELL, lambda v:
        attack(v.t, .081) * (v.bell(90, 1.00) + .18 * v.bell(97, .78))),
    ("art_silent_draw", 1, -2, .55, HIT, lambda v:
        .80 * scabbard(v) + v.air(2000, 7160, .13, .045, 1.9) + delay(v.cut(2430, .46, .38), .063)),
    ("art_silent_lattice", 3, -4, .22, HIT, lambda v:
        v.spark(.025) + .56 * v.steel(2810, .21, .63) + .38 * v.air(7600, 4200, .08, .025, 2.2)),
    ("art_silent_fall", 1, -.8, 1.50, TONAL_HIT, lambda v:
        v.cut(1760, .27, .60) + .73 * v.cut(2570, .19, .30)
        + delay(1.32 * v.gong(45, 1.45) * attack(v.t, .035), .041)),
    ("art_swallow_charge", 1, -3.5, .85, SWELL, lambda v:
        v.rise(v.sweep(123, 494, .75) + .43 * v.sweep(248, 985, .75) + .89 * v.grains(.84, 190, 3750, .012), .85)),
    ("art_swallow_bolt", 3, -2.5, .28, HIT, lambda v: v.electric(.23) + .73 * v.cut(1780, .28, .71) + .35 * v.air(1500, 6100, .12)),
    ("art_swallow_raijin", 1, -.8, 1.60, HIT, lambda v:
        thunder(v, 1.45) + .51 * delay(v.rumble(1.19), .34) + .68 * v.electric(.37)),
    ("art_hell_aura", 1, -4, .95, SWELL, lambda v:
        v.fire(.83) + .76 * v.air(355, 1380, .95, .39, .8) + .32 * v.thump(100, 63, .50)),
    ("art_hell_impact", 1, -.8, 1.45, HIT, lambda v:
        v.blow(142, 35, .77, 1120) + .78 * v.steel(429, .67) + v.fire(1.40) + .78 * delay(shock(v, 1.13), .14)),
    ("art_hell_pillar", 2, -2, .75, HIT, lambda v:
        v.blow(130, 41, .47, 1240) + v.fire(.73) + .85 * v.air(395, 3500, .69, .27, .91)),
    ("art_water_gather", 1, -4, .95, SWELL, lambda v:
        v.rise(v.noise("bp", 980) * (.65 + .35 * np.sin(2*np.pi*6*v.t)) + .44 * v.noise("bp", 2900), .95)
        + .69 * delay(v.water(.53), .28)),
    ("art_water_dragon_burst", 1, -1.5, 1.20, SWELL, lambda v:
        v.water(1.16) + .88 * v.air(245, 1940, 1.20, .22, 1.7)
        + .44 * v.sweep(88, 211, .64) * attack(v.t, .041) * decay(v.t, 1.2)),
    ("art_water_coil_hit", 2, -3, .35, HIT, lambda v: 1.25 * v.water(.35) + .78 * v.blow(177, 62, .23, 2040)),
    ("art_water_crash", 1, -.8, 1.45, HIT, lambda v:
        shock(v, 1.02) + 1.34 * v.water(1.27) + .62 * delay(v.air(2760, 870, 1.19, .10, .73), .21)),
    ("art_requiem_dark", 1, -4, .95, SWELL, lambda v:
        v.air(680, 245, .95, .48, 2.8) + .50 * v.air(1060, 430, .89, .51, 2)
        + .24 * v.rise(v.sweep(123, 82, .84), .95)),
    ("art_requiem_chains", 1, -2.5, .65, SWELL, lambda v:
        .68 * v.air(690, 3100, .34, .48) + .85 * v.chain(.49) + delay(v.steel(915, .22) + .71 * v.spark(.038), .425)),
    ("art_requiem_clone_cut", 3, -2.5, .35, HIT, lambda v:
        v.cut(835, .34, .81) + .40 * v.chain(.28) + .43 * v.air(1860, 430, .32, .08, 2.6)),
    ("art_earth_rise", 1, -4, 1.10, SWELL, lambda v:
        v.rise(v.noise("bp", 114) + .52 * v.noise("bp", 430) + 1.18 * v.grains(1.08, 86, 810, .025), 1.10)),
    ("art_earth_smash", 1, -.8, 1.45, HIT, lambda v:
        v.blow(154, 32, .82, 1030) + shock(v, 1.26) + 1.29 * v.stone(1.40) + .59 * delay(v.stone(.86), .42)),
    ("art_earth_wave", 2, -2, .80, HIT, lambda v:
        v.stone(.49) + v.thump(127, 42, .42) + .80 * delay(v.stone(.47), .18) + .57 * delay(v.stone(.42), .36)),
    ("art_shadows_cut", 3, -2.5, .28, HIT, lambda v:
        v.cut(1660, .23, .61) + .56 * delay(v.cut(1230, .19, .39), .051) + .31 * v.air(2540, 730, .22)),
)

def current(v, hz, length):
    """Gated transformer hum below the bright discharge of a strike."""
    p = 2 * np.pi * hz * v.pitch * v.t
    carrier = np.sin(p + .72 * np.sin(3 * p))
    return v.rise(carrier * (.70 + .30 * np.cos(2 * np.pi * 18 * v.t))
                  + .28 * v.grains(length, 116, 2480, .009), length)


def brush(v, down, length):
    # Nib crossing paper then a blunt blob of ink leaving the stroke.
    start, end = (3700, 620) if down else (740, 3420)
    stroke = v.air(start, end, length * .72, .095, 1.6)
    return stroke + .47 * v.knock(565, .054) + .78 * delay(ink(v, length * .65), length * .24)


def ink(v, length):
    # Viscous splats: short, descending formants and individual wet contacts.
    y = .64 * v.band(710, length * .67, .72) + .45 * v.thump(260, 83, length * .70)
    for at, hz in ((0, 930), (.09, 650), (.27, 1110), (.46, 740)):
        drop = v.sweep(hz, hz * .37, .049) * decay(v.t, .072)
        y += .53 * delay(drop, length * at)
    return y


def fan(v, length):
    # Three ribs unfold against the iron stop, followed by a narrow air cut.
    ribs = sum(g * delay(v.steel(hz, .076, .69), at)
               for hz, g, at in ((920, .78, 0), (1270, .63, .016), (1610, .52, .032)))
    return ribs + .65 * delay(v.air(4910, 1590, length * .76, .08), .039)


def lance(v, length, hz):
    point = v.sweep(hz, hz * .61, .063) * decay(v.t, length * .59)
    return (.66 * point + .59 * v.steel(hz * .66, length, .81)
            + .86 * v.electric(length * .65) + .56 * v.thump(187, 59, length * .52))


BOSS = (
    ("boss_phase_shift", 1, -1.5, 1.30, TONAL_SWELL, lambda v:
        v.thump(147, 36.71, .70) + 1.14 * v.gong(38, 1.45) * attack(v.t, .23) + .35 * v.bell(57, 1.16)),
    ("boss_raikon_thunder_strike", 3, -1, 1.25, HIT, lambda v: thunder(v, 1.25) + .37 * delay(v.electric(.28), .072)),
    ("boss_raikon_swing", 3, -3.5, .32, SWELL, lambda v:
        v.air(520, 3100, .32, .28) + .67 * delay(v.electric(.20), .068) + .32 * v.air(1710, 630, .29)),
    ("boss_raikon_spark", 3, -5, .20, HIT, lambda v: v.electric(.20) + .33 * v.spark(.019, 6900)),

    # Raikon
    ("boss_raikon_tell_steel", 2, -6, .19, HIT, lambda v:
        .65 * v.steel(1410, .18, .65) + .36 * v.knock(770, .04)),
    ("boss_raikon_tell_eye", 1, -5.5, .26, SWELL, lambda v:
        v.bell(80, .25) + .50 * delay(v.bell(79, .16), .053)),
    ("boss_raikon_tell_aura", 1, -6, .33, SWELL, lambda v:
        current(v, 155, .29) + .32 * v.air(650, 1680, .33)),
    ("boss_raikon_charge_blade", 2, -6.5, .29, SWELL, lambda v:
        current(v, 225, .28) + .30 * v.grains(.28, 94, 3500, .008)),
    ("boss_raikon_cloud_gather", 2, -6, .76, SWELL, lambda v:
        v.rise(v.noise("bp", 138) + .30 * v.noise("bp", 520), .76) + .43 * current(v, 93, .66)),
    ("boss_raikon_ground_wave", 2, -2.8, .48, SWELL, lambda v:
        v.air(410, 2510, .47, .14) + .74 * v.electric(.25) + .52 * v.thump(149, 55, .35)),
    ("boss_raikon_slam_fissure", 2, -1.6, .66, HIT, lambda v:
        v.blow(143, 37, .49, 1190) + .89 * v.stone(.58) + .67 * delay(v.electric(.34), .079)),
    ("boss_raikon_arc_detonate", 2, -2.2, .38, HIT, lambda v:
        v.electric(.19) + .75 * v.cut(1050, .24) + .79 * delay(shock(v, .27), .047)),
    ("boss_raikon_palm_release", 1, -2, .42, HIT, lambda v:
        v.blow(191, 54, .32, 1520) + .81 * v.air(740, 3400, .34, .05) + .68 * v.electric(.33)),
    ("boss_raikon_overload_pull", 1, -5.5, .72, SWELL, lambda v:
        v.rise(v.sweep(74, 215, .64) + .6 * v.noise("bp", 740), .72) + .44 * current(v, 116, .68)),
    ("boss_raikon_finisher", 1, -1, .94, HIT, lambda v:
        v.cut(1720, .38) + .85 * v.electric(.32) + delay(shock(v, .78) + .46 * v.plate(264, .68), .081)),
    ("boss_raikon_blink", 2, -5.2, .17, SWELL, lambda v:
        v.air(1120, 4890, .15, .12, 2.1) + .44 * v.sweep(1390, 520, .12) * decay(v.t, .16)),
    ("boss_raikon_mantle", 1, -3.3, .61, SWELL, lambda v:
        current(v, 118, .49) + v.air(560, 3570, .61, .36) + .55 * delay(v.electric(.26), .28)),
    ("boss_raikon_redline_guard", 1, -3, .38, HIT, lambda v:
        v.plate(530, .36) + .68 * v.electric(.24) + .48 * v.knock(720, .061)),
    ("boss_raikon_charge_palm", 1, -5.5, .42, SWELL, lambda v:
        current(v, 282, .41) + .30 * v.air(1540, 3900, .38, .57)),
    ("boss_raikon_arc_slice", 2, -2.9, .29, HIT, lambda v:
        v.cut(1670, .28, .48) + .54 * v.electric(.19)),
    ("boss_raikon_arc_wheel", 1, -3.5, .27, SWELL, lambda v:
        v.air(710, 3320, .27) + .58 * v.chain(.20) + .44 * v.electric(.18)),
    ("boss_raikon_mark_static", 1, -6.2, .24, SWELL, lambda v:
        current(v, 349, .24) + .22 * v.steel(1830, .11, .58)),
    ("boss_raikon_anchor", 1, -2.6, .31, HIT, lambda v:
        v.plate(465, .30) + .73 * v.knock(740, .082) + .58 * v.thump(173, 58, .23)),
    ("boss_raikon_tether", 1, -3.4, .35, SWELL, lambda v:
        v.chain(.24) + v.air(640, 2610, .35, .12) + .32 * v.electric(.16)),
    ("boss_raikon_air_shear", 2, -3.3, .31, SWELL, lambda v:
        v.air(510, 3640, .30, .13) + .44 * v.sweep(560, 245, .21) * decay(v.t, .29)),
    ("boss_raikon_ground_scrape", 1, -5.4, .24, SWELL, lambda v:
        v.air(1580, 470, .24, .09) + .54 * v.grains(.22, 124, 830, .016)),

    # Kuroe
    ("boss_kuroe_tell_seal", 2, -5.6, .30, HIT, lambda v:
        v.bell(62, .30) + .51 * v.knock(760, .055) + .24 * delay(v.bell(69, .21), .034)),
    ("boss_kuroe_brush_down", 2, -2.9, .31, HIT, lambda v:
        brush(v, True, .31)),
    ("boss_kuroe_brush_up", 1, -3, .27, HIT, lambda v:
        brush(v, False, .27)),
    ("boss_kuroe_ink_cut", 2, -2.4, .36, HIT, lambda v:
        brush(v, True, .28) + .71 * v.knock(410, .12) + .77 * delay(ink(v, .23), .071)),
    ("boss_kuroe_ink_slam", 2, -1.6, .53, HIT, lambda v:
        v.blow(156, 40, .42, 1220) + 1.25 * ink(v, .47) + .73 * delay(ink(v, .30), .12)),
    ("boss_kuroe_charge_ink", 1, -6, .41, SWELL, lambda v:
        v.rise(v.noise("bp", 620), .38) + .72 * ink(v, .39)),
    ("boss_kuroe_ink_wave", 1, -3.3, .38, SWELL, lambda v:
        v.air(420, 1750, .38, .23, 1.74) + .88 * ink(v, .32)),
    ("boss_kuroe_ink_splat", 2, -2.7, .28, HIT, lambda v:
        1.30 * ink(v, .28) + .41 * v.knock(470, .076)),
    ("boss_kuroe_redaction_bolt", 1, -1.5, .56, HIT, lambda v:
        brush(v, False, .27) + .82 * v.plate(265, .35) + delay(1.12 * ink(v, .40) + v.thump(138, 41, .42), .047)),

    # Garan
    ("boss_garan_palm_shock", 2, -2, .49, HIT, lambda v:
        v.blow(129, 39, .42, 910) + v.air(320, 1860, .29, .065) + .65 * v.stone(.45)),
    ("boss_garan_charge_earth", 2, -5.8, .51, SWELL, lambda v:
        v.rise(v.noise("bp", 106) + .57 * v.noise("bp", 440), .50) + .79 * v.grains(.48, 88, 620, .023)),
    ("boss_garan_palm_wave", 2, -2.9, .34, HIT, lambda v:
        v.thump(192, 52, .29) + v.air(420, 2150, .32, .045) + .53 * v.knock(355, .12)),
    ("boss_garan_shiko_stomp", 2, -1.4, .63, HIT, lambda v:
        shock(v, .60) + v.stone(.52) + .74 * v.knock(194, .16)),
    ("boss_garan_seiken", 1, -2.7, .23, HIT, lambda v:
        v.blow(166, 46, .23, 1440) + .59 * v.knock(267, .14)),
    ("boss_garan_gedan", 1, -3, .25, HIT, lambda v:
        v.blow(125, 43, .24, 1010) + .43 * v.air(1220, 440, .19)),
    ("boss_garan_fissure", 2, -1.7, .57, HIT, lambda v:
        v.stone(.51) + v.thump(141, 38, .42) + .79 * delay(v.stone(.37), .14)),

    # Hisame
    ("boss_hisame_tell_fan", 2, -5.7, .24, HIT, lambda v:
        v.steel(1920, .20, .58) + .45 * delay(v.bell(86, .17), .038)),
    ("boss_hisame_mist_static", 1, -6.4, .23, SWELL, lambda v:
        v.grains(.22, 126, 3460, .007) + .56 * v.air(1840, 3820, .23, .36)),
    ("boss_hisame_mist", 2, -3.4, .32, SWELL, lambda v:
        v.air(2180, 730, .31, .09, .78) + .52 * v.band(490, .12) + .27 * v.water(.23)),
    ("boss_hisame_fan_cut", 2, -3, .28, HIT, lambda v:
        fan(v, .28) + .42 * v.spark(.031)),
    ("boss_hisame_storm_fan", 2, -2.4, .36, HIT, lambda v:
        fan(v, .35) + .55 * v.water(.32) + .52 * v.steel(1730, .25)),
    ("boss_hisame_fan_wheel", 1, -3.2, .32, HIT, lambda v:
        fan(v, .22) + .67 * delay(fan(v, .20), .088)),
    ("boss_hisame_blink_mist", 1, -5.7, .19, SWELL, lambda v:
        v.air(3370, 1130, .19, .18, 1.9) + .22 * v.grains(.16, 104, 3200, .009)),
    ("boss_hisame_rain_gust", 1, -3.4, .32, SWELL, lambda v:
        v.air(750, 4200, .32) + .42 * v.water(.27)),
    ("boss_hisame_rain_cut", 2, -2.7, .25, HIT, lambda v:
        v.cut(2080, .23, .35) + .76 * v.water(.24)),
    ("boss_hisame_rain_cleave", 1, -1.6, .55, HIT, lambda v:
        fan(v, .26) + v.electric(.22) + delay(.99 * v.water(.39) + v.thump(151, 44, .36), .074)),
    ("boss_hisame_atemi", 1, -3, .21, HIT, lambda v:
        v.knock(514, .16) + .67 * v.plate(796, .14) + .49 * v.air(1750, 3500, .19)),

    # Shiden
    ("boss_shiden_tell_tip", 2, -5.5, .22, HIT, lambda v:
        v.steel(2170, .22, .62) + .34 * v.electric(.10)),
    ("boss_shiden_charge_tip", 2, -6, .31, SWELL, lambda v:
        current(v, 415, .30) + .55 * v.grains(.29, 175, 4310, .007)),
    ("boss_shiden_spear_shock", 2, -1.7, .46, HIT, lambda v:
        lance(v, .27, 1920) + delay(shock(v, .36), .040)),
    ("boss_shiden_pierce", 2, -2.9, .27, HIT, lambda v:
        lance(v, .27, 2410)),
    ("boss_shiden_storm_pierce", 2, -2.1, .36, HIT, lambda v:
        lance(v, .33, 1860) + .76 * delay(v.electric(.22), .048)),
    ("boss_shiden_rising_fang", 1, -2.7, .33, HIT, lambda v:
        lance(v, .29, 2080) + .65 * v.air(1220, 5210, .33, .18)),
    ("boss_shiden_vanguard_wave", 1, -2.9, .39, SWELL, lambda v:
        v.air(1250, 4680, .38, .14) + .82 * v.electric(.34) + .35 * v.sweep(410, 850, .27) * decay(v.t, .39)),
    ("boss_shiden_spear_bind", 1, -3, .21, HIT, lambda v:
        v.steel(848, .19) + .70 * v.knock(680, .092) + .41 * v.electric(.13)),
    ("boss_shiden_low_sweep", 1, -3.3, .28, HIT, lambda v:
        v.knock(525, .15) + .72 * v.air(2350, 740, .28, .055) + .52 * v.electric(.17)),
)

CORE = (
    ("kind_clashring", 2, -.5, .48, HIT, clash),
    ("kind_clang", 2, -1, .43, HIT, parry),
    ("kind_foeparry", 2, -1, .36, HIT, foe_parry),
    ("kind_perfectchime", 1, -6, .52, TONAL_HIT, lambda v:
        layer(v, "def_parry_perfect_02", 33, 1.12, .92, 1100) + .11 * v.bell(93, .47)),
    ("kind_gong", 1, -1.5, 1.60, TONAL_HIT, lambda v: v.gong(43, 1.60) + .35 * v.knock(294, .14)),
    ("kind_ko", 1, -1, 1.10, TONAL_HIT, lambda v: v.blow(131, 32.70, .51, 1320) + .91 * v.gong(36, 1.1)),
    ("kind_shatter", 2, -1.5, .60, HIT, lambda v: v.armour_break(227, .60, 48)),
    ("kind_hitheavy", 2, -1.5, .35, HIT, lambda v:
        strike(v, 1.24, 1300) + .74 * layer(v, "wpn_iwakudaki_hit_blunt_02", 0, 1, .47)),
    ("kind_ultimate", 1, -2, .70, SWELL, lambda v: wave(v, .34, 247) + delay(shock(v, .49), .201)),
    ("kind_counter", 1, -2, .45, TONAL_HIT, lambda v: v.bell(81, .45) + .59 * v.bell(88, .32) + .25 * v.spark(.023)),
    ("kind_crescent", 1, -2.5, .45, SWELL, lambda v: wave(v, .45, 349)),
    ("kind_slash", 3, -2.5, .22, HIT, chop),
    ("kind_hit", 3, -3, .16, HIT, strike),
    ("kind_thud", 2, -3, .25, HIT, lambda v: v.thump(136, 47, .25) + .44 * v.knock(194, .16) + .2 * v.band(860, .07)),
    ("kind_block", 2, -3.5, .18, HIT, lambda v: bind(v, .81, .13)),
    ("kind_swordwhoosh", 3, -4, .24, SWELL, lambda v: v.air(780, 4700, .24, .31, 1.8) + .35 * v.air(5600, 1860, .21, .37)),
    ("kind_grab", 1, -4, .18, HIT, lambda v: v.knock(355, .17) + .48 * v.thump(174, 72, .14) + .45 * v.band(1280, .092)),
    ("kind_punishconfirm", 1, -4.5, .18, HIT, lambda v: v.steel(2220, .18, .64) + .46 * v.spark(.016)),
    ("kind_timeslice", 1, -2, .50, SWELL, lambda v: v.air(1290, 6300, .23, .18, 2) + .65 * delay(v.steel(2250, .39, .68, .35), .084)),
    ("kind_whoosh", 3, -3.5, .26, SWELL, lambda v: v.air(625, 2350, .26, .26, 1.05)),
    ("kind_land", 2, -6.5, .14, HIT, lambda v: foot(v, 144, .14, .19)),
)

BANK = {"Defence": DEFENCE, "Unarmed": UNARMED, "Locomotion": LOCOMOTION,
        "Weapons": WEAPONS, "RageArts": RAGE_ARTS, "Boss": BOSS, "Core": CORE}
