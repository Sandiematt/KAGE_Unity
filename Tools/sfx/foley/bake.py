"""Rebuild KAGE's one-shots from unprocessed Sound takes (numpy, scipy)."""
from pathlib import Path
import argparse
from functools import lru_cache
from tempfile import NamedTemporaryFile

import numpy as np
from scipy.io import wavfile
from scipy.signal import butter, sosfilt, resample_poly
if __package__:
    from . import arena_gadgets, boss_mix, corrupted_rem, epic_weapons, legendary_weapons, rage_arts, rare_weapons, takashi_domain, takashi_one, takashi_susanoo
else:
    import arena_gadgets, boss_mix, corrupted_rem, epic_weapons, legendary_weapons, rage_arts, rare_weapons, takashi_domain, takashi_one, takashi_susanoo

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2] / "Assets/Kage/Resources/Audio/SFX"
# the menus' sounds ship in the CoreUI Addressables group (docs/adr/0017)
MENU = HERE.parents[2] / "Assets/Kage/Content/CoreUI/Audio/SFX"
RATE = 48000
MS = RATE // 1000

# Source plate, rough entry points and maximum length, milliseconds.
CUTS = {
    # Three separate fronts of the storm, followed by the more distant rolls.
    "clap": ("storm", [1210, 2200, 4870], 1850),
    "roll": ("storm", [2820, 4640, 6920], 2140),
    "thunder": ("storm", [20, 670], 2280),
    "thump": ("body", [28, 2230, 4610], 235),
    "stone": ("weight", [140, 1980, 3790, 5570], 1040),
    "boot": ("cloth", [163, 1520, 3050, 4430, 5760], 390),
    "grit": ("cloth", [649, 1740, 3230, 4660, 5940], 195),
    "snap": ("breaks", [370], 300),
    "shards": ("breaks", [4200], 1090),
    "links": ("chain", [2930, 4850], 720),
    "scrape": ("chain", [550], 540),
    "ring": ("clang", [90, 4150], 1900),
    "saya": ("tachi", [590], 165),
    "sing": ("tachi", [1070], 800),
    "grind": ("tachi", [4250, 4790], 606),
    "coil": ("voltage", [1260], 1110),
    "short": ("voltage", [2400], 370),
    "lock": ("draw", [945, 5300], 169),
    "wood": ("wood", [1610, 3510, 5890, 340], 210),
    "spark": ("zap", [200, 2410, 4510], 410),
    "air": ("rush", [240, 1875, 3560, 5280], 420),
    "edge": ("wind", [385, 4280], 250),
}


@lru_cache(None)
def source(plate):
    rate, pcm = wavfile.read(HERE / "plates" / (plate + ".wav"))
    assert rate == RATE and pcm.dtype == np.int16
    return pcm.mean(axis=1) / 32768


@lru_cache(512)
def band(lo, hi):
    return butter(2, (lo, hi), btype="bandpass", fs=RATE, output="sos")


def norm(x):
    return x / np.max(np.abs(x))


