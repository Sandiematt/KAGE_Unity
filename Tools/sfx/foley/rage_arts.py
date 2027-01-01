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

    for art in (kannuki, hibari, tetsugan, yamaneko, shiranui, kurokiba, nisshoku, ryujin, tenkai):
        art(add, layer, synth)


# ---- kannuki: Iron Gate ----
def kannuki(add, layer, synth):
    # Sole on the deck, then the runners drag right up to the slam.
    add("kannuki_plant", -6, layer("boot", 0, .82, length=117),
        layer("scrape", -3, .59, 16, 180, 4800, 165, 125))
    add("kannuki_shut", -2.3, layer("ring", -3, .34, 0, 95, 5100, 467),
        layer("stone", -2, .69, 0, 77, 1700, 245), synth(weight(64, 13), 315),
        layer("lock", -2, 1.17, 12, length=75), layer("lock", -5, .96, 41, length=92))
    # Each bolt seats lower and heavier. Keep the return of the latch short.
    add("kannuki_jab", -4, layer("lock", 0, 1.29, length=93),
        layer("thump", -4, 1.14, length=116), synth(bell(641, (1, 2.64, 4.57), 28), 137, -6))
    add("kannuki_elbow", -3.6, layer("wood", -2, .74, length=132),
        layer("links", -3, .86, 4, 730, 11000, 129), synth(weight(105, 24), 143, -3),
        synth(bell(473, (1, 2.31, 3.77), 21), 174, -6))
    add("kannuki_drive", -2.9, layer("thump", 0, .71, length=162),
        layer("ring", -4, .62, 0, 210, 7800, 232), layer("lock", -2, .84, 25, length=108),
        synth(weight(81, 17), 216, -3))
    add("kannuki_spring", -5, layer("lock", 0, 1.56, length=62),
        layer("saya", -2, 1.37, 21, length=76), layer("links", -6, 1.6, 32, 1800, 13200, 106))
    add("kannuki_break", -1, layer("snap", -1, .76, length=143),
        layer("thump", 0, .54, length=271), synth(weight(53, 7), 586),
        layer("ring", -4, .41, 8, 80, 7200, 653), layer("scrape", -5, .76, 43, 350, 7700, 395),
        synth(air(122, 2400, .062, 6), 509, -5, 65),
        synth(scatter(1800, 10800, 43, .018, 2.8), 718, -8, 119))


CONTACTS |= {"art_kannuki_plant", "art_kannuki_shut", "art_kannuki_jab", "art_kannuki_elbow",
             "art_kannuki_drive", "art_kannuki_spring", "art_kannuki_break"}


# ---- hibari: Lark's Turn ----
def hibari(add, layer, synth):
    add("hibari_step", -6.5, layer("scrape", -4, 1.29, 0, 240, 4500, 128, 37),
        layer("air", 0, 1.16, 0, 260, 5300, 184, 109))
    # The rod grinds to a stop between the tines. Let the two pitches beat against each other.
    add("hibari_bite", -2.8, layer("lock", -1, 1.43, length=82),
        layer("grind", -2, .94, 6, 530, 7200, 219), layer("ring", -4, 1.19, length=404),
        synth(bell(927, (1, 2.73, 5.39), 7), 436, -6))
    add("hibari_pass", -6, layer("edge", -2, 1.55, 0, 700, 13600, 144, 83),
        synth(air(280, 2600, .061, 12), 161), synth(tone(1330, 590, 15, .045), 147, -15))
    # A higher, shorter return at each hinge. The last one rings into the draw back.
    add("hibari_first", -4.2, layer("wood", -2, 1.62, length=83),
        layer("ring", -4, 1.17, 0, 750, 9700, 197), synth(weight(148, 26), 140, -4))
    add("hibari_second", -3.8, layer("saya", -1, 1.36, length=72),
        layer("thump", -3, 1.27, length=122), synth(bell(1217, (1, 2.73, 5.39), 21), 166, -4))
    add("hibari_third", -3, layer("snap", -3, 1.48, length=62),
        layer("lock", -4, 1.72, 8, length=53), synth(weight(126, 17), 194, -2),
        synth(bell(1471, (1, 2.73, 5.39), 10), 325, -4))
    add("hibari_taut", -6, layer("sing", -4, -1.24, 0, 1030, 8600, 177, 136),
        synth(tone(935, 1630, 1.7, .139, .32), 178, -7))
    # Three breaks just behind the rod. The chime carries on alone.
    add("hibari_bell", -1.2, layer("thump", -2, .79, length=193),
        layer("edge", -4, 1.13, 0, 410, 11800, 203, 19), synth(weight(83, 12), 310, -3),
        *(layer("snap", -6, rate, delay, 970, 13200, 68) for rate, delay in ((1.57, 0), (1.29, 12), (.98, 28))),
        synth(bell(514, (1, 2.04, 2.73, 3.86, 5.39, 7.13), 3.5), 1070, -1))


CONTACTS |= {"art_hibari_bite", "art_hibari_first", "art_hibari_second", "art_hibari_third", "art_hibari_bell"}


