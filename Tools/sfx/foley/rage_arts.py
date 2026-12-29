"""Rage-art recipes for bake.py. Times are seconds inside generators, ms in layers."""
import numpy as np
from scipy.signal import butter, sosfilt


CONTACTS = {
    "art_shizuka_line", "art_shizuka_cut", "art_shizuka_release",
    "art_onikiri_split", "art_onikiri_columns", "art_onikiri_burst",
    "art_mizuchi_bite", "art_mizuchi_coil", "art_mizuchi_crash",
    "art_requiem_bind", "art_earth_thud", "art_earth_columns",
    "art_kagetsu_stroke", "art_kagetsu_moon", "art_tsubame_strike", "art_tsubame_cross",
    "art_nichirin_plant", "art_nichirin_launch", "art_nichirin_pass",
    "art_nichirin_zenith", "art_nichirin_hub", "art_nichirin_slam",
}


def shape(t, attack=.001, fade=.015):
    return np.minimum(1, t / attack) * np.minimum(1, (t[-1] - t) / fade)


def tone(start, end, decay=0, attack=.002, tremor=0):
    """Glide with an optional accelerating tremor. Decay in inverse seconds."""
    def generate(t, rng):
        phase = start * t + .5 * (end - start) * t**2 / t[-1]
        tremble = 1 + tremor * np.sin(2 * np.pi * (4 * t + 5 * t**2))
        return np.sin(2 * np.pi * phase) * np.exp(-decay * t) * tremble * shape(t, attack)
    return generate


def weight(floor, decay):
    """A short pitch drop into the fundamental. Keep an octave audible on small speakers."""
    def generate(t, rng):
        phase = 2 * np.pi * floor * (t + .038 * (1 - np.exp(-t / .026)))
        return (np.sin(phase) + .3 * np.sin(2 * phase)) * np.exp(-decay * t) * shape(t)
    return generate


def noise(t, rng, lo, hi):
    band = butter(2, (lo, hi), btype="bandpass", fs=1/t[1], output="sos")
    return sosfilt(band, rng.standard_normal(len(t)))


def air(lo, hi, attack, decay, pulse=0):
    def generate(t, rng):
        x = noise(t, rng, lo, hi)
        x *= 1 + pulse * np.sin(2 * np.pi * (5 * t + 8 * t**2))
        return x * shape(t, attack) * np.exp(-decay * t)
    return generate


def water(hz, count, attack=.003, decay=1, rise=0):
    # Air entrained in a jet: many tiny cavities closing, each a short upward chirp
    # with a noisy leading lip. Sparse larger cavities read as the last heavy drops.
    def generate(t, rng):
        rate = round(1/t[1])
        x = noise(t, rng, hz * .45, hz * 3) * min(.55, count / 800)
        for at in rng.integers(0, len(t), count):
            f = hz * rng.uniform(.55, 2.1) * (1 + rise * t[at] / t[-1])
            y = x[at:at + int(rate * 22 / f)]
            u = t[:len(y)] * f
            phase = u + .012 * u**2
            lip = rng.normal(0, .55, len(u)) * np.exp(-u)
            y += rng.uniform(.3, 1) * (np.sin(2*np.pi*phase) + lip) * np.exp(-u*.26)
        return x * shape(t, attack, .04) * np.exp(-decay*t)
    return generate


def scatter(lo, hi, count, width, decay):
    """Short, irregular flecks, fading independently of the underlying impact."""
    def generate(t, rng):
        x = noise(t, rng, lo, hi)
        env = np.zeros_like(t)
        for at in rng.integers(0, len(t), count):
            y = env[at:at + round(width * rng.uniform(.3, 1) / t[1])]
            y += rng.uniform(.15, 1) * np.hanning(len(y))**2
        return x * env * shape(t) * np.exp(-decay*t)
    return generate