def take(name, index, pitch, lo, hi, length, peak_ms):
    plate, starts, width = CUTS[name]
    start = starts[index % len(starts)] * MS
    raw = source(plate)[start:start + width * MS]
    onset = np.flatnonzero(abs(raw) > np.max(abs(raw)) * .065)[0]
    x = raw[max(0, onset - 24):]
    if pitch < 0:
        x = x[::-1]
    x = resample_poly(x, 100, round(abs(pitch) * 100))
    x = sosfilt(band(lo, hi), x)
    if peak_ms is not None:
        # Anchor the crest of each air pass just before the active frame.
        shift = round(peak_ms * MS) - np.argmax(abs(x))
        x = np.pad(x[max(0, -shift):], (max(0, shift), 0))
    x = x[:length * MS].copy()
    attack = min(len(x), 12 if peak_ms is None else 6 * MS)
    x[:attack] *= np.linspace(0, 1, attack)
    fade = min(len(x) // 2, MS * min(110, length // 3))
    x[-fade:] *= np.linspace(1, 0, fade) ** 2
    return norm(x)


def render(layers, level, variant, seed=0):
    mix = np.zeros(2300 * MS)
    rng = None
    for name, db, pitch, delay, low, high, duration, anchor in layers:
        # Alternate the dry crack, body and edge balance as well as the take.
        if name in ("snap", "ring", "edge"):
            db += (0, -2.8, 1.2, -.5, .8)[variant]
        elif name == "thump":
            db += (0, 1.8, -1.5, .5, -1)[variant]
        speed = pitch * (1, .973, 1.042, .943, 1.067)[variant]
        if callable(name):
            # Synth layers have their own pitch curves, envelopes and seeded variation.
            if rng is None:
                rng = np.random.default_rng([seed, variant])
            x = norm(name(np.arange(duration * MS) / RATE, rng))
        else:
            x = take(name, variant, speed, low, high, duration, anchor)
        at = round(delay * MS)
        mix[at:at + len(x)] += x * 10 ** (db / 20)
    y = mix[:np.flatnonzero(abs(mix) > .0004)[-1] + MS * 12]
    y = np.tanh(norm(y) * 1.35)
    y[-MS * 10:] *= np.linspace(1, 0, MS * 10)
    return np.rint(norm(y) * 32768 * 10 ** (level / 20)).astype("<i2")


def layer(name, db=0, speed=1, delay=0, lo=45, hi=16000, length=700, peak=None):
    return name, db, speed, delay, lo, hi, length, peak


def sub(db=-5, speed=1, length=305):
    return layer("stone", db, speed, 3, 45, 150, length)


def body(db=-4, speed=1):
    return layer("thump", db, speed, 1, 200, 600, 180)


def bite(name="snap", db=-6, speed=1, delay=0):
    return layer(name, db, speed, delay, 1500, 4000, 123)


def sheen(name="links", db=-12, speed=1, delay=8):
    return layer(name, db, speed, delay, 7200, 18000, 375)


def steel(speed=1, db=-3, length=500, delay=0):
    return layer("ring", db, speed, delay, 420, 12500, length)


def swoosh(speed=1, db=-4, peak=45, delay=0):
    return layer("air", db, speed, delay, 75, 6400, 410, peak)


def slice_(speed=1, db=-4, peak=30, delay=0):
    return layer("edge", db, speed, delay, 520, 15800, 260, peak)


BANK = {}


def bell(hz, length, db=0, swell=2, delay=0):
    """Nagi's bell: a wide old casting. Its partials are uneven, each a pair a little apart, so it beats as it dies."""
    def modes(t, rng):
        y = np.zeros_like(t)
        for ratio, amp, decay in ((.5, .26, 2.6), (1, .74, 3.4), (1.009, .38, 3.7), (1.19, .30, 5), (1.51, .24, 6.5), (2.01, .33, 7.5), (2.63, .17, 11), (3.99, .09, 19)):
            y += amp * np.sin(2 * np.pi * hz * ratio * t + rng.uniform(-.3, .3)) * np.exp(-decay * t * 1000 / length)
        fade = np.clip((t[-1] - t) * 1000 / 60, 0, 1)
        return y * (1 - np.exp(-t * 3000 / swell)) * fade
    return layer(modes, db, delay=delay, length=length)


def cue(folder, key, count, db, *layers):
    assert key not in BANK, key
    BANK[key] = (folder, count, db, layers)


def defence():
    def add(key, n, db, *layers):
        cue("Defence", key, n, db, *layers)

    add("def_parry_kage", 3, -.5, steel(.91, -2, 670), bite("wood", -3), sub(-6, 1.24), sheen())
    add("def_parry_perfect", 2, -1, steel(1.12, 0, 1300), steel(.67, -9, 915, 54),
        layer("snap", -5), sub(-4, .94, 440), sheen("shards", -9, 1.3, 58))
    add("def_parry_foe", 2, -2, steel(.55, -2, 395), layer("links", -3, .79), body(), bite("snap"))
    add("def_bokken", 3, -3, layer("wood", 0, .85), body(), bite("lock"))
    add("def_armour_hit", 3, -3, layer("links", -2, .62), steel(.43, -5, 215), body(), bite("wood"))
    add("def_chip", 2, -9, layer("snap", -2, 1.4, 22, 800, 13500, 96), sheen("shards", -6, 1.6, 30))
    add("def_block_blade", 3, -4, steel(.72, -2, 138), layer("wood", -2, .62), body(-6), sheen("links", -13))
    add("def_block_blunt", 2, -4, layer("wood", -1, .55), layer("thump", -2, .85), bite("lock"))
    add("def_counter_catch", 2, -3, layer("lock"), steel(.79, -5, 260, 13), body())
    add("def_sword_break", 1, -2, layer("snap"), layer("shards", -3, 1.21, 24), steel(.75, -5, 150))
    for foe in (False, True):
        add("def_guard_break_foe" if foe else "def_guard_broken_player", 2 if foe else 1, -1.8,
            layer("snap"), body(-3, .68), sub(-3, .82, 480), layer("shards", -3, 1 if foe else .61, 38),
            steel(1.04 if foe else .46, -7, 460, 7), steel(1.56 if foe else .31, -9, 510, 122))
    add("def_answer_tell", 1, -4, layer("lock"), steel(1.2, -6, 256, 12))
    add("tell_light", 2, -5, layer("lock"), steel(1.36, -10, 105))
    add("tell_heavy", 2, -4, layer("wood", -2, .69), layer("scrape", -6, 1.45, 0, 860, 12500, 205), steel(.62,-8,192))
    add("tell_danger", 2, -3, bite("links", 0), steel(.88, -4, 125), steel(1.23, -4, 140, 74))
    add("def_perfect_dodge", 2, -3, swoosh(.77, -1), slice_(1.22, -5), steel(1.16, -9, 640, 78))
    add("off_combo_edge", 2, -6, layer("links", -4, 1.47), slice_(1.55, -4), sheen("scrape"))
    add("off_counter_hit", 2, -6, layer("snap", 0, .81), steel(.85, -8, 325), sub(-6))
    add("off_crit_accent", 2, -6, layer("shards", -2, 1.38), slice_(1.12, -3, 15))
    add("off_whiff_punish", 2, -5, layer("lock"), steel(1.09, -6, 290, 36), steel(1.63, -9, 260, 109))
    add("off_punished", 2, -6, layer("snap",0,.81), sub(-6), steel(.64,-6,210,18), steel(.42,-7,311,93))
    add("proj_kunai_throw", 2, -5, slice_(1.53), layer("links", -10, 1.4, 0, 3300, 14000, 109))
    add("combat_ko", 1, -2, layer("wood", -2, .38), sub(-2, .78, 815), steel(.54,-6,1370), layer("grit", -10, .43, 163))


def swings():
    for heavy, weight, peak in [(False, "light", 27), (True, "heavy", 58)]:
        speed = .77 if heavy else 1.23
        for family, accent in {
            "blade": [slice_(speed, -3, peak), sheen("scrape", -14)],
            "draw": [layer("lock", -6), slice_(speed * 1.16, -3, peak), steel(1.35, -15, 175)],
            "twin": [slice_(speed * 1.3, -3, peak), slice_(speed * 1.66, -6, peak, 54)],
            "chain": [layer("scrape", -4, speed * 1.5), layer("links", -7, speed, peak)],
            "spear": [slice_(speed * 1.44, -5, peak), layer("wood", -9, 1.33, 2)],
            "maul": [swoosh(speed * .65, -5, peak), layer("grit", -11, .76)],
            "cleaver": [slice_(speed * .6, -6, peak), steel(.49, -14, 200, peak)],
            "wood": [slice_(speed * .75, -9, peak), layer("grit", -12)],
            "fist": [layer("grit", -10, speed * 1.35), slice_(speed, -13, peak)],
        }.items():
            cue("Weapons", "swing_" + family + "_" + weight, 3, -5 if heavy else -6.5,
                swoosh(speed, -2, peak), *accent)


def hits():
    for limb, pitch in [("punch", 1.08), ("kick", .84)]:
        for heavy in [False, True]:
            p = pitch * (.81 if heavy else 1)
            cue("Unarmed", f"unarmed_{limb}_" + ("heavy" if heavy else "hit"), 2 if heavy else 3,
                -2.6 if heavy else -4, layer("thump", 0, p), bite("snap", -7, p), body(-7, p),
                sub(-5 if heavy else -12, p * 1.37, 250), sheen("grit", -14, p))
    cue("Unarmed", "unarmed_hilt_hit", 2, -4, layer("wood"), body(), layer("thump", -4))
    for weapon, speed, signature in [
        ("nichirin", 1.22, [steel(1.31, -8, 380), layer("wood", -5, 1.16), sheen("spark", -9, 1.11, 43)]),
        ("mumei", 1, [steel(.84, -12, 215)]),
        ("kagetsu", 1.15, [layer("spark", -8, 1.52), steel(1.16, -11, 300)]),
        ("shizuka", 1.35, [layer("lock", -4), steel(1.23, -10, 157, 26)]),
        ("tsubame", 1.42, [bite("wood", -6, 1.37, 47), slice_(1.61, -7, 54)]),
        ("onikiri", .69, [layer("snap", -4, .67), steel(.47, -9, 310)]),
        ("tachi", .82, [steel(.71, -7, 480), layer("wood", -6, .65)]),
    ]:
        for heavy in [True, False]:
            cue("Weapons", f"wpn_{weapon}_hit_" + ("heavy" if heavy else "light"), 2 if heavy else 3,
                -2.4 if heavy else -4, layer("thump", -1, .78 if heavy else 1.1), bite("snap", -5, speed),
                slice_(speed, -6, 14), sub(-5 if heavy else -12, 1.23), sheen("links", -13, speed), *signature)

    def add(key, n, db, *layers):
        cue("Weapons", "wpn_" + key, n, db, *layers)

    add("bokken_hit", 2, -4, layer("wood", -3, .71), layer("thump"), body())
    add("iwakudaki_counter_anvil", 1, -3, steel(.46, -1, 660), sub(-3), bite())
    add("iwakudaki_hit_blunt", 3, -2, layer("thump", 0, .61), layer("wood", -4, .53), sub(-3), bite())
    add("mizuchi_hit_inner", 2, -4, layer("wood", -1, .84), layer("thump", -2, .88), bite("wood"))
    add("mizuchi_hit_normal", 3, -3, layer("wood", -4), layer("thump"), slice_(1.5,-6,12), steel(.77,-11,178))
    add("mizuchi_hit_tip", 2, -2.5, layer("thump", -2), bite("wood", -2, 1.32), steel(1.18,-7,413), sub())
    add("yamigama_hit_hook", 2, -3, layer("links", -3), layer("thump"), bite())
    add("yamigama_hit_reap", 2, -2, layer("links", -3, .72), layer("thump", 0, .73), sub(), slice_(.74))
    add("onikiri_guard_crush", 2, -3, layer("snap", -2, .61), layer("wood", -2, .7), sub(-4), sheen())
    add("shizuka_saya_click", 2, -5, layer("lock"), layer("wood", -9, 1.24, 18))
    add("shizuka_silent_cut_small", 1, -4, slice_(1.38), bite("lock"), sheen("scrape"))
    add("shizuka_silent_cut_big", 1, -3, slice_(.89), steel(1.11, -6), sub(), layer("lock"))
    add("katana_crescent_cast", 1, -4, slice_(.78), swoosh(.64), steel(.81, -9, 620, 40))
    add("tsubame_dash_cancel", 2, -5, slice_(1.6), swoosh(1.25), sheen())
    add("tsubame_storm_max", 1, -4, layer("spark"), steel(1.25, -6), swoosh(1.24))
    for key, speed in [("kagetsu_iai_counter", 1.05), ("shizuka_iai_counter", 1.32), ("mizuchi_counter_riposte", .76)]:
        add(key, 1, -3, layer("lock", -2, speed), steel(speed, -4, 350, 24), slice_(speed))
    cue("RageArts", "art_requiem_chains", 1, -4, layer("links", -1, .7), layer("scrape", -4, .62, 91))
    cue("RageArts", "art_requiem_clone_cut", 3, -3, layer("thump"), slice_(1.42), layer("links",-6), steel(.62,-9))

def movement():
    def add(key, n, db, *layers):
        cue("Locomotion", key, n, db, *layers)

    add("move_walk_step", 5, -2, layer("boot", 0, 1.02, 0, 80, 9200, 196), sheen("grit", -13))
    add("move_run_step", 5, -2, layer("boot", 0, .95, 0, 70, 11000, 145), body(-7), layer("grit", -10, 1.46, 35))
    add("move_heavy_step", 3, -3, layer("boot", 0, .77), body(-4), sub(-8, 1.5, 155), sheen())
    add("move_skid", 2, -4, layer("grit", 0, .66), layer("scrape", -8, 1.3))
    add("move_jump", 2, -4, layer("boot", -2, 1.45), swoosh(1.45, -4, 65))
    add("move_air_jump", 2, -5, swoosh(1.39), slice_(1.3, -8, 73))
    add("move_land_light", 2, -4, layer("boot"), layer("grit", -7, 1.2, 32))
    add("move_land_heavy", 2, -3, layer("boot", -2, .83), sub(-3), body(), layer("grit", -9, .78, 60))
    add("move_dash_air", 2, -4, swoosh(1.16, 0, 36), slice_(1.14, -8, 52))
    add("move_dash_ground", 3, -4, swoosh(.92, 0, 42), layer("boot", -5, 1.45), layer("grit", -7, .72, 35))
    add("move_shadow_slide", 2, -4, swoosh(.65), layer("grit", -3, .54), slice_(.59, -10))
    add("move_backstep", 2, -4, swoosh(1.34), layer("boot", -6, 1.19), layer("grit", -4, .97, 66))
    add("body_stagger", 2, -10, layer("boot", -5, .86, 54), layer("grit", -4, .72, 118), sheen("links", -12, .8, 98))
    add("body_bounce", 2, -7.5, layer("thump", 0, .69), layer("boot", -5, .68, 11), sub(-7))
    add("body_down", 2, -3, layer("boot", 0, .64), layer("grit", -4, .89, 75), body())
    add("throw_grab", 2, -4, layer("grit", -3), layer("thump", -2, 1.27), layer("lock", -7))
    add("throw_nograb", 1, -5, swoosh(1.62), layer("grit", -8, 1.18))
    add("throw_slam", 1, -2, layer("thump", -1, .68), layer("boot", -4, .7), sub(-3), bite())


def bosses():
    def boss(name, rows):
        for key, n, db, *layers in rows:
            cue("Boss", f"boss_{name}_{key}", n, db, *layers)

    def quake(speed):
        return (layer("stone", 0, speed, length=1100), layer("snap", -4, speed * .76),
                body(-4, .6), layer("grit", -9, .49, 100), sheen("shards", -12, .8, 134))

    cue("Weapons", "ultimate_stomp", 2, -1.7, *quake(.81), steel(.43, -10, 970, 55))
    cue("Weapons", "wpn_iwakudaki_ground_slam", 2, -2, *quake(.98), layer("wood", -4, .61))
    cue("Boss", "boss_phase_shift", 1, -3, steel(.58, -2, 1220), sub(-3, .89, 742), swoosh(.47, -6, 174))
    boss("garan", [
        ("charge_rush", 2, -3, layer("boot", -3, .65), swoosh(.54, -3, 83), layer("grit", -6, .61, 104)),
        ("clinch_slam", 2, -2, layer("thump", 0, .57), layer("boot", -6, .6, 18), sub(-3, .86, 436), bite()),
        ("charge_earth", 2, -4, layer("grit", -3, .54), layer("stone", -2, -.89), body()),
        ("fissure", 2, -3, *quake(1.26), layer("snap", -6, .54, 130)),
        ("gedan", 1, -4, layer("boot", -3, .62), swoosh(.67), sub()),
        ("palm_shock", 2, -3, layer("thump", 0, .69), bite(), sub(-4), swoosh(.79)),
        ("palm_wave", 2, -4, swoosh(.52), layer("grit", -5, .59, 22), sub()),
        ("seiken", 1, -4, body(), layer("thump", 0, .83), bite("wood")),
        ("shiko_stomp", 2, -2, *quake(.86), layer("spark", -8, .74, 33)),
    ])
    boss("hisame", [
        ("smoke_lob", 2, -4, layer("lock"), slice_(1.31, -4, 65), layer("scrape", -9, 1.27, 27)),
        ("atemi", 1, -4, layer("thump", 0, 1.2), bite("lock")),
        ("blink_mist", 1, -4, slice_(1.6), sheen("grit"), swoosh(1.55)),
        ("fan_cut", 2, -4, layer("lock"), slice_(1.35), sheen("scrape")),
        ("fan_wheel", 1, -4, slice_(1.08), slice_(1.32,-5,26,97), layer("scrape", -8)),
        ("mist", 2, -6, swoosh(.41, -4, 176), layer("scrape", -6, -.68)),
        ("mist_static", 1, -6, layer("scrape", -5, .51), sheen("spark", -6, .69)),
        ("rain_cleave", 1, -3, slice_(.66), layer("grit", -7, .73), steel(.81,-8)),
        ("rain_cut", 2, -4, slice_(1.24), sheen("grit",-6), layer("scrape",-8,1.47)),
        ("rain_gust", 1, -5, swoosh(.65), layer("scrape",-7,.66), sheen("grit")),
        ("storm_fan", 2, -3, layer("lock"), swoosh(.58), slice_(.74), sheen("shards",-6)),
        ("tell_fan", 2, -4, layer("lock"), layer("scrape",-5,1.65), steel(1.32,-9,170)),
    ])
    boss("kuroe", [
        ("brush_down", 2, -5, layer("grit", 0, .92), slice_(.82,-7)),
        ("brush_up", 1, -5, layer("grit", 0, -1.24), slice_(1.32,-7)),
        ("charge_ink", 1, -5, layer("scrape", -5, -.66), swoosh(.66,-3,194), layer("lock")),
        ("ink_cut", 2, -4, layer("grit",-6), slice_(.98), bite("snap")),
        ("ink_slam", 2, -3, layer("thump", -2, .67), layer("grit", -3, .49), sub()),
        ("ink_splat", 2, -4, layer("thump", -4, 1.14), layer("grit", -3, .76), sheen("snap")),
        ("ink_wave", 1, -4, swoosh(.54), layer("grit", -5, .57, 40)),
        ("redaction_bolt", 1, -4, layer("lock"), slice_(1.54), layer("scrape",-9,1.19)),
        ("tell_seal", 2, -4, layer("wood"), layer("grit", -5, .81), steel(.97,-10,240)),
    ])
    boss("shiden", [
        ("charge_tip", 2, -4, layer("wood"), layer("scrape", -5,-1), steel(1.23,-7)),
        ("low_sweep", 1, -4, swoosh(.74), layer("grit",-6), slice_(.92)),
        ("pierce", 2, -4, slice_(1.42), bite("wood"), steel(1.25,-8,175)),
        ("rising_fang", 1, -4, swoosh(1.2), slice_(1.3,-6,72), steel(.96,-7)),
        ("spear_bind", 1, -4, layer("wood",0,.8), steel(.68,-6,228)),
        ("spear_shock", 2, -3, layer("wood",0,.67), sub(), steel(.8,-5,380)),
        ("storm_pierce", 2, -3, bite("wood"), slice_(1.22), steel(.94,-6), layer("spark",-7)),
        ("tell_tip", 2, -4, layer("lock",0,1.2), steel(1.26,-7,295)),
        ("vanguard_wave", 1, -4, swoosh(.66), slice_(.83), layer("wood",-4,.71)),
    ])
    # Individual electrical discharges keep Raikon's mark, tell and impact distinct.
    def arc(speed, delay=0):
        return layer("spark", -4, speed, delay, 175, 14500)
    # The bolt cracks on the flash. Its lower front arrives behind the crack,
    # then recedes below the next tell. Keep all three in one pooled voice.
    def thunder(speed, length, db=0):
        return (layer("clap", db - 2, speed, 19, 55, 2400, min(length, 740), 90),
                layer("roll", db - 7, speed * .86, 126, 39, 445, length, 235))
    boss("raikon", [
        # Bare tachi, cloth and deck. These also accompany the early moves in later phases.
        ("blade_static", 2, -11, sheen("links", -3, 1.22), layer("sing", -7, .72, length=107)),
        ("spark", 3, -7, layer("grind", -3, 1.53, 0, 2350, 15000, 110),
         sheen("links", -4, 1.72), bite("lock", -8, 1.24)),
        ("air_shear", 2, -8, slice_(1.32, -2, 14), layer("air", -6, 1.58, 0, 430, 9800, 161, 25)),
        ("ground_scrape", 1, -6, layer("boot", -5, .88, length=131),
         layer("grit", -2, .81, 13), layer("grind", -7, .69, 7, 255, 4900, 168)),
        ("saya", 1, -7, layer("saya"), layer("wood", -5, 1.21, 5, length=83)),
        ("draw", 2, -8, layer("sing", -3, .68, length=186), layer("scrape", -6, 1.62, 0, 840, 10500, 102)),
        ("needle", 2, -9, layer("sing", -4, .82, length=149), sheen("scrape", -8, 1.55), bite("lock", -3, 1.27)),
        ("slam_stone", 2, -4, layer("stone", -3, 1.12, 0, 65, 3100, 345, 17),
         bite("snap", -2, .79), steel(.48, -7, 281), layer("grit", -8, .86, 31)),
        ("plant", 1, -4, layer("wood", -3, .65), layer("snap", -1, 1.29, 4, 225, 7700, 135),
         steel(.58, -5, 213), sub(-4, .93, 202), layer("shards", -8, .65, 32, 1400, 12300, 183)),

        # The warnings live in different registers. Keep the metal free of discharge noise.
        ("tell_steel", 2, -4, steel(.68, 0, 371), layer("sing", -7, .38, 6, 1250, 7100, 322), bite("lock", -9)),
        ("tell_eye", 1, -5, layer("sing", 0, .97, 0, 3100, 12000, 335), steel(1.73, -4, 247, 8)),
        ("tell_aura", 1, -5, layer("short", -4, 1.45, 0, 58, 1450, 254),
         layer("coil", -2, 1.78, 0, 68, 960, 386), layer("spark", -8, .68, 0, 570, 4700, 175), sub(-7, .69, 362)),

        # Storm Blade and Ascension. One air pass replaces the ordinary tachi swing.
        ("swing", 3, -5, swoosh(.94, -2, 29), slice_(.88, -5, 29),
         layer("spark", -5, 1.29, 0, 490, 12500, 154, 29)),
        ("ignite", 1, -5, layer("sing", -2, .64, 45, 1000, 11000, 985),
         steel(1.14, -5, 867, 65), layer("sing", -7, .96, 145, length=676)),
        ("ascension", 1, -3, layer("snap", -1, .88, length=112), layer("spark", -3, .85, length=101),
         sub(-3, .72, 480), *thunder(1.04, 1180, -5),
         # From the chest burst, four flashes at +8/12/16/20 frames. Each crack clears the next.
         *(layer("spark", -1-i*.5, 1.45-i*.17, round((8+4*i)*1000/60), 480, 13200, 42, 4) for i in range(4))),
        ("boot_static", 1, -8, layer("boot", -4, 1.17, length=152), layer("spark", -2, 1.54, 9, 1700, 14700, 138),
         layer("short", -7, 1.77, 56, 480, 8500, 122)),
        ("kick_arc", 1, -6, body(-3, 1.25), layer("grit", -6, 1.52),
         layer("spark", -2, 1.22, 0, 680, 10200, 144, 11)),
        ("drag", 1, -6, layer("grind", -1, .91, 0, 230, 10100, 329), layer("scrape", -7, 1.13, length=311),
         *(layer("spark", -7, speed, ms, 2200, 15400, 78) for ms, speed in [(6, 1.3), (113, 1.72), (238, 1.06)])),
        ("pillar", 2, -7, layer("stone", -5, 1.34, 0, 95, 1280, 159, 12),
         layer("spark", -2, -.97, 0, 480, 11500, 190, 58), slice_(-1.65, -4, 79), sheen("shards", -7, 1.52, 82)),
        ("gale_low", 1, -6, swoosh(.81, -2, 31), slice_(.86, -5, 31), layer("spark", -9, 1.18, 14, 880, 9800, 154)),
        ("gale_cross", 1, -5, slice_(1.31, -2, 17), slice_(.84, -4, 19, 36), arc(1.32, 22)),
        ("residue", 1, -9, layer("short", -4, .53, 117, 1100, 12500, 678),
         *(layer("spark", -3-i*2, 1.2-i*.14, ms, 2600, 15000, 165) for i, ms in enumerate([163, 385, 691, 935]))),
        ("decoy_pop", 1, -6, bite("snap", -2, 1.71), layer("spark", -2, 1.64, 0, 340, 10800, 112), body(-6, 1.7)),
        ("zenith_rise", 1, -6, swoosh(-1.22, -3, 121), layer("spark", -5, -1.07, 0, 590, 12500, 240, 148),
         layer("sing", -6, .74, 129, length=145)),
        # The falling blade has four frames until the deck hit. Leave the low end to the slam.
        ("meteor", 1, -4, layer("edge", -1, 1.81, 0, 840, 15400, 54, 33),
         layer("sing", -3, -.68, 0, 1500, 11500, 54, 29), layer("grind", -6, 1.8, 0, 3300, 15300, 54)),
        ("anchor", 1, -4, arc(.79), steel(.61), sub()),
        ("arc_detonate", 2, -3, arc(.7), layer("snap"), sub(-3)),
        ("arc_slice", 2, -4, arc(1.15), steel(.95,-7), slice_(1.05)),
        ("arc_wheel", 1, -4, arc(.96), arc(1.35,117), swoosh(.76)),
        ("blink", 2, -4, arc(1.6), slice_(1.33), layer("lock")),
        ("charge_blade", 2, -4, arc(-.68), steel(.78,-5,650), layer("lock")),
        ("charge_palm", 1, -4, arc(-.78), swoosh(.6,-5,181), body()),
        ("cloud_gather", 2, -5, arc(-.49), layer("stone",-4,-.81), layer("roll",-6,-.93,0,66,560,950,690)),
        ("finisher", 1, -2, layer("saya", -3, .91), slice_(1.46, -2, 12), layer("sing", -1, .69, 9, length=885),
         steel(.69, -5, 970, 47), layer("snap", -3, .66, 49), layer("thump", -3, .71, 51),
         layer("stone", -1, .54, 53, 39, 225, 587, 39), layer("roll", -8, .81, 84, 47, 485, 1240, 162)),
        ("ground_wave", 2, -4, arc(.82), swoosh(.61), sub(), layer("clap",-6,1.28,35,85,1300,480,85)),
        ("mantle", 1, -4, arc(.62), arc(-.62,144), steel(.6,-9,740)),
        ("mark_static", 1, -6, arc(1.13), sheen("spark", -8,.56,172)),
        # The vacuum closes just before f48 (800 ms). Keep this at unity pitch.
        ("overload_pull", 1, -4, layer("coil", -2, 1.41, 0, 55, 1450, 775),
         layer("air", -6, -.51, 0, 85, 7400, 774, 632), layer("spark", -5, -.53, 0, 760, 14500, 775, 656),
         layer("edge", -3, -.91, 591, 520, 15000, 184, 129), layer("saya", -4, .86, 733, 840, 10400, 42)),
        ("palm_release", 1, -3, arc(.78), body(), layer("thump"), sub()),
        ("redline_guard", 1, -3, arc(.99), steel(.56), layer("snap")),
        ("slam_fissure", 2, -3, arc(.58), *quake(1.1), *thunder(1.14, 841, -4)),
        ("tether", 1, -4, arc(.84), layer("links",-5,.75), swoosh(1.14)),
        ("thunder_strike", 3, -2, arc(.55), sub(-3,.71,525), layer("snap"), arc(.82,130),
         *thunder(.9, 1720)),
        ("cage", 1, -2.5, bite("snap", -1), arc(.89), arc(.62, 47), steel(.52,-8,590),
         layer("snap",-4,.7,52), *thunder(.8, 1400)),
        ("overload", 1, -2, layer("snap"), arc(.53), sub(-2,.62,780), *thunder(.71, 2070),
         # Five smaller branches walk out from the central bolt, 11 + 4n frames later.
         *(layer("spark", -6-i, 1.32-i*.12, round((11+4*i)*1000/60), 690, 10500, 119, 9) for i in range(5))),
    ])

    # Tsugumi: brittle vial lips, glass feathers opening, then their falling tips.
    boss("tsugumi", [
        ("vial", 2, -10, layer("lock",-2,1.48), steel(1.65,-5,180), sheen("shards",-7,1.35)),
        ("quill", 3, -10, slice_(1.38,-3,14), layer("shards",-5,1.34,4,3200,16200,145), sheen("links",-8,1.6,31)),
        ("wings", 2, -6, swoosh(.84,-3,61), layer("shards",-3,1.13,24,840,15000,540),
         layer("links",-7,1.48,78), sheen("shards",-9,.82,155)),
        ("shatter", 2, -5, layer("snap",-3,1.3), layer("shards",0,.94,7), body(-6,1.24), sheen("links",-6,1.4,102)),
        ("recall", 2, -8, layer("shards",-4,-1.2,0,1600,15000,228,150), slice_(-1.1,-5,83), layer("lock",-5,1.42,144)),
        ("dive", 2, -6, slice_(.84,-4,27), swoosh(.89,-5,60), layer("shards",-4,.77,0,1200,10700,255,76)),
    ])

    # Sayo: a dry scabbard count, thin silver draw and a much lower blade for Late Moon.
    boss("sayo", [
        ("tell_click", 2, -4, layer("lock",0,1.07,length=100), steel(1.26,-7,184,7)),
        ("tell_tap", 2, -4, layer("wood",0,1.18,length=135), layer("lock",-8,.83,13), body(-7,1.37)),
        ("draw", 3, -9, slice_(1.24,-3,24), layer("scrape",-6,1.6,0,1600,12200,143), steel(1.09,-8,275,24)),
        ("home", 2, -12, layer("lock",0,.9), layer("wood",-7,1.34,14,length=100)),
        ("line", 1, -9, steel(-.66,-3,388), layer("ring",-5,-.83,0,1100,6400,382,209)),
        ("fall", 3, -5, slice_(.74,-2,13), steel(.64,-4,410,12), layer("air",-6,.64,0,145,1800,284,39)),
    ])

    # Utsushi: the same gesture again, quieter and pitched down, after the mask moves.
    boss("utsushi", [
        ("blink_out", 2, -7, swoosh(-.74,-2,108), layer("wood",-6,-.81,7,260,3500,157,109)),
        ("blink_in", 2, -6, layer("wood",-3,.77), slice_(.83,-3,17), slice_(.64,-9,17,81)),
        ("mirror", 3, -12, slice_(-1.28,-4,27), slice_(.91,-7,14,80), layer("wood",-8,.73,87,length=105)),
        ("echo", 3, -7, slice_(.89,-3,12), layer("wood",-6,.93), slice_(.71,-7,12,80), layer("wood",-11,.74,80)),
        ("mask", 3, -9, layer("wood",0,.68,length=125), layer("wood",-7,.58,65,length=109), sheen("grit",-10,.72)),
        ("strings", 2, -7, bite("snap",-3,1.23), layer("scrape",-6,-1.32,0,900,9100,131,56), steel(.76,-8,353,72)),
        ("fracture", 2, -5, layer("snap",0,.8), layer("wood",-3,.46,8), layer("snap",-6,.6,82),
         layer("shards",-8,.49,96,450,6200,640), body(-5,.74)),
    ])

    # Kasane: free links on the cast, iron snapping taut only on a catch, slack on a miss.
    boss("kasane", [
        ("sickle", 2, -9, slice_(.93,-3,21), steel(.71,-7,224), layer("links",-6,.61,17,length=191)),
        ("cast", 3, -8, layer("links",-2,.83,0,740,13000,315), swoosh(.81,-5,39), layer("scrape",-5,1.22,47,length=210)),
        ("wheel", 2, -8, layer("links",-3,.71), layer("links",-5,.86,132), swoosh(.63,-5,102)),
        ("lock", 2, -5, layer("lock",0,.61), layer("links",-3,.77,6), steel(.48,-6,418), body(-5,.81)),
        ("slack", 2, -10, layer("links",-4,.59,0,300,7300,311), layer("grit",-5,.68,63), layer("boot",-6,.79,89)),
        ("haul", 2, -7, layer("scrape",-2,.69,0,210,7100,397), layer("links",-6,.83,92), body(-7,.74)),
        ("stamp", 2, -4, layer("wood",-2,.52), sub(-2,.73,515), layer("thump",-3,.64), steel(.36,-7,601,22), sheen("links",-7,.74,47)),
    ])

    # Moro. Relay, insulated cable and small dry arcs. A coil cuts off when
    # he grounds himself, leaving just the click of the switch.
    boss("moro", [
        ("relay", 2, -15, layer("lock",0,1.42,length=98), layer("coil",-6,1.27,14,320,5800,167)),
        ("whip", 3, -11, slice_(1.32,-2,37), layer("short",-5,1.27,18,350,8600,151), swoosh(1.16,-6,33)),
        ("snap", 3, -12, layer("spark",0,1.25,length=141), bite("snap",-4,1.28), body(-8,1.23)),
        ("spent", 2, -18, layer("short",-3,-1.34,0,240,5200,103), bite("lock",-5,1.26,57)),
        ("piston", 2, -11, layer("grind",-3,.91,length=162), swoosh(.77,-3,35), layer("short",-6,.68,27,length=142)),
        ("clog", 2, -10, layer("wood",-1,1.39), steel(1.86,-6,160), bite("shards",-5,1.23,12)),
        ("charge", 2, -12, layer("coil",-1,-1.07,0,138,5200,542), layer("coil",-4,1.24,197,220,7400,437), bite("lock",-7)),
        ("live", 2, -8, layer("short",0,1.03,length=256), layer("spark",-4,1.34,68), layer("coil",-6,1.17,21,200,7700,436)),
        ("discharge", 2, -6, layer("spark",-1,.72), layer("short",-4,1.11,24), body(-4,.79), layer("coil",-6,.83,30,140,6100,408)),
        ("ground", 1, -5, layer("short",0,.63,length=410), layer("spark",-3,.94,32), sub(-5,.8), layer("coil",-4,-.64,58,97,4600,458), bite("lock",-3,.67,381)),
        ("trip", 2, -11, layer("lock",-2,.81,length=108), layer("short",-5,1.53,length=88)),
        ("light", 2, -11, steel(1.64,-5,175), layer("spark",-3,1.57,16,length=167), layer("coil",-6,1.46,32,length=228)),
        ("drag", 2, -11, layer("grit",0,.68), layer("scrape",-5,.91,3,640,6300,264), layer("short",-7,.93,65,length=146)),
        ("tension", 2, -10, layer("sing",-3,-1.42,0,570,9000,316), layer("coil",-3,1.31,23,150,6400,323)),
        ("reel", 2, -10, layer("scrape",-2,1.28,length=268), layer("grind",-4,1.24,32,length=314), swoosh(1.13,-7,106)),
        ("vent", 2, -8, layer("air",-1,.79,length=362), layer("short",-4,.86), layer("grind",-5,1.42,13,530,7400,155)),
        ("copper", 2, -9, layer("lock",-2,1.16), steel(1.45,-3,224), layer("spark",-5,.91,5,length=188)),
    ])

    # Shizune, a teacher's brush: hairs on paper for a cut, the foot of the haft on the boards when she
    # has something to say, and thin steel only where the blade itself is heard.
    boss("shizune", [
        ("load", 2, -14, layer("grit",0,1.31,0,1400,9000,120), layer("saya",-9,1.22,18,900,6200,96)),
        ("stroke", 3, -11, swoosh(1.03,-2,34), layer("grit",-6,1.42,14,2100,12500,172,40), layer("scrape",-13,-1.52,0,1700,9000,150,44)),
        ("long", 2, -9, swoosh(.76,-1,46), layer("grit",-5,1.12,20,1500,11000,215,52), steel(1.31,-13,235,38)),
        ("haft", 2, -11, swoosh(.84,-3,32), layer("wood",-6,1.18,24,length=104)),
        ("dab", 3, -14, layer("grit",-2,.94,0,700,8800,118), layer("thump",-5,1.21,0,170,720,92)),
        ("lift", 2, -14, layer("grit",0,1.58,0,2400,13000,104), layer("grit",-7,1.84,73,2600,13000,62)),
        ("knock", 2, -7, layer("wood",0,.79,length=188), layer("boot",-7,1.09,2,70,520,150), steel(1.68,-16,262,6)),
        ("shut", 1, -8, layer("wood",0,.91,length=126), layer("lock",-5,.93,39), swoosh(1.24,-9,24)),
        ("free", 2, -13, layer("scrape",-2,1.09,0,420,6200,216), layer("wood",-7,1.12,92,length=112)),
        ("steel", 2, -14, steel(1.54,-1,430), layer("saya",-7,1.13)),
        ("ring", 2, -7, swoosh(.58,-1,62), layer("grit",-5,.84,16,900,10500,330,70), steel(.94,-9,520,50), body(-9,.9)),
        ("paper", 3, -8, layer("grit",0,1.72,0,2600,15000,92), layer("grit",-4,-1.38,58,1700,12000,138)),
        ("stuck", 2, -8, layer("wood",-1,.68), layer("snap",-7,.79,3,300,4200,150), sub(-9,1.02,240), layer("grit",-9,.77,41)),
        ("held", 1, -17, layer("wood",0,1.63,0,620,5200,64), layer("wood",-8,1.63,104,620,5200,58)),
        ("leap", 2, -13, layer("boot",-2,1.08,length=172), swoosh(.92,-3,58), layer("grit",-9,1.05,30)),
        ("land", 2, -10, layer("boot",0,.82,length=214), body(-7,.86), layer("grit",-7,.84,28)),
        ("deck", 2, -8, layer("stone",-1,.93,length=390), layer("wood",-4,.71), layer("grit",-5,.66,33,300,7600,240)),
        ("cloth", 2, -12, layer("grit",0,.62,0,240,3600,238), layer("grit",-5,-.71,60,300,4200,210)),
        ("cord", 1, -13, layer("scrape",-2,-1.71,0,1300,9800,214,120), layer("grit",-4,1.24,122,1200,9000,130)),
        ("right", 1, -12, layer("grit",-5,1.49,0,1800,12000,132), steel(1.93,-3,640,96)),
        ("wrong", 1, -11, layer("grit",-5,1.22,0,1400,9000,112), layer("wood",-1,.62,92,length=130), layer("wood",-3,.55,196,length=142)),
    ])

    # Nagi. A bell without a tongue: a palm first, then bronze that beats against itself. In the hush the
    # mix takes the rest away, so what is wound in cloth is only cloth and weight.
    boss("nagi", [
        ("sleeve", 2, -14, layer("grit",0,.71,0,260,4200,216), layer("grit",-6,-.83,46,320,5200,184)),
        ("toll", 3, -8, layer("thump",-6,1.33,0,170,820,84), bell(311,1240,0,4), bell(158,980,-8,8), layer("grit",-17,1.41,6)),
        ("rim", 2, -11, layer("lock",-9,.82), bell(466,620,0,2), bell(233,520,-9,5)),
        ("palm", 2, -15, layer("thump",0,.93,0,110,540,142), layer("grit",-6,.92,8,300,3600,120)),
        ("swing", 2, -12, swoosh(.61,-1,44), layer("links",-15,.71,20,300,3400,150), layer("grit",-9,.68,18,240,3200,196)),
        ("thud", 3, -10, layer("thump",0,.62,length=218), sub(-6,.97,240), layer("grit",-9,.62,10,240,2900,170)),
        ("meets", 2, -9, bell(392,700,-1,1), bell(784,330,-8,3), body(-7,1.02)),
        ("stone", 2, -7, layer("stone",-2,.86,length=430), bell(174,900,-2,4), layer("wood",-7,.62), sub(-7,.84,320)),
        ("cord", 2, -17, layer("scrape",-3,.83,0,260,3900,252), layer("links",-10,.62,38,360,4200,190)),
        ("ear", 1, -8, layer("thump",-7,1.38,0,200,900,84), bell(622,1180,0,2), bell(637,1140,-3,9)),
        ("iron", 2, -9, layer("lock",-1,.67), steel(.71,-5,340,2), layer("snap",-9,1.12,0,900,5200,92)),
        ("hush", 1, -9, layer("thump",-3,.71,length=226), bell(147,1100,-1,3), layer("air",-6,-.52,0,110,1900,720,560)),
        ("lifts", 1, -15, layer("air",0,.58,0,220,5200,540,300), bell(523,620,-9,240)),
        ("found", 1, -11, layer("thump",-5,1.18,0,170,760,82), bell(415,420,0,3), bell(554,360,-4,74)),
        ("lost", 1, -14, layer("grit",0,.74,0,260,3800,196), layer("air",-5,-.66,20,160,2100,380,60)),
        ("deaf", 1, -8, bell(349,1850,0,2), bell(356,1800,-1,7), bell(698,900,-9,4)),
        ("cloth", 2, -15, layer("grit",0,.57,0,200,3300,300), swoosh(.52,-5,96), layer("grit",-7,-.64,130,240,3000,210)),
        ("still", 1, -20, layer("air",0,-.49,0,120,1300,460,80), layer("wood",-13,.48,0,120,900,90)),
        ("note", 1, -2, layer("thump",-6,.77,length=238), bell(131,2150,0,2), bell(133.4,2100,-3,6), bell(262,1700,-5,3), bell(393,1150,-9,3), sub(-7,.7,560), layer("grit",-15,.8,20)),
        ("home", 1, -5, bell(131,1700,0,3,140), bell(196,1300,-5,40,90), layer("stone",-6,.74,150,length=520), body(-7,.7)),
    ])

    # Soma. Straw on stone, a breath, and steel that is hardly there. He never gives a cry.
    boss("soma", [
        ("foot", 3, -10, layer("air",0,1.36,0,900,5200,262,96), layer("grit",-4,1.13,0,700,7600,118), layer("boot",-9,1.32,0,120,900,96)),
        ("breath", 2, -13, layer("air",0,1.29,0,900,4800,250,92)),
        ("second", 2, -14, layer("air",0,1.52,0,1100,5600,186,64)),
        ("inward", 1, -14, layer("air",0,-1.04,0,700,4600,390,318)),
        ("still", 1, -22, layer("grit",0,1.74,0,1700,9000,70)),
        ("draw", 3, -12, layer("saya",-1,1.24,length=128), layer("sing",-5,1.48,8,2200,14500,205)),
        ("pass", 3, -13, slice_(1.44,-1,36), swoosh(1.38,-9,34)),
        ("short", 2, -14, slice_(1.76,0,16), layer("sing",-10,1.81,8,3000,15500,140)),
        ("hair", 2, -16, layer("sing",0,1.93,0,3800,16000,330), steel(2.2,-9,300)),
        ("home", 2, -14, layer("lock",0,1.31,length=92), layer("saya",-5,-1.41,0,900,7200,102,58)),
        ("eyes", 1, -21, layer("air",0,1.18,0,700,3300,210,70)),
        ("edge", 2, -14, layer("sing",-1,1.62,0,2400,15000,264), layer("lock",-11,1.62)),
        ("loose", 2, -13, layer("scrape",-4,1.41,0,900,7800,126), layer("wood",0,1.09,34,length=118)),
        ("throw", 1, -10, swoosh(.87,-1,42), layer("wood",-5,.88,52,length=150), layer("air",-6,1.26,0,900,4800,220,60)),
        ("slide", 1, -10, layer("scrape",-1,.91,0,360,5600,430), layer("wood",-6,.97), layer("wood",-9,1.06,186), layer("grit",-6,.79,40,300,6200,300)),
        ("cord", 1, -14, layer("scrape",-2,-1.62,0,1100,8800,142,112), layer("snap",-7,1.52,112,900,6400,80)),
        ("sleeve", 2, -16, layer("grit",0,.94,0,500,6200,142), swoosh(1.18,-5,34)),
        ("knock", 2, -13, layer("thump",0,1.06,length=148), layer("wood",-6,1.12,length=96)),
        ("kneel", 1, -13, layer("boot",-1,.88,length=216), layer("scrape",-9,.82,22,300,4200,190), layer("air",-3,1.02,170,700,4000,420,300)),
    ])

    # Gonryu. The wood speaks first, the weight of the straps answers it.
    boss("gonryu", [
        ("grip", 2, -15, layer("wood",0,.66,length=146), layer("grind",-7,.61,13,length=158)),
        ("swing", 3, -11, swoosh(.55,-2,38), layer("edge",-7,.54,6,100,2400,178,39)),
        ("check", 3, -13, layer("wood",-2,.49,length=153), steel(.42,-7,175,9)),
        ("settle", 2, -18, layer("grit",-3,.69), layer("links",-8,.52,17,600,4200,132)),
        ("boot", 3, -10, layer("boot",0,.61,length=253), body(-4,.73), layer("wood",-5,.54,20)),
        ("strain", 2, -10, layer("grind",0,.42,0,110,3300,572), layer("wood",-3,.41,116), steel(.29,-9,515,59)),
        ("bolt", 2, -7, layer("lock",0,.49), layer("wood",-2,.52,27), steel(.34,-5,435,33), sub(-6,.75)),
        ("drag", 2, -11, layer("scrape",-1,.62,0,165,4700,305), layer("grit",-4,.58,43)),
        ("knock", 2, -8, layer("wood",-2,.47), steel(.39,-3,490,7), layer("lock",-8,.48,84)),
        ("stud", 2, -10, layer("lock",-3,1.22), steel(1.36,-3,337), layer("wood",-6,.8,3)),
        ("break", 1, -5, layer("snap",0,.61), layer("links",-4,1.19,41), steel(.45,-6,639,13), layer("lock",-5,1.35,156), sub()),
        ("deck", 2, -6, layer("stone",0,.62,length=720), layer("wood",-3,.46), layer("snap",-4,.57,29), layer("grit",-6,.63,72)),
    ])


def core():
    cue("Core", "kind_clashring", 2, -2, steel(.74, -1, 540), steel(1.08, -6, 415, 18),
        body(-4), layer("links", -6, .83), bite("wood"))
    cue("Core", "kind_gong", 1, -4, steel(.39, -3, 1590), sub(-4, .7, 613), body())
    cue("Core", "kind_thud", 2, -4, layer("thump", 0, .75), sub(), body())
    cue("Core", "kind_whoosh", 3, -5, swoosh(1.15, 0, 30), slice_(1.22, -10))
    cue("Core", "kind_swordwhoosh", 3, -5, slice_(1.25), swoosh(.96), sheen())
    # Preserve the old public fallback names even in a build with missing spots.
    for key, src, count in [
        ("clang", "def_parry_kage", 2), ("foeparry", "def_parry_foe", 2),
        ("counter", "def_counter_catch", 1), ("crescent", "wpn_katana_crescent_cast", 1),
        ("grab", "throw_grab", 1), ("hit", "unarmed_punch_hit", 3), ("hitheavy", "unarmed_kick_heavy", 2),
        ("ko", "combat_ko", 1), ("land", "move_land_light", 2), ("perfectchime", "def_parry_perfect", 1),
        ("punishconfirm", "off_whiff_punish", 1), ("shatter", "def_guard_break_foe", 2),
        ("slash", "wpn_mumei_hit_light", 3), ("timeslice", "def_perfect_dodge", 1),
        ("ultimate", "ultimate_stomp", 1), ("block", "def_block_blade", 2),
    ]:
        _, _, db, layers = BANK[src]
        cue("Core", "kind_" + key, count, db, *layers)


def interface():
    for letter, speed in zip("kage", (.88, .98, 1.07, 1.18)):
        cue("UI", "ui_slash_" + letter, 1, -5, slice_(speed, -3, 51),
            swoosh(speed, -5, 49), steel(speed, -6, 430, 60), sheen("links", -10, speed, 60))
    cue("UI", "ui_armor_select", 2, -9, layer("lock"), sheen("links", -7, 1.16))
    for key, layers in {
        "nav_confirm": [layer("lock", 0, 1.32), body(-11, 1.6), steel(1.16,-13,117,21)],
        "nav_back": [layer("wood", 0, .79), layer("grit", -11, 1.8)],
        "armory_buy": [layer("links", -4, 1.63), layer("wood", -4, 1.28)],
        "armory_equip_armor": [layer("links", -3, .75), layer("lock", -3, .8, 105)],
        "armory_equip_weapon": [layer("scrape", -5, 1.55), layer("lock", -2, 1, 155), steel(.92,-9,290,155)],
        "armory_upgrade": [layer("wood", -4, .61), steel(.76,-3,625), sheen("shards")],
        "doc_open": [layer("grit", -3, 1.21), slice_(1.33, -10)],
        "doc_close": [layer("grit", -3, .92), body(-5, 1.34)],
        "ink_wipe": [swoosh(.8), layer("grit", -8, .69)],
        "map_card_open": [layer("lock", -5, 1.45), swoosh(1.3)],
        "map_chapter": [layer("wood", -3, .88), swoosh(.62), steel(.62,-12)],
        "results_stamp": [layer("wood", -2, .72), layer("thump", -3), sheen("grit")],
        "results_tick": [layer("lock", -2, 1.75, length=68)],
    }.items():
        cue("UI", "ui_" + key, 1, -10 if key == "results_tick" else -6, *layers)
    for key, layers in {
        "combo_milestone": [steel(1.19,-6,430), sheen("links"), layer("lock")],
        "gate_close": [layer("wood", -3, .58), layer("links",-6,.68), sub(-4,.78,450)],
        "gate_open": [layer("lock",-3,.76), layer("links",-4,.61,70), swoosh(.64,-6,155)],
        "pause_open": [layer("lock", -3, 1.2), swoosh(1.35)],
        "pause_close": [layer("lock", -3, .88), swoosh(1.07)],
        "low_hp_pulse": [sub(-3,1.35), body(-9,.78), layer("thump",-8,.7,152,60,240)],
        "prompt_show": [layer("wood", -5, 1.75), sheen("grit")],
        "prompt_clear": [layer("lock", -4, 1.32), steel(1.16,-11,183)],
    }.items():
        cue("HUD", "hud_" + key, 1, -7, *layers)



def stage():
    for key, layers in {
        "boss_phase": [steel(.49, -3, 950), layer("links", -8, .68), sub()],
        "fight_start": [layer("wood"), layer("wood", -4, .84, 89), sub(-3, .96, 400)],
        "stage_clear": [layer("lock"), steel(.89, -5, 1320), sheen("shards", -9, 1.17, 80), swoosh(.64),
                        steel(.59,-5,690,43), steel(1.18,-6,970,288)],
        "stage_fail": [layer("wood", 0, .44), layer("links", -7, .56, 110), sub(-4, .7, 745),
                       steel(.52,-6,590), steel(.35,-5,1190,228)],
        "title_card": [layer("wood", -3, .63), layer("scrape", -7, .8), steel(.56, -7, 740)],
        "wave_start": [layer("wood", 0, .86), layer("scrape", -6, 1.36), swoosh(1.14)],
        "wave_clear": [layer("lock"), steel(.87,-7,530), sheen("grit")],
    }.items():
        cue("HUD", "hud_" + key, 1, -5, *layers)
    for key, layers in {
        "clue_hint": [layer("lock",-4,1.28), steel(1.42,-8,345)],
        "dlg_advance": [layer("wood", -5, 1.53, length=85), sheen("grit")],
        "dlg_blip_normal": [layer("wood", 0, 1.75, 0, 560, 3500, 55)],
        "dlg_blip_radio": [layer("spark", 0, 1.5, 0, 1700, 4200, 72)],
        "dlg_blip_tape": [layer("lock", 0, .91, 0, 560, 4900, 60)],
        "dlg_blip_whisper": [layer("grit", 0, 1.16, 0, 1900, 8800, 65)],
        "splash_reveal": [swoosh(.7, -3, 51), slice_(.93, -5, 58), steel(.77, -4, 976, 60),
                          layer("stone", -4, 1.12, 60), layer("snap", -5, .95, 60)],
        "toast_alert": [layer("wood", 0, .94), layer("lock", -4, 1.22, 64), steel(.54,-7,155), steel(.36,-6,245,80)],
        "toast_normal": [layer("wood", 0, 1.22), steel(.86, -7, 188), steel(1.29, -6, 357, 82), sheen("links",-12,1.52,88)],
    }.items():
        cue("UI", "ui_" + key, 2 if key == "dlg_blip_normal" else 1,
            -17 if "blip" in key else -5 if "splash" in key else -8, *layers)
    cue("Ambience", "amb_thunder_distant", 2, -9, layer("thunder", 0, 1, 0, 45, 6500, 2190))


def courtyard():
    # Equal-power overlap between the end of the take and its first second.
    x = sosfilt(band(70, 11500), source("courtyard"))
    y = x[RATE:].copy()
    t = np.linspace(0, np.pi / 2, RATE)
    y[-RATE:] = y[-RATE:] * np.cos(t) + x[:RATE] * np.sin(t)
    return np.rint(norm(y) * 32768 * 10 ** (-15 / 20)).astype("<i2")


def akari():
    """Ten iron rings. Fast wrist and contact spots leave room for the live resonance layer."""
    def add(key, n, db, *layers):
        cue("Boss", "boss_akari_" + key, n, db, *layers)

    def bronze(hz, length, db=0, delay=0, swell=2):
        # Inharmonic modes. Close partials beat together, with the rim decaying first.
        def modes(t, rng):
            y = np.zeros_like(t)
            for ratio, amp, decay in ((1, .72, 4), (1.014, .31, 5), (2.67, .44, 7),
                                      (4.12, .23, 10), (5.94, .13, 18), (8.29, .08, 23)):
                phase = 2 * np.pi * hz * ratio * t + rng.uniform(-.25, .25)
                y += amp * np.sin(phase) * np.exp(-decay * t * 1000 / length)
            return y * (1 - np.exp(-t * 3000 / swell))
        return layer(modes, db, delay=delay, length=length)

    # Single bright warning, lower double warning, and the suspended purple lock.
    add("tell_gold", 2, -4, bite("lock", -1, 1.45), bronze(936, 183, -4), sheen("links", -15))
    add("tell_crimson", 2, -3, bite("wood", -2, .68), bronze(348, 310, -3),
        bite("lock", -3, .83, 65), bronze(698, 215, -6, 65), sub(-8, 1.3, 195))
    add("purple_plant", 2, -5, layer("saya", -2), bronze(582, 345, -5), bronze(617, 330, -8, 24))
    add("purple_close", 2, -4, bite("snap", -2, 1.43), slice_(1.24, -4, 20), steel(.81, -7, 214, 9))
    add("ivory_floor", 1, -5, layer("grit", -3, .67), bronze(780, 685, -5, 20, 90),
        sheen("shards", -8, .91, 36))

    # The moving sleeve, bracelets and foot contact. No impact thump until resolution.
    add("wrist", 3, -5, layer("links", -3, 1.58, 0, 950, 12400, 102),
        layer("grit", -4, 1.24, 6, 320, 7800, 117), bite("lock", -6, 1.3, 24))
    add("ring_step", 2, -3, layer("boot", -1, 1.14, length=161), bronze(1110, 183, -8, 9),
        layer("links", -8, 1.5, 12, 1200, 11000, 114))
    add("ring_whip", 3, -4, slice_(1.37, -3, 27), swoosh(1.42, -4, 35), sheen("links", -9, 1.67))
    add("ring_return", 2, -4, slice_(-1.38, -5, 17), layer("lock", -1, 1.28, 32),
        bronze(876, 219, -7, 34), layer("grit", -8, 1.35, 47))
    add("ring_saw", 2, -3, layer("grind", -2, 1.63, 0, 350, 8500, 367),
        swoosh(.83, -2, 84), sheen("links", -8), sheen("links", -10, 1.31, 112))
    add("ring_wave", 2, -3, layer("scrape", -4, .83), swoosh(.64, -1, 66), sub(-4, 1.16, 385))
    add("ring_hold", 1, -6, layer("links", -5, .68), bronze(381, 670, -6, 30, 115),
        layer("sing", -3, -.89, 0, 380, 8300, 610, 480))

    # Dry edge, short midrange body and a pitched ring. The dark halo swells under later phases.
    add("ring_clang_light", 3, -4, bite("lock", -1, 1.41), steel(1.48, -4, 135), bronze(1043, 182, -9, 4))
    add("ring_clang_mid", 3, -3, bite("wood", -2, 1.23), steel(1.09, -3, 185),
        body(-4, 1.17), bronze(697, 287, -7, 4))
    add("ring_clang_heavy", 2, -3, bite("snap", -3, .91), steel(.72, -3, 253),
        body(-3, .79), sub(-6, .94), bronze(324, 426, -7, 5))
    add("ring_tail", 3, -5, bronze(187, 650, -4, 14, 80), bronze(492, 485, -8, 23, 105),
        layer("sing", -5, .63, 27, 700, 7100, 557, 82))
    add("blade_catch", 2, -4, layer("lock", -2, .85), steel(1.29, -3, 354), sheen("links", -8, 1.54, 22))
    add("ring_burst", 2, -3, bite("snap", -2, .71), body(-3, .86), sub(-2, .8, 480),
        steel(.53, -5, 554, 12), swoosh(.62, -5, 57))
    add("prison_lock", 1, -4, layer("links", -3, .72), layer("lock", -1, .57, 46), bronze(291, 543, -7, 52))
    add("prison_shatter", 2, -3, bite("snap", -1), layer("shards", -2, 1.19, 12),
        steel(1.13, -5, 283), sub(-4, .9, 416))
    add("heart_gather", 1, -6, swoosh(-.52, -4, 330), layer("scrape", -5, -.73, 0, 180, 4700, 560, 420),
        bronze(213, 803, -4, 14, 245))
    add("heart_open", 1, -3, layer("snap"), sub(-1, .62, 694), steel(.59, -3, 700),
        layer("shards", -6, .78, 53), bronze(151, 980, -6, 13))
    # Nine short tolls follow the director's pitch ramp. The tenth has its own breaking rim.
    add("requiem_bell", 1, -4, bite("lock", -3), steel(.86, -6, 163), bronze(488, 462, -2))
    add("requiem_last", 1, -3, bite("wood", -2, .71), steel(.46, -3, 659), sub(-2, .84, 675),
        bronze(146, 1710, -4), bronze(391, 1170, -9, 11), layer("shards", -8, .76, 78))


def build(root, check=False, arts_only=False, akari_only=False, polish_only=False, rem_only=False):
    BANK.clear()
    expected = set()
    if not arts_only and not rem_only:
        akari()
    if not arts_only and not akari_only:
        corrupted_rem.register(cue, layer)
    if not arts_only and not akari_only and not rem_only:
        for group in (defence, swings, hits, movement, bosses, core, interface, stage):
            group()
        rare_weapons.register(cue, layer)
        epic_weapons.register(cue, layer)
        legendary_weapons.register(cue, layer)
        for takashi in (takashi_one, takashi_susanoo, takashi_domain):
            takashi.register(cue, layer)
        boss_mix.register(cue, layer)
        arena_gadgets.register(cue, layer)
        # Retain the historical loop key for saved mix trims.
        cue("Ambience", "amb_wind_taiko_loop", 1, -15)
    if not akari_only and not rem_only:
        rage_arts.register(cue, layer)
    files = 0
    game = root.resolve() == ROOT.resolve()
    menu = MENU if game else root
    for key, (folder, count, db, layers) in BANK.items():
        if polish_only and key not in boss_mix.CONTACTS | boss_mix.PASSES and db < -2.0:
            continue
        for i in range(count):
            name = key if count == 1 else f"{key}_{i + 1:02d}"
            path = (menu if folder == "UI" else root) / folder / (name + ".wav")
            path.parent.mkdir(exist_ok=True, parents=True)
            pcm = courtyard() if key == "amb_wind_taiko_loop" else render(layers, db, i, int.from_bytes(key.encode(), "little"))
            if layers:
                pcm = boss_mix.polish(key, pcm, db, i)
                assert 20 * MS < len(pcm) < 2400 * MS and not np.any(pcm[-1]), name
            expected.add(path)
            if layers and (key in rage_arts.CONTACTS or "_hit_" in key or key.startswith(("def_parry_", "def_block_", "kind_clash", "ultimate_stomp",
                                                                                     "boss_akari_ring_clang", "boss_akari_blade_catch", "boss_akari_requiem"))):
                if np.max(np.abs(pcm[:3 * MS])) < 328:
                    raise ValueError(f"Late contact in {name}")
            rate, existing = wavfile.read(path) if path.exists() else (0, None)
            if rate != RATE or existing.dtype != pcm.dtype or not np.array_equal(existing, pcm):
                if check:
                    raise ValueError(f"Missing or out of date: {path}")
                with NamedTemporaryFile(dir=path.parent, suffix="~", delete=False) as tmp:
                    wavfile.write(tmp, RATE, pcm)
                Path(tmp.name).replace(path)
            files += 1
    # SAN-261 standalone masters have no recipes. Check the delivered files
    # in place. Never overwrite them or require them in a scratch bake.
    if game and check and not arts_only and not akari_only and not rem_only:
        for stem in (
            "Defence/def_rage_countered", "HUD/hud_rage_ready", "RageArts/art_cutin_freeze",
            "RageArts/art_earth_rise", "RageArts/art_earth_smash", "RageArts/art_earth_wave_01",
            "RageArts/art_earth_wave_02", "RageArts/art_requiem_dark", "RageArts/art_requiem_finisher",
            "RageArts/hud_screen_crack", "RageArts/hud_screen_shatter",
        ):
            path = root / (stem + ".wav")
            rate, pcm = wavfile.read(path)
            if rate != 44100 or pcm.dtype != np.int16 or pcm.ndim != 1 or not pcm.any():
                raise ValueError(f"Invalid original master: {path}")
            safe = boss_mix.ceiling(pcm)
            if not np.array_equal(safe, pcm):
                raise ValueError(f"Excess true peak: {path}")
            expected.add(path)
    if check and akari_only:
        extra = set((root / "Boss").glob("boss_akari_*.wav")) - expected
        if extra:
            raise ValueError(f"Unmanaged Akari WAVs: {extra}")
    elif check and rem_only:
        extra = set((root / "Boss").glob("boss_rem_*.wav")) - expected
        if extra:
            raise ValueError(f"Unmanaged Rem WAVs: {extra}")
    elif check and not arts_only and not polish_only:
        extra = (set(root.rglob("*.wav")) | set(menu.rglob("*.wav"))) - expected
        if extra:
            raise ValueError(f"Unmanaged WAVs: {extra}")
    print(f"{files} PCM clips in {root}")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--out", type=Path, default=ROOT)
    parser.add_argument("--check", action="store_true", help="Compare without writing")
    scope = parser.add_mutually_exclusive_group()
    scope.add_argument("--rage-arts", action="store_true", help="Only the added rage-art cues, leaving the original masters alone")
    scope.add_argument("--akari", action="store_true", help="Only Akari's ten rings")
    scope.add_argument("--rem", action="store_true", help="Only Corrupted Rem's")
    args = parser.parse_args()
    build(args.out, args.check, args.rage_arts, args.akari, rem_only=args.rem)