# ---- tetsugan: Oni Bulwark ----
def tetsugan(add, layer, synth):
    # The sole digs in. Two teeth meet a fraction apart, then the mask exhales.
    add("tetsugan_plant", -5.8, layer("boot", 0, .67, 0, 62, 3800, 154),
        layer("grit", -4, .52, 22, 330, 6400, 165), synth(weight(83, 19), 183, -4))
    add("tetsugan_clamp", -3.8, layer("snap", -2, .68, 0, 430, 5800, 103),
        layer("stone", 0, .92, 9, 82, 2900, 162), layer("wood", -4, .56, 23, 145, 2300, 115),
        synth(air(97, 745, .081, 3, .46), 383, -4, 32),
        synth(tone(145, 66, 4, .035, .38), 366, -6, 37))

    # A dry body blow, then the weight and scrape of the long push. Cut the drag at the wall.
    add("tetsugan_shove", -3.7, layer("thump", 0, .94, 0, 65, 4300, 148),
        layer("wood", -3, .81, 0, 430, 6900, 87), synth(weight(92, 23), 158, -3),
        synth(scatter(680, 5100, 13, .018, 6), 177, -6, 14))
    add("tetsugan_drive", -3, layer("stone", -1, .64, 0, 68, 1500, 257),
        layer("thump", 0, .59, 0, 49, 3300, 198), synth(weight(69, 13), 262, -2),
        layer("grit", -5, .37, 47, 220, 3900, 286), synth(air(91, 1220, .145, 1), 271, -6, 56))
    add("tetsugan_wall", -2.2, layer("stone", 0, .49, 0, 46, 2600, 373),
        layer("snap", -2, .42, 0, 210, 4600, 128), synth(weight(57, 11), 418, -1),
        layer("stone", -5, .83, 29, 310, 3400, 204), layer("grit", -6, .68, 69),
        synth(scatter(390, 3600, 27, .029, 5), 372, -5, 52))

    # The air crests just before the sweep. The wall bursts, then the loose pieces skip on the deck.
    add("tetsugan_wind", -4.6, layer("air", 0, .44, 0, 48, 2100, 230, 149),
        layer("grit", -5, -.63, 0, 270, 5800, 182, 131), synth(tone(58, 139, 0, .14), 175, -6))
    add("tetsugan_break", -1, layer("snap", 0, .57, 0, 180, 7400, 189),
        synth(weight(47, 6), 685), layer("stone", -1, .38, 7, 52, 1340, 611),
        layer("shards", -4, .41, 24, 335, 5100, 712),
        synth(air(74, 1680, .026, 5), 523, -4, 14),
        synth(scatter(410, 6400, 65, .023, 2.4), 867, -5, 36))
    add("tetsugan_rubble", -6.3, layer("stone", -2, 1.12, 0, 105, 3200, 149),
        layer("grit", -4, .74, 41), layer("wood", -4, .65, 98, 130, 2400, 93),
        synth(scatter(360, 4300, 34, .033, 3.7), 548, -2, 25))


CONTACTS |= {"art_tetsugan_plant", "art_tetsugan_clamp", "art_tetsugan_shove", "art_tetsugan_drive",
             "art_tetsugan_wall", "art_tetsugan_break", "art_tetsugan_rubble"}