# Paired, slightly split modes of a bronze bell. The disc builds the upper
# modes in sequence. The zenith and the temple bell strike them together.
BRONZE = (1, 2.03, 2.46, 3.06, 4.12, 5.41, 6.38, 7.54, 8.17, 9.65, 11.07, 12.66)


def bell(hz, modes=BRONZE, decay=2):
    def generate(t, rng):
        x = np.zeros_like(t)
        for i, ratio in enumerate(modes):
            phase = 2*np.pi * hz * ratio * t
            pair = np.sin(phase) + .51*np.sin(phase * 1.006)
            x += pair * np.exp(-(decay + i * .63)*t) / (1 + .24*i)
        return x * shape(t, .001, .025)
    return generate


def spokes(t, rng):
    x = np.zeros_like(t)
    for i, mode in enumerate(BRONZE):
        # 33.3 ms between lights is too close to the bank's 30 ms retrigger
        # guard on a busy frame. This uninterrupted wind-up has no hit-stop.
        y = x[round(i / 30 / t[1]):]
        u = t[:len(y)]
        y += bell(260 * mode, (1, 2.03), 27)(u, rng) * (1 - .025 * i)
    return x


def register(cue, layer):
    def add(key, db, *layers, n=1):
        cue("RageArts", "art_" + key, n, db, *layers)

    def synth(source, length, db=0, delay=0):
        return layer(source, db, delay=delay, length=length)

    # Shizuka. Pull the air out under the latch. Nothing below the line until
    # the release, when all eight tiny glass edges come back in one breath.
    add("shizuka_hush", -5, layer("saya", 0, .97, length=102),
        layer("wood", -8, 1.2, 7, length=74), synth(air(270, 3700, .016, 10), 307, -7),
        synth(tone(1340, 840, 12), 280, -15))
    add("shizuka_line", -3.5, layer("sing", -4, 1.43, 0, 1800, 14000, 249),
        layer("edge", -3, 1.35, 0, 2100, 17500, 162, 11),
        synth(tone(3120, 2975, 14, .0004), 236, -8))
    add("shizuka_cut", -7, layer("lock", -5, 1.7, 0, 2600, 14000, 47),
        synth(bell(2230, (1, 1.73, 2.67), 51), 59), n=3)
    add("shizuka_flick", -7, layer("edge", 0, 1.7, 0, 1800, 16000, 116, 19),
        synth(scatter(4900, 15500, 5, .011, 6), 132, -6))
    add("shizuka_slide", -8, layer("grind", -4, .89, 0, 620, 7800, 630),
        layer("sing", -9, -.86, 0, 1350, 6400, 625, 534),
        synth(air(1230, 4250, .50, .8), 632, -4))
    add("shizuka_click", -4, layer("saya", 0, 1.21, length=51),
        layer("lock", -3, 1.44, 6, length=43))
    add("shizuka_release", -1, layer("snap", -4, 1.11, 0, 490, 12000, 150),
        layer("edge", 0, .67, 0, 810, 14600, 365, 22),
        synth(air(92, 410, .045, 4), 862, -1), synth(air(1600, 15000, .018, 5), 670, -5),
        *(synth(tone(2230*p, 2180*p, 5+i*.4), 875, -21) for i, p in enumerate(np.arange(.86, 1.24, .05))),
        synth(scatter(2200, 12500, 12, .069, 1.35), 968, -11, 225))

    # Onikiri. Hot iron flexes above a turbulent low register. Each column
    # has two separate stone fronts, then the single deeper vent in the middle.
    add("onikiri_furnace", -6, synth(air(75, 355, .76, 0, .32), 894),
        synth(tone(87, 176, 0, .75, .24), 890, -5),
        layer("grind", -7, -.36, 0, 120, 2100, 883, 763))
    add("onikiri_jolt", -4.5, layer("snap", 0, .63, length=158),
        layer("stone", -2, 1.1, 0, 78, 680, 201, 26), layer("grit", -6, .76, 30, length=151), n=3)
    add("onikiri_leap", -4, layer("boot", 0, .68, length=162),
        layer("thump", -2, .67), layer("air", -4, .57, 5, 110, 3600, 244, 73))
    add("onikiri_molten", -5, layer("grind", -3, -.54, 0, 160, 3900, 277, 219),
        synth(air(98, 730, .23, 0), 281), synth(water(265, 68, .17), 273, -8))
    add("onikiri_plunge", -4, layer("air", 0, .55, 0, 81, 5500, 178, 129),
        layer("ring", -7, -.41, 0, 240, 3800, 174, 125))
    add("onikiri_split", -1.8, layer("snap", 0, .53), layer("wood", -4, .47),
        layer("ring", -4, .34, 4, 190, 5400, 361), synth(weight(64, 10), 355, -1),
        layer("stone", -2, .8, 6, 85, 860, 340, 23))
    add("onikiri_slag", -5, layer("shards", 0, .58, 0, 410, 9000, 233),
        layer("wood", -2, .45, 28, length=132), synth(scatter(320, 7100, 14, .027, 3), 260, -4))
    add("onikiri_columns", -3, layer("snap", 0, .66, length=101),
        layer("stone", -1, .85, 3, 75, 1150, 177, 30), layer("wood", -3, .52, 31, length=110),
        synth(air(91, 860, .023, 9), 195, -1), synth(weight(81, 14), 192, -3), n=3)
    add("onikiri_wrench", -5, layer("grind", 0, .41, 0, 145, 4600, 148, 103),
        layer("scrape", -5, -.57, 0, 680, 10000, 143, 99))
    add("onikiri_burst", -.8, layer("snap", 0, .49), layer("thump", -1, .44),
        synth(weight(45, 4.7), 985, 2), layer("ring", -6, .31, 12, 150, 4900, 778),
        synth(air(59, 1500, .05, 3.8, .2), 1070, 1),
        layer("stone", -3, .62, 45, 65, 3300, 890, 106), layer("shards", -7, .62, 163, length=772))
    add("onikiri_crust", -8, layer("grit", -3, .61), layer("wood", -5, .59, 103, length=88),
        synth(scatter(1400, 11000, 29, .017, 2.7), 707))

    # Mizuchi. Water slaps, then boils under pressure. The roar is two
    # turbulent jets beating at different rates, with no vocal source.
    add("mizuchi_surge", -5, layer("air", -4, .84, 0, 95, 4200, 334, 128),
        synth(water(480, 445, .045, 3), 397), synth(air(240, 9300, .038, 5), 383, -3))
    add("mizuchi_wind", -5, synth(water(410, 998, .61, 0, 1.9), 821),
        synth(air(405, 3700, .68, .1, .56), 821, -3),
        layer("air", -5, -.4, 0, 90, 750, 815, 729))
    add("mizuchi_roar", -3, synth(air(126, 650, .023, 4.5, .45), 504),
        synth(air(750, 7300, .006, 5, .38), 442, -3),
        synth(water(335, 935, .031, 4, 1.5), 474, -1), layer("air", -3, .48, 0, 91, 910, 365, 54))
    add("mizuchi_bite", -2.7, layer("thump", -1, .76), layer("wood", -3, .68, length=97),
        synth(water(665, 548, .002, 12), 210), synth(air(930, 9500, .003, 19), 153, -2))
    add("mizuchi_coil", -4, layer("thump", -3, 1.18, 0, 140, 1050, 119),
        synth(water(660, 275, .004, 11, .72), 155),
        layer("air", -3, 1.02, 0, 330, 6600, 155, 35), n=3)
    add("mizuchi_climb", -5, synth(water(380, 565, .26, 1, 2.2), 481),
        layer("air", -1, -.62, 0, 120, 5300, 475, 294), synth(air(580, 5600, .28, 1, .6), 480, -4))
    add("mizuchi_dive", -4, layer("air", 0, .58, 0, 110, 3800, 148, 101),
        synth(water(480, 257, .085, 0), 147, -1))
    add("mizuchi_crash", -.8, layer("thump", -1, .62), synth(weight(49, 5.4), 905, 1),
        synth(air(72, 840, .012, 4), 901, 1), synth(air(570, 10000, .008, 4.6), 821),
        synth(water(470, 1850, .026, 3.3), 900), synth(water(960, 715, .095, 6), 540, -3, 74),
        synth(water(395, 47, .018, 1.5), 978, -6, 364))
    add("mizuchi_drain", -8, synth(water(340, 280, .03, 3.8), 794),
        synth(air(190, 3550, .08, 5), 770, -2), layer("air", -6, .72, 0, 150, 1600, 493, 109))

    # Requiem. One long chain for the cast. The three shorter answers avoid
    # repeating its second clank over the next command. The sun collapses on
    # the effect's real clock, its radius reaching zero 17.5 frames after close.
    add("requiem_rise", -7, layer("air", 0, -.69, 0, 150, 3300, 271, 211),
        layer("grit", -4, -.55, 0, 160, 8700, 272, 224), synth(water(310, 84, .215), 271, -6), n=3)
    add("requiem_bind", -6, layer("links", -2, 1.28, length=76), layer("lock", 0, .79, length=63),
        layer("scrape", -5, -1.31, 0, 580, 9000, 80, 46), n=3)
    add("requiem_taut", -4, layer("lock", 0, .56, length=120),
        layer("links", -3, -.74, 0, 320, 7300, 178, 95), layer("wood", -4, .59, 59, length=123))
    add("requiem_ash", -8, layer("grit", -2, -1.21, 0, 1400, 11500, 107, 69),
        synth(air(2100, 13700, .074, 2), 106), n=3)
    add("requiem_gather", -6, layer("air", 0, -.58, 0, 80, 2100, 225, 169),
        synth(tone(372, 123, 0, .18), 216, -7))
    add("requiem_leap", -5, layer("boot", -5, .88, length=98),
        layer("edge", -2, -.67, 0, 360, 9700, 161, 104), synth(air(95, 760, .095, 1), 158))
    add("requiem_scythes", -3.5, layer("ring", 0, -.6, 0, 290, 8400, 209, 165),
        layer("sing", -2, -.45, 28, 480, 9500, 184, 144),
        layer("air", -1, -.55, 0, 100, 3700, 221, 158))
    add("requiem_eclipse", -5, layer("scrape", -2, -.81, 0, 590, 9200, 290, 264),
        synth(air(125, 4800, .26, 0), 293), synth(tone(320, 62, 0, .26), 294, -3))

    # Earthsplitter. The old rise now runs once, under a full 72-frame lift.
    # Four dry fractures leave room for both held poses. The late stone tails
    # use staggered grit and broken slabs clear of the original smash's attack.
    add("earth_thud", -4, layer("wood", -2, .47), layer("thump", -1, .64),
        layer("stone", 0, .67, 0, 74, 690, 317, 21))
    add("earth_strain", -6, synth(air(58, 295, 1.18, 0, .57), 1200),
        synth(tone(56, 90, 0, 1.15, .65), 1200, -3),
        layer("grind", -6, -.39, 0, 110, 1650, 1178, 1026))
    add("earth_slab", -4, layer("snap", 0, .57, length=141),
        layer("stone", -1, .74, 0, 84, 2250, 157, 18), layer("grit", -4, .68, 28, length=135), n=3)
    add("earth_leap", -3, layer("boot", 0, .57, length=212), layer("thump", -1, .43),
        layer("air", -2, .45, 0, 69, 4200, 420, 121), layer("grit", -5, .55, 70))
    add("earth_plunge", -4, layer("air", 0, .42, 0, 69, 5100, 277, 202),
        layer("edge", -5, .61, 0, 180, 7800, 270, 201))
    add("earth_wrench", -4.5, layer("scrape", -4, .56, 0, 150, 3600, 381, 242),
        layer("stone", -1, -.66, 0, 96, 1450, 395, 324),
        layer("snap", -1, .57, 318, length=126), layer("grit", -4, .79, 288, length=154))
    add("earth_whirl", -3.5, layer("air", 0, .43, 0, 65, 4500, 377, 113),
        layer("edge", -4, .41, 169, 370, 7300, 417, 282),
        synth(air(120, 1550, .13, 1.2, .36), 584, -4))
    add("earth_columns", -3, layer("snap", -1, .42), layer("stone", 0, .51, 18, 110, 3200, 1117, 93),
        layer("wood", -2, .38, 105), layer("shards", -5, .4, 169, 240, 6800, 1214),
        synth(scatter(115, 1550, 58, .092, 1.5), 1357, -2, 279))
    add("earth_depth", -2, synth(weight(36, 2.85), 1815),
        synth(air(33, 162, .07, 2.55, .25), 2020, -3),
        layer("roll", -8, .67, 123, 37, 250, 1982, 127))

    # Crimson Moon's strokes are close and wet. Only the split excites the
    # low, rapidly damped gong. Dry flecks keep lifting out after it closes.
    add("kagetsu_guard", -5, layer("lock", 0, .81, length=86), layer("saya", -5, 1.25, 10, length=77))
    add("kagetsu_draw", -5, layer("sing", 0, .96, 0, 810, 10000, 98),
        layer("edge", -4, 1.11, 0, 150, 8200, 97, 59))
    add("kagetsu_stroke", -3.6, layer("snap", -3, .96, length=86),
        layer("edge", 0, .93, 0, 320, 10000, 164, 12),
        synth(water(633, 134, .009, 14), 151, -1), layer("grit", -4, .85, 13, length=153), n=2)
    add("kagetsu_slide", -8, layer("grind", 0, 1.24, 0, 620, 7600, 224, 140))
    add("kagetsu_click", -5, layer("saya", 0, .92, length=72), layer("wood", -6, 1.39, 7, length=62), n=2)
    add("kagetsu_breath", -11, layer("air", 0, -.76, 0, 410, 3300, 149, 63))
    add("kagetsu_lunge", -4, layer("lock", -3, .97, length=54),
        layer("edge", 0, 1.22, 0, 410, 13200, 91, 46), layer("sing", -5, .79, length=96))
    add("kagetsu_moon", -1, layer("snap", -2, .7, length=134), layer("ring", -6, .39, length=211),
        synth(bell(103, (1, 1.43, 2.51, 3.74, 5.62), 11), 385),
        synth(weight(63, 13), 327, -2), layer("edge", -3, .69, 0, 410, 11000, 166, 15),
        synth(scatter(2600, 11600, 28, .021, 2.8), 515, -10, 175))

    # Twin fangs. High-pass even the snaps. The only low air is the
    # compact storm front behind the two crossing discharges.
    add("tsubame_arc", -6, layer("spark", 0, 1.46, 0, 1800, 15900, 53),
        synth(scatter(3000, 16400, 7, .004, 14), 57, -3), n=3)
    add("tsubame_ground", -7, layer("short", -1, 1.74, 0, 1350, 13800, 53),
        layer("lock", -4, 1.35, 0, 950, 12400, 46), n=2)
    add("tsubame_strike", -3, layer("spark", 0, 1.24, 0, 780, 15000, 103),
        layer("snap", -1, 1.31, 0, 530, 10300, 93), synth(tone(2920, 710, 40), 111, -8),
        synth(scatter(2800, 14200, 12, .007, 15), 119, -3), n=3)
    add("tsubame_static", -9, synth(air(5400, 15400, .018, 23), 48),
        layer("spark", -2, 1.71, 0, 3700, 16000, 43))
    add("tsubame_cross", -.9, layer("snap", 0, .71, length=157),
        layer("spark", -3, 1.25, 7, 610, 15700, 135),
        layer("clap", 1, 1.12, 5, 81, 8800, 436, 42),
        synth(weight(57, 9), 459), layer("roll", -4, 1.22, 61, 48, 690, 533, 74))

    # Yari. The four turns raise the edge but pull the axle down. The chord
    # has nine extra frames for zenith hit-stop and cuts off at the standstill.
    add("nichirin_plant", -3.5, layer("wood", -1, .68), layer("lock", -2, .81),
        synth(bell(189, decay=10), 312, -3), synth(weight(77, 15), 239, -3))
    add("nichirin_spokes", -7, synth(spokes, 461), layer("grit", -6, -.53, 0, 710, 6600, 352, 213),
        layer("grind", -9, .69, 78, 410, 4200, 379, 226))
    add("nichirin_rip", -4, layer("scrape", -1, .8, 0, 210, 4600, 187, 54),
        layer("snap", -3, .81, length=135), layer("air", -2, .64, 4, 130, 6700, 314, 98))
    add("nichirin_launch", -2.6, layer("wood", -2, .72), layer("thump", 0, .66),
        synth(bell(231, decay=5), 505, -3), layer("air", -4, .57, 0, 95, 6700, 350, 46))
    add("nichirin_braid", -6, layer("grit", -1, .94, 0, 480, 7200, 88, 53),
        layer("edge", 0, 1, 0, 650, 9700, 91, 62), n=3)
    add("nichirin_pass", -3, layer("wood", -3, .81, length=125), layer("thump", -2, .76, length=122),
        synth(bell(281, decay=8), 295), layer("ring", -8, .71, length=208), n=3)
    add("nichirin_turn", -5, synth(tone(117, 88, 3, .04, .29), 296),
        layer("grind", -5, .41, 0, 140, 1900, 291, 92), synth(air(105, 620, .061, 5), 275, -2), n=3)
    add("nichirin_zenith", -2, synth(bell(176, decay=1.5), 616),
        layer("ring", -4, .62, 0, 380, 12000, 605),
        synth(air(96, 2300, .25, 1.25, .33), 616, -3))
    add("nichirin_vault", -4, layer("boot", -2, .79), layer("air", 0, .55, 0, 72, 5700, 421, 120),
        synth(bell(349, decay=8), 385, -7))
    add("nichirin_breath", -9, synth(air(330, 4300, .069, 5), 156), synth(tone(1396, 1398, 14), 150, -11))
    add("nichirin_dive", -4, layer("air", 0, .72, 0, 71, 7200, 131, 91),
        layer("edge", -2, .84, 0, 210, 12800, 131, 97))
    add("nichirin_hub", -3, layer("lock", -1, .64, length=91), layer("wood", -3, .61, length=89),
        synth(bell(392, decay=21), 95))
    add("nichirin_slam", -.8, layer("thump", 0, .43), layer("snap", -1, .6),
        synth(weight(30, 3.15), 2024, 2), synth(bell(87, decay=1.54), 2240, 1),
        layer("ring", -5, .42, 3, 180, 9100, 1738))
    add("nichirin_pillar", -3, synth(air(79, 1940, .062, 2.9, .27), 1140),
        layer("air", -1, .33, 12, 180, 3800, 965, 180),
        synth(scatter(1500, 10900, 150, .026, 3.1), 1080, -4, 88))
    add("nichirin_sunset", -7, synth(scatter(820, 9500, 82, .018, 3.8), 661),
        layer("grit", -2, .44, length=427), synth(air(190, 3200, .04, 5), 638, -2))
    # A kill-only second tail, launched at Slam. EclipseOpens is real time,
    # independent of the length of the freeze and the subsequent slow motion.
    eclipse = 58 * 1000 / 60
    add("nichirin_eclipse", -3, synth(air(123, 630, .91, 0), 965, -13),
        synth(bell(349, decay=3), 1140, 0, eclipse),
        layer("snap", -2, 1.1, eclipse), layer("shards", -5, .87, eclipse, 900, 15200, 1012),
        synth(scatter(2700, 15000, 44, .024, 3), 944, -7, eclipse + 55))