# ---- yamaneko: Night Prowl ----
def yamaneko(add, layer, synth):
    # A cat in a dark room. Soft feet and no steel until the claws are out. The purr and
    # the zip are the only two sounds here that are made and not taken.
    def purr(t, rng):
        # 24 to 29 breaths of the throat a second, each a soft double knock, louder as the eyes open
        beat = 2 * np.pi * (24 * t + 2.5 * t**2 / t[-1])
        knock = np.maximum(0, np.sin(beat))**3 + .4 * np.maximum(0, np.sin(beat + 2.3))**5
        x = noise(t, rng, 70, 420) + .35 * noise(t, rng, 420, 1500)
        return x * knock * np.minimum(1, .25 + t / .3) * shape(t, .03, .16)

    def zip_shut(t, rng):
        # 26 teeth that meet sooner and sooner, and higher
        x = np.zeros_like(t)
        for i in range(26):
            at = t[-1] * .82 * (1 - (1 - i / 26)**1.7) if i else 0
            y = x[round(at / t[1]):]
            u = t[:len(y)]
            y += (np.sin(2*np.pi * (1650 + 72*i) * u) + rng.normal(0, .5, len(u))) * np.exp(-u * 420) * (.5 + .02*i)
        return x * shape(t, .0005, .01)

    add("yamaneko_creep", -9, layer("grit", -2, .83, 0, 190, 4200, 171), layer("boot", -6, 1.37, 96, 90, 1500, 148),
        layer("grit", -4, .94, 214, 260, 5200, 152), synth(air(120, 640, .19, 2), 352, -7))
    add("yamaneko_launch", -2.8, layer("snap", 0, 1.13, length=104), layer("thump", -2, .91),
        layer("scrape", -4, 1.27, 9, 900, 11000, 131), layer("edge", -4, 1.19, 24, 520, 12000, 158),
        layer("air", -3, .79, 12, 130, 5400, 344, 72))
    add("yamaneko_dark", -3.5, layer("air", -1, -.83, 0, 90, 3100, 118, 104), synth(weight(52, 9), 418, 0, 112),
        synth(tone(232, 61, 5, .002), 384, -5, 112), synth(bell(1730, (1, 1.52, 2.27), 16), 262, -15, 176))
    add("yamaneko_dart", -8, layer("boot", -3, 1.61, 0, 140, 2100, 73), layer("air", 0, 1.52, 0, 420, 6900, 138, 46),
        synth(tone(740, 1290, 19, .012), 117, -16, 14), n=3)
    add("yamaneko_rip", -3, layer("snap", 0, 1.34, 0, 900, 12500, 88), layer("scrape", -2, 1.12, 0, 720, 10500, 158),
        layer("edge", -3, 1.38, 21, 1100, 14500, 131), layer("snap", -5, 1.58, 27, 1500, 14000, 74),
        layer("snap", -7, 1.79, 51, 1900, 15000, 69), layer("thump", -3, 1.02, 1, 130, 980, 139),
        synth(scatter(1200, 8800, 21, .012, 7), 241, -7, 34), n=3)
    add("yamaneko_gaze", -5, synth(purr, 760), synth(tone(58, 73, 0, .36, .12), 740, -9),
        synth(bell(1180, (1, 1.52, 2.27), 9), 420, -17, 126))
    add("yamaneko_plunge", -4.5, layer("air", 0, .66, 0, 96, 6200, 236, 188), layer("edge", -3, 1.07, 0, 380, 11000, 231, 194),
        layer("scrape", -11, -1.18, 42, 1300, 9800, 188, 158))
    add("yamaneko_slam", -.9, layer("snap", 0, .74, length=148), layer("thump", -1, .52), synth(weight(43, 6.2), 742, 1),
        layer("stone", -3, .71, 4, 72, 1700, 438, 22), layer("scrape", -4, .69, 11, 240, 6200, 372, 47),
        layer("grit", -6, .64, 118, length=206), synth(scatter(420, 6200, 24, .03, 3.4), 486, -8, 96))
    add("yamaneko_shut", -5, synth(zip_shut, 188), layer("sing", -10, 1.29, 0, 1900, 13500, 176),
        layer("lock", -2, 1.27, 158, 800, 11500, 88), layer("saya", -5, 1.16, 163, length=96))


CONTACTS |= {"art_yamaneko_launch", "art_yamaneko_rip", "art_yamaneko_slam"}


# ---- shiranui: Hundred Lanterns ----
def shiranui(add, layer, synth):
    # Cold fire on a wooden axle. Flames are breath with a flutter in it, never a
    # roar; each lantern is a hollow paper note that the lotus sounds all at once.
    paper = (1, 2.76, 4.07)
    notes = [467 * 2 ** (i / 9) for i in range(12)]
    add("shiranui_kindle", -7, synth(air(310, 2700, .19, 3, .42), 463),
        layer("grit", -9, -.83, 0, 900, 9000, 236, 171), synth(tone(214, 331, 2, .16, .2), 440, -12))
    add("shiranui_whirl", -6, layer("air", 0, .93, 0, 130, 4700, 236, 139),
        layer("wood", -11, -1.12, 0, 260, 3300, 151, 118), synth(air(1900, 8200, .12, 4, .5), 229, -8), n=2)
    add("shiranui_strike", -3.4, layer("snap", -2, 1.09, 0, 620, 10800, 97),
        layer("edge", -1, 1.14, 0, 470, 12600, 148, 9), layer("wood", -4, .97, 2, 190, 3600, 121),
        synth(air(480, 5300, .004, 16, .3), 218, -5), n=3)
    add("shiranui_lantern", -8, synth(bell(587, paper, 15), 214, -3),
        synth(air(540, 3900, .034, 9, .55), 287), n=3)
    add("shiranui_hush", -9, layer("air", -2, -.61, 0, 170, 2300, 268, 31),
        synth(air(150, 880, .03, 7, .2), 391), synth(tone(391, 262, 6, .02, .15), 402, -13))
    add("shiranui_dart", -5.5, layer("sing", -5, 1.53, 0, 1500, 11800, 108),
        synth(tone(760, 2380, 5, .004), 103, -9), synth(air(1300, 9400, .051, 7), 127, -1))
    add("shiranui_crown", -4, synth(air(205, 3600, .014, 4.6, .48), 622),
        synth(bell(233, paper, 5), 590, -6), layer("thump", -7, .88, 0, 110, 900, 142),
        synth(scatter(2100, 9800, 19, .013, 4), 488, -11, 41))
    add("shiranui_surge", -4.5, layer("boot", -4, .92, length=121),
        layer("edge", -2, .86, 0, 340, 9800, 186, 141), synth(air(260, 4300, .15, 1, .35), 184, -3))
    add("shiranui_pin", -2.4, layer("thump", 0, .74), layer("wood", -1, .71, 0, 120, 4200, 163),
        layer("snap", -3, .91, 0, 420, 8600, 128), synth(weight(69, 15), 226, -3),
        synth(air(390, 4700, .009, 9, .4), 331, -8, 14))
    # The frames the twelve go off on, counted from the first: one uninterrupted take,
    # for the last of them are closer together than the bank lets a sound repeat.
    ticks = [0, 3, 5, 7, 9, 11, 12, 13, 14, 15, 16, 17]
    add("shiranui_domino", -3.6,
        *(synth(bell(hz, paper, 24), 128, -7 + .35 * i, ticks[i] * 1000 / 60) for i, hz in enumerate(notes)),
        *(layer("snap", -8 + .4 * i, 1.18 + .045 * i, at * 1000 / 60, 700, 11500, 46) for i, at in enumerate(ticks)),
        synth(air(330, 5200, .24, .2, .4), 301, -8))
    add("shiranui_lotus", -.9, layer("snap", -2, .74, length=166), layer("thump", 0, .55),
        synth(weight(54, 6), 742, 1), synth(air(118, 2900, .019, 3.6, .34), 1085),
        *(synth(bell(hz, paper, 3.4 + .3 * i), 1010, -17, 4) for i, hz in enumerate(notes[::2])),
        synth(air(2300, 12800, .05, 5.5, .3), 690, -8, 12))
    snuffs = [round(i * 2 * 1000 / 60) for i in range(12)]
    add("shiranui_snuff", -9, *(synth(air(620 - 24 * i, 3900 - 190 * i, .005, 34), 104, -.5 * i, at) for i, at in enumerate(snuffs)),
        synth(air(190, 1100, .05, 4.4, .2), 540, -7))
    add("shiranui_spark", -13, synth(bell(1864, paper[:2], 9), 366), synth(air(3100, 9600, .02, 15), 190, -11))


CONTACTS |= {"art_shiranui_strike", "art_shiranui_pin", "art_shiranui_domino", "art_shiranui_lotus"}


# ---- kurokiba: Boar's Snare ----
def kurokiba(add, layer, synth):
    # Horn and a wooden haft. The edge is never bright: what is high here is splinters
    # and worn ivory. Horn is a tube that is half full, so its modes are odd and dull.
    horn = (1, 2.71, 5.08, 7.9)

    def plough(t, rng):
        # The point catches on every plank: a knock, and what it tears between two of them
        x = noise(t, rng, 90, 760) * .55
        for at in np.cumsum(rng.uniform(.021, .037, 14)):
            y = x[round(at / t[1]):]
            u = t[:len(y)]
            y += (np.sin(2 * np.pi * rng.uniform(150, 230) * u) + rng.normal(0, .8, len(u))) * np.exp(-u * 88)
        return x * np.minimum(1, .35 + t / .12) * shape(t, .002, .09)

    def bellows(t, rng):
        # Two strokes of air over coals, the second the longer one, shut off as the edge falls
        stroke = np.sin(np.pi * np.clip(t / .1, 0, 1))**2 * .5 + np.clip((t - .09) / .17, 0, 1)**1.6
        return (noise(t, rng, 130, 900) + .4 * noise(t, rng, 900, 3800)) * stroke * shape(t, .004, .012)

    add("kurokiba_rouse", -5.5, layer("wood", -1, -.49, 0, 90, 1600, 214, 176), layer("stone", -4, 1.16, 24, 70, 880, 236),
        synth(tone(61, 104, 0, .07, .3), 258, -3), layer("grit", -7, .66, 61, 210, 4600, 182))
    add("kurokiba_lash", -5, layer("air", 0, .71, 0, 74, 3100, 152, 92), layer("wood", -9, .87, 0, 190, 2400, 88),
        synth(tone(268, 141, 4, .03), 148, -11))
    # Two jaws: the near one a hair before the far one, then the weight of both.
    add("kurokiba_trap", -1.9, layer("wood", 0, .61, 0, 110, 3900, 168), layer("snap", -2, .69, 0, 300, 6400, 131),
        synth(bell(172, horn, 15), 268, -2), layer("wood", -1, .46, 31, 90, 2700, 189),
        synth(bell(129, horn, 12), 322, -3, 31), synth(weight(58, 11), 382, -1, 31), layer("shards", -12, .7, 52, 800, 6900, 211))
    add("kurokiba_drag", -3.6, synth(plough, 431), layer("scrape", -6, -.49, 0, 140, 2500, 322, 231),
        layer("grind", -9, .37, 12, 110, 1300, 358), synth(tone(83, 57, 1.2, .03, .4), 424, -7))
    add("kurokiba_haul", -3.1, layer("thump", 0, .82, 0, 60, 900, 196), layer("wood", -1, .78, 0, 210, 3100, 122),
        synth(bell(211, horn[:3], 26), 158, -5), layer("boot", -6, .81, 9, 60, 1900, 142))
    add("kurokiba_rise", -3.4, layer("snap", -2, .78, 0, 340, 7200, 108), layer("grind", -3, .69, 0, 190, 4300, 176, 26),
        synth(tone(118, 322, 6, .002), 252, -3), layer("air", -4, .76, 8, 90, 3600, 281, 62),
        synth(scatter(900, 6400, 11, .016, 6), 234, -9, 36))
    add("kurokiba_leap", -5, layer("boot", 0, .62, 0, 50, 2600, 224), layer("thump", -3, .77, 2, 50, 640, 178),
        layer("air", -4, -.58, 21, 70, 1900, 364, 262), layer("links", -15, .71, 34, 600, 4200, 124))
    add("kurokiba_wedge", -2.4, layer("wood", 0, .53, 0, 130, 4600, 201), layer("snap", -3, .81, 0, 420, 7600, 117),
        layer("thump", -1, .68, 1, 48, 760, 222), synth(bell(151, horn, 17), 236, -4), synth(tone(246, 92, 7, .003), 148, -7, 14))
    add("kurokiba_deck", -2.8, layer("stone", -1, .58, 0, 62, 1250, 401, 9), layer("snap", -5, .55, 0, 180, 3800, 142),
        synth(weight(53, 9), 462), layer("wood", -4, .41, 22, 80, 1700, 226), layer("grit", -7, .58, 74, 180, 4100, 241))
    add("kurokiba_wake", -5.5, synth(bellows, 272), synth(tone(74, 139, 0, .16, .18), 270, -6),
        synth(scatter(1300, 7200, 16, .009, -3), 264, -12))
    # One horn as long as two men: the crack of it, the low note it stands on, and the breath behind.
    add("kurokiba_tusk", -.7, layer("snap", 0, .47, 0, 120, 7800, 218), layer("wood", -1, .36, 0, 70, 2900, 236),
        layer("thump", -1, .41, 0, 42, 620, 318), synth(weight(41, 4.4), 1180, 2), synth(bell(87, horn, 4.1), 1040, -3, 6),
        synth(air(64, 1150, .034, 3.7, .24), 1120, -3, 12), layer("shards", -11, .54, 96, 420, 5600, 694))
    add("kurokiba_cool", -8, *(synth(bell(hz, horn[:3], 21), 176, -2 - 1.5 * i, at) for i, (hz, at) in enumerate([(486, 0), (397, 68), (441, 151), (338, 262)])),
        synth(scatter(700, 5200, 23, .019, 3.1), 468, -4), synth(air(210, 1900, .06, 6.5), 502, -9))


CONTACTS |= {"art_kurokiba_trap", "art_kurokiba_haul", "art_kurokiba_rise", "art_kurokiba_wedge", "art_kurokiba_deck", "art_kurokiba_tusk"}


# ---- nisshoku: Total Eclipse ----
def nisshoku(add, layer, synth):
    # Two metals that never sound alike: the moon is thin glass-hard silver, high and quick, the sun
    # black iron with air burning on it. Only the last stroke lets both ring at once, and then the
    # low register drops out from under them.
    silver = (1, 2.76, 5.4, 8.93)
    add("nisshoku_raise", -7, layer("sing", 0, .87, 0, 1900, 14000, 341, 118),
        synth(tone(1410, 1685, 5, .07), 352, -12), layer("links", -9, 1.5, 21, length=92))
    add("nisshoku_hook", -4, layer("edge", 0, 1.43, 0, 900, 16000, 131, 8),
        synth(bell(1720, silver, 17), 214, -7), layer("snap", -6, 1.52, length=61))
    add("nisshoku_haul", -7, layer("grind", -2, -.49, 0, 160, 2700, 192, 158),
        synth(air(130, 980, .155, .6, .4), 196, -2))
    add("nisshoku_flare", -3, layer("thump", -1, .83, length=147), layer("lock", -3, .71, length=96),
        synth(air(420, 7800, .012, 9, .5), 352, -2), synth(scatter(1700, 11800, 16, .016, 6), 334, -8, 24))
    add("nisshoku_launch", -2.2, layer("thump", 0, .61), layer("wood", -3, .77, length=132),
        synth(weight(71, 12), 281, -2), layer("air", -2, .71, 6, 130, 7600, 372, 79),
        synth(scatter(880, 9100, 23, .02, 4.4), 428, -9, 40))
    add("nisshoku_bounce", -5, layer("thump", 0, .92, length=119), layer("grit", -3, .91, 9, length=142),
        layer("stone", -6, 1.21, 3, 110, 900, 151, 14))
    add("nisshoku_wane", -4, layer("edge", 0, 1.19, 0, 760, 15000, 148, 7),
        synth(bell(1390, silver, 13), 262, -7), layer("sing", -6, -1.1, 30, 1500, 12500, 219, 164))
    add("nisshoku_flip", -9, layer("air", 0, 1.17, 0, 260, 5400, 212, 74), layer("boot", -7, 1.24, length=74))
    add("nisshoku_wheel", -5, layer("air", 0, .66, 0, 105, 4700, 176, 143),
        layer("ring", -9, -.53, 0, 310, 5200, 171, 139), synth(air(240, 2900, .14, 0, .5), 172, -5))
    add("nisshoku_wax", -2.2, layer("snap", -2, .73, length=128), layer("thump", 0, .57),
        layer("ring", -5, .49, 2, 210, 6900, 402), synth(weight(63, 10), 331, -2),
        synth(air(310, 6400, .02, 6.5, .35), 436, -5))
    add("nisshoku_leap", -5, layer("boot", -1, .83, length=128), layer("air", 0, .79, 3, 140, 6300, 331, 92),
        synth(tone(590, 1180, 6, .09), 318, -15))
    add("nisshoku_dive", -2.4, layer("edge", -1, .81, 0, 330, 13500, 182, 11), layer("lock", -2, .59, length=118),
        layer("thump", -1, .71), synth(bell(1160, silver, 11), 288, -10))
    add("nisshoku_deck", -2.8, layer("thump", 0, .47), layer("stone", -1, .71, 0, 70, 1250, 336, 17),
        synth(weight(54, 9), 372, -1), layer("grit", -5, .66, 31, length=238))
    # The sky's ratchet: a dry tooth, and the same small silver partial drawn out of it. Nothing under it.
    add("nisshoku_click", -6, layer("lock", 0, 1.83, 0, 1300, 15000, 41), layer("saya", -5, 1.66, 0, 900, 9000, 52),
        synth(bell(2090, (1, 2.76), 27), 128, -8), n=3)
    add("nisshoku_turn", -5, layer("sing", -3, .69, 0, 760, 11500, 231, 187),
        layer("air", 0, .61, 0, 92, 4900, 234, 196), synth(tone(196, 417, 0, .17, .3), 232, -9))
    add("nisshoku_totality", -.8, layer("snap", -1, .56, length=171), layer("thump", 0, .41),
        synth(weight(38, 3.7), 1610, 2), synth(bell(131, (1, 1.19, 2.01, 2.99, 4.21), 2.3), 1740, -1),
        layer("ring", -6, .37, 4, 160, 7300, 1180), synth(air(64, 690, .04, 3.1, .3), 1290, -3))
    # After the stroke: one hair of light on the rim. Close partials that beat, and no attack of their own.
    add("nisshoku_corona", -9, *(synth(tone(1568 * p, 1566 * p, 1.5 + .3 * i, .21), 1620, -3 * i, 90)
        for i, p in enumerate((1, 1.0035, 1.498, 2.004, 2.997))),
        synth(scatter(5200, 15500, 26, .03, 1.7), 1410, -11, 160))
    # The pane waits .2 s for the word. Cut, two halves dragged apart, and home again at .76 s.
    shutter = 200
    add("nisshoku_shutter", -3, layer("edge", 0, .74, shutter, 480, 15800, 203, 9),
        layer("snap", -3, .88, shutter, length=116), layer("scrape", -7, .62, shutter + 12, 210, 6200, 312, 74),
        synth(bell(870, silver, 5), 620, -11, shutter + 6), layer("grind", -8, -.57, shutter + 560, 240, 4200, 330, 281),
        layer("lock", -4, .96, shutter + 890, length=83), n=1)


CONTACTS |= {
    "art_nisshoku_hook", "art_nisshoku_flare", "art_nisshoku_launch", "art_nisshoku_bounce", "art_nisshoku_wane",
    "art_nisshoku_wax", "art_nisshoku_dive", "art_nisshoku_deck", "art_nisshoku_click", "art_nisshoku_totality",
}


# ---- ryujin: Storm Sovereign ----
def ryujin(add, layer, synth):
    # Dry wood, iron and air until the catch: no spark before it, as there is none to see.
    # After it every blow has the dry tick of a bolt in front of its weight, and thunder is
    # one straight crack and never the sea. Nothing here is wet but the rain.
    def rungs(t, rng):
        # two gaps, five rungs in each, from the neck of the fork to its ends: a tick apiece, each higher
        x = np.zeros_like(t)
        for i in range(10):
            y = x[round((i // 2 * .019 + i % 2 * .006) / t[1]):]
            u = t[:len(y)]
            hz = 870 * 1.19 ** (i // 2) * (1, 1.06)[i % 2]
            y += (np.sign(np.sin(2*np.pi * hz * u)) * .5 + rng.normal(0, .8, len(u))) * np.exp(-u * 210) * (1 - .06 * i)
        return x * shape(t, .0004, .01)

    def rain(t, rng):
        # drops on rock, not in water: dull short ticks, thick at first and then even
        x = noise(t, rng, 1500, 9000) * .2 + noise(t, rng, 350, 1400) * .07
        for at in rng.integers(0, len(t), 900):
            y = x[at:at + round(.006 / t[1])]
            y += rng.normal(0, rng.uniform(.1, .8), len(y)) * np.linspace(1, 0, len(y))**3
        return x * np.minimum(1, .35 + t / .5) * shape(t, .03, .7)

    def growl(t, rng):
        # a throat as wide as a gate: a low reed that catches, opening as the jaws do
        beat = 2 * np.pi * (19 * t + 9 * t**2)
        reed = np.sin(2*np.pi * (61 * t + 24 * t**2) + 2.4 * np.sin(beat))
        return (reed + .45 * noise(t, rng, 140, 1100) * (1 + np.sin(beat))) * np.minimum(1, t / .2) * shape(t, .02, .09)

    add("ryujin_slide", -7, layer("scrape", -6, -.72, 0, 260, 3900, 246, 138), layer("air", -1, .88, 0, 110, 3400, 297, 142),
        layer("boot", -7, 1.12, 0, 90, 1400, 131))
    add("ryujin_haul", -4.5, layer("air", 0, .69, 0, 84, 4300, 214, 96), layer("wood", -11, .82, 0, 210, 2900, 103),
        *(layer("edge", -5 - 2*i, 1.07 + .13*i, 9*i, 640 + 150*i, 11800, 148, 93) for i in range(3)))
    add("ryujin_prongs", -2.5, layer("wood", -2, .78, 0, 150, 3900, 149), layer("thump", 0, .81, length=188),
        *(layer("snap", -3 - 2*i, .94 + .16*i, 12*i, 620, 9800, 104) for i in range(3)),
        layer("air", -5, .73, 16, 120, 5100, 316, 88))
    add("ryujin_under", -10, layer("air", 0, .94, 0, 140, 2700, 334, 196), layer("grit", -5, .89, 291, 210, 4100, 141))
    add("ryujin_fork", -6, layer("air", -2, .96, 0, 130, 5000, 148, 62), layer("edge", -1, .91, 0, 570, 9400, 141, 64),
        layer("links", -12, 1.34, 20, 2100, 12000, 88))
    add("ryujin_catch", -1.6, layer("lock", -1, .61, 0, 260, 6900, 139), layer("lock", -3, .74, 23, 330, 7600, 117),
        layer("spark", -3, .97, 9, 700, 14800, 263), layer("snap", -1, .84, 0, 480, 9700, 131),
        layer("clap", -2, 1.31, 46, 105, 7800, 690), synth(weight(58, 8), 524, -2))
    add("ryujin_rain", -12, synth(rain, 2260))
    add("ryujin_awake", -3.2, synth(growl, 372), layer("roll", -3, .83, 0, 41, 620, 1260, 205),
        layer("coil", -9, -.94, 24, 380, 5400, 318, 262))
    add("ryujin_jaws", -2.2, layer("wood", 0, .41, 0, 92, 2600, 212), layer("lock", -2, .47, 0, 170, 4900, 171),
        layer("lock", -4, .58, 17, 230, 5600, 149), layer("stone", -3, .58, 2, 52, 640, 397, 24),
        synth(weight(49, 9), 437))
    add("ryujin_rungs", -3, synth(rungs, 158, 0), layer("spark", -2, 1.08, 2, 620, 15000, 194),
        layer("short", -5, .97, 74, 760, 10500, 243), layer("thump", -2, .89, 0, 85, 1000, 172), synth(weight(74, 14), 266, -5), n=3)
    add("ryujin_lever", -6, layer("wood", -4, -.54, 0, 130, 2400, 224, 176), layer("air", -1, .62, 0, 76, 3500, 263, 188),
        layer("coil", -11, 1.52, 0, 800, 8600, 204))
    add("ryujin_floor", -2.8, layer("stone", -1, .76, 0, 58, 1250, 366, 19), layer("thump", 0, .59, length=239),
        layer("spark", -8, 1.37, 26, 1600, 13800, 187), synth(scatter(900, 7200, 26, .011, 6), 322, -7, 18))
    add("ryujin_back", -8.5, layer("scrape", -3, .93, 0, 330, 5200, 207, 41), layer("boot", -4, 1.24, 0, 100, 1900, 142),
        layer("grit", -3, .71, 92, 260, 5600, 158))
    add("ryujin_part", -7, synth(air(140, 2100, .17, 5.5), 742), synth(tone(196, 392, 2.2, .14), 690, -13),
        synth(tone(294, 588, 2.6, .18), 640, -16), layer("roll", -7, 1.37, 0, 52, 540, 760, 84))
    add("ryujin_drive", -4.2, layer("air", 0, .58, 0, 72, 5600, 176, 97), layer("edge", -3, .77, 0, 410, 12200, 171, 98),
        layer("coil", -7, -1.17, 0, 540, 7900, 112, 94))
    add("ryujin_claim", -1.4, layer("snap", 0, .69, 0, 340, 8800, 158), layer("ring", -7, .57, 0, 240, 7100, 418),
        layer("wood", -4, .62, 1, 110, 3100, 168), layer("spark", -4, .86, 7, 680, 13200, 301), synth(weight(66, 10), 391, -2))
    # Three cracks for three pillars, the lance and two frames later a horn on either side, on one long fall of thunder.
    add("ryujin_pillars", -.8, layer("clap", 0, .78, 0, 62, 9600, 1420), layer("snap", -2, .58, 0, 260, 9000, 181),
        layer("clap", -5, 1.07, 34, 120, 11200, 870), layer("clap", -6, 1.16, 47, 130, 11800, 810),
        synth(weight(34, 3.3), 1880, 2), layer("thunder", -4, .74, 88, 38, 900, 2120),
        *(synth(tone(hz, hz * .996, 2.4, .003), 1240, -21, 4) for hz in (587, 880, 1319, 1760)))
    # Kill only, begun with the pillars. The HUD takes its frame 200 ms later: the seams run down, the panels are
    # thrown at 320, the gaps crackle for 450 and the rest runs down the screen as rain.
    add("ryujin_split", -2.4, layer("edge", -5, 1.24, 200, 900, 14500, 124, 66), layer("snap", 0, .71, 318, 300, 11000, 152),
        layer("stone", -3, .49, 320, 48, 980, 486, 20), synth(weight(51, 8), 440, -2, 320),
        *(layer("spark", -5 - .5*i, 1.02 + .11*i, at, 720, 14600, 96) for i, at in enumerate((372, 447, 511, 604, 689))),
        layer("short", -8, 1.14, 355, 620, 9000, 360), synth(rain, 640, -9, 768))


CONTACTS |= {"art_ryujin_prongs", "art_ryujin_catch", "art_ryujin_jaws", "art_ryujin_rungs",
             "art_ryujin_floor", "art_ryujin_claim", "art_ryujin_pillars"}


# ---- tenkai: Severed Horizon ----
def tenkai(add, layer, synth):
    # Every cut is two voices with nothing between them: cracked stone below
    # 500 Hz, mirror glass above 2500. The widening ends before the silence.
    glass = (1, 1.59, 2.34, 3.71)
    add("tenkai_raise", -6, layer("grind", -3, .58, 0, 130, 1900, 372, 268),
        layer("sing", -5, -1.18, 40, 2400, 13000, 338, 296), synth(air(70, 420, .26, 1.4), 385, -3))
    add("tenkai_breach", -2, layer("snap", -1, .56), layer("stone", -1, .61, 2, 70, 980, 430, 20),
        synth(weight(52, 7.5), 520), synth(bell(2710, glass, 13), 330, -9))
    add("tenkai_tear", -4, layer("scrape", -1, .47, 0, 90, 2300, 860, 190),
        layer("shards", -6, .71, 70, 2500, 15000, 760), synth(air(60, 480, .11, 2.6, .5), 930, -1),
        synth(tone(96, 388, 2.2, .05, .3), 720, -8))
    add("tenkai_lunge", -5, layer("boot", -4, .92, length=88), layer("edge", 0, .88, 0, 240, 11800, 118, 66),
        layer("air", -3, .81, 0, 90, 2600, 168, 74))
    add("tenkai_pierce", -3.2, layer("snap", -2, .84, length=112), layer("wood", -3, .62, length=121),
        synth(bell(3140, glass, 21), 214, -6), synth(weight(88, 19), 176, -3))
    # What the seam takes in is a breath backwards, shut off at its loudest.
    add("tenkai_swallow", -5, synth(air(85, 1250, .31, 0, .22), 334), synth(tone(412, 58, 0, .22), 330, -5),
        layer("sing", -8, -.72, 0, 1900, 9200, 326, 309))
    add("tenkai_orbit", -11, synth(scatter(3100, 14500, 17, .034, 1.1), 980),
        synth(bell(4180, (1, 1.17, 1.42, 1.78), 4.2), 760, -9, 90))
    add("tenkai_rails", -2.4, layer("edge", -2, 1.16, 0, 2500, 16500, 168, 10),
        synth(bell(2960, glass, 15), 322, -5, 4), layer("wood", -2, .49, 0, 70, 520, 158),
        synth(tone(4620, 3890, 19, .0005), 205, -11), synth(weight(74, 16), 238, -2), n=3)
    add("tenkai_widen", -6, synth(tone(74, 41, 2.6, .07, .55), 540), synth(air(48, 310, .12, 3.4, .4), 530, -2),
        layer("grit", -9, .52, 24, 180, 2900, 260), n=3)
    # Out of the silence: cloth and one foot, no more.
    add("tenkai_return", -10, layer("boot", 0, 1.17, 96, 90, 3100, 142), synth(air(310, 2900, .085, 7), 268, -5))
    add("tenkai_shears", -5, layer("sing", -2, .69, 0, 420, 7600, 196, 158), layer("edge", -4, -.53, 0, 2500, 14800, 194, 172),
        synth(tone(188, 302, 0, .15), 198, -9))
    add("tenkai_sever", -.7, layer("snap", -1, .44), layer("edge", -3, .62, 0, 2600, 16800, 260, 14),
        synth(weight(37, 3.6), 1540, 2), synth(bell(2480, glass, 4.6), 1180, -6),
        layer("stone", -3, .47, 18, 58, 760, 1120, 88), synth(air(44, 390, .03, 3.2), 1260, -2))
    add("tenkai_point", -2, layer("spark", -3, .71, length=96), synth(tone(5900, 1480, 9, .0005), 182, -6),
        layer("shards", 0, 1.16, 14, 1800, 16500, 880), synth(scatter(3600, 16000, 52, .019, 3.4), 1040, -6, 40),
        synth(weight(61, 9), 420, -5))
    # Knock-out only, launched with the last cut and timed to the HUD's real
    # clock: the frame is taken at 200 ms, slid by 350 and stands dead still
    # until it snaps shut between 800 and 870.
    add("tenkai_cleft", -4, layer("edge", -2, .93, 205, 1900, 15500, 92, 20),
        layer("grind", -3, 1.31, 248, 340, 6200, 96, 30), synth(bell(3390, glass, 34), 120, -8, 212),
        layer("lock", 0, .88, 862, length=96), synth(bell(5240, glass, 17), 290, -6, 868))


CONTACTS |= {"art_tenkai_breach", "art_tenkai_pierce", "art_tenkai_rails", "art_tenkai_sever", "art_tenkai_point"}
