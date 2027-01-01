"""Takashi: the sounds of phase II, the Echo Susanoo. Keys are boss_takashi_susanoo_*. See README.md for the layers.

It is one thing made of three: breath (a great chest that draws in before every blow), iron (its plates and its blade, always slow and low), and the deck that gives way under it. What warns rises or is drawn
in, what strikes has its weight in the first 20 ms, and only what nothing stops has the hollow sound of the black core."""
import numpy as np

# The iron of a huge old casting: uneven partials, close together at the bottom.
IRON = (1, 2.09, 2.91, 4.17, 5.43, 6.9)


def shape(t, rise, fall):
    return np.minimum(1, t / rise) * np.minimum(1, np.maximum(0, t[-1] - t) / fall)


def band(t, rng, lo, hi):
    """Noise between two pitches, made in one go."""
    rate = (len(t) - 1) / (t[-1] - t[0])
    f = np.fft.rfftfreq(len(t), 1 / rate)
    spectrum = np.fft.rfft(rng.standard_normal(len(t))) / (1 + (lo / np.maximum(f, 1)) ** 4) / (1 + (f / hi) ** 4)
    y = np.fft.irfft(spectrum, len(t))
    return y / (np.abs(y).max() + 1e-9)


def register(cue, layer):
    def add(key, db, *layers, n=1):
        cue("Boss", "boss_takashi_susanoo_" + key, n, db, *layers)

    def made(source, length, db=0, delay=0):
        return layer(source, db, delay=delay, length=length)

    def drop(hz, length, db=0, delay=0, decay=6):
        """The weight itself: a low note that falls by half and is over. Driven hard, so that its overtones carry it where the note itself can't be heard, on a phone."""
        def y(t, rng):
            turn = 2 * np.pi * (hz * t + hz * .030 * (1 - np.exp(-t / .03)))
            body = np.sin(turn) + .55 * np.sin(2 * turn + .4) + .30 * np.sin(3.02 * turn)
            x = np.tanh(3.2 * body * np.exp(-decay * t))
            return (x - .55 * np.sin(turn) * np.exp(-decay * t)) * shape(t, .002, .03)
        return made(y, length, db - 6, delay)

    def iron(hz, length, db=0, delay=0, decay=3.2):
        """A plate or the great blade, struck."""
        def y(t, rng):
            return sum(np.sin(2 * np.pi * hz * r * t + i) * np.exp(-decay * (1 + .7 * i) * t) / (1 + .32 * i) for i, r in enumerate(IRON)) * shape(t, .0015, .04)
        return made(y, length, db, delay)

    def breath(length, db=0, delay=0, lo=70, hi=620, out=False):
        """A chest as big as a house. In: it rises and stops short. Out: it is let go."""
        def y(t, rng):
            u = t / t[-1]
            body = (1 - u) ** 1.7 * np.minimum(1, u / .04) if out else u ** 1.8 * np.minimum(1, (1 - u) / .06)
            throat = .65 + .35 * np.sin(2 * np.pi * (23 * t + (-5 if out else 7) * t * u))
            return (band(t, rng, lo, hi) * throat + .20 * np.sin(2 * np.pi * (52 * t + (0 if out else 9) * t * u))) * body
        return made(y, length, db, delay)

    def hollow(length, db=0, delay=0, rising=True):
        """The black core: two low notes that rub, nothing above them."""
        def y(t, rng):
            u = t / t[-1]
            tone = np.sin(2 * np.pi * 61 * t) + .8 * np.sin(2 * np.pi * 64.7 * t) + .85 * np.sin(2 * np.pi * (183 * t + 30 * t * u)) + .5 * np.sin(2 * np.pi * (247 * t + 41 * t * u))
            return tone * ((u ** 1.3) * np.minimum(1, (1 - u) / .05) if rising else (1 - u) ** 1.4 * np.minimum(1, u / .02))
        return made(y, length, db, delay)

    stone = layer("stone", -2, .62, 4, 110, 3600, 900)
    slabs = layer("stone", -4, .84, 55, 180, 5200, 800)
    thump = layer("thump", -4, .74, 0, 60, 900, 360)
    crack = layer("clap", -3, .8, 0, 160, 3600, 420)

    # ---- it comes and goes. 62 frames of gathering are 1030 ms; 35 of falling in are 580.
    add("gather", -8, breath(1020, 0), layer("roll", -5, .6, 0, 120, 900, 1040), layer("sing", -14, -.5, 0, 500, 7000, 1030, 960), iron(58, 900, -12, 120, 1.4))
    add("burst", -1, drop(44, 1100, 2, 0, 3.4), thump, layer("clap", 0, .62, 0, 120, 4200, 1500), stone, iron(73, 1900, -5, 10, 1.7), layer("shards", -10, .5, 60, 400, 9000, 1200), breath(1500, -5, 90, 80, 900, True))
    add("falls", -4, layer("shards", -4, .6, 0, 400, 11000, 620), breath(590, -3), iron(88, 700, -8, 0, 4), layer("air", -7, -.34, 60, 70, 2600, 520, 500), drop(50, 520, -1, 580, 8), layer("lock", -5, .5, 585, 200, 5200, 200))
    # ---- what warns
    add("swell", -9, breath(430, 0), layer("air", -4, -.45, 0, 60, 2200, 430, 415), layer("sing", -13, .42, 0, 320, 5200, 430))
    add("glint", -8, iron(392, 620, 0, 0, 5), layer("sing", -6, .6, 0, 700, 9000, 420), drop(58, 300, -5, 0, 11))
    add("core", -8, hollow(465, 0), layer("roll", -10, -.5, 0, 30, 300, 465, 450), layer("air", -12, -.4, 0, 60, 1200, 465, 450))
    add("leap", -6, drop(56, 480, 0), breath(520, -3, 30, 70, 900, True), layer("boot", -4, .6, 0, 50, 1600, 300), layer("grind", -13, .6, 20, 300, 3600, 420))
    # ---- what strikes
    add("sweep", -3, layer("air", -1, .38, 0, 50, 2600, 620, 60), layer("edge", -1, .56, 10, 200, 7200, 420, 40), drop(50, 620, 0, 15), iron(98, 1100, -7, 10, 2.6), slabs, n=2)
    add("crest", -10, layer("air", -2, .33, 0, 90, 3000, 900, 160), layer("grit", -8, .5, 0, 300, 4200, 800), breath(900, -4, 0, 90, 1300, True))
    add("cleave", -1, drop(40, 1000, 2, 0, 4), thump, iron(65, 1900, -3, 0, 1.8), layer("edge", -5, .4, 0, 110, 5200, 330), stone, slabs, crack, layer("clap", -4, .5, 20, 120, 2600, 1200))
    add("fissure", -9, layer("grind", -4, .42, 0, 80, 2600, 1100), layer("roll", -6, .6, 0, 40, 700, 1150), layer("spark", -14, .6, 60, 600, 7000, 700))
    add("wave", -3, hollow(900, 0, 0, False), drop(38, 900, 1, 0, 3.5), layer("air", -4, .3, 0, 45, 1900, 850, 60), layer("sing", -6, .4, 0, 300, 5200, 820), layer("grind", -6, .5, 0, 200, 3800, 800))
    add("fist", -2, drop(47, 620, 1), thump, stone, layer("wood", -9, .5, 0, 60, 1800, 260), iron(110, 700, -8, 0, 5), crack, n=2)
    add("rake", -4, layer("air", -2, .46, 0, 70, 3200, 420, 50), layer("grind", -5, .52, 15, 160, 4600, 420), drop(54, 380, -1, 20, 8), layer("stone", -8, .8, 50, 60, 3200, 520), n=2)
    add("closes", -5, layer("air", -5, -.6, 0, 70, 2600, 190, 175), drop(55, 420, 0, 60, 7), layer("lock", -3, .42, 60, 120, 4200, 300), iron(122, 620, -6, 60, 5))
    add("holds", -8, layer("links", -4, .5, 0, 120, 4200, 600), iron(86, 800, -4, 0, 3), breath(640, -2, 40))
    add("flings", -1.5, drop(42, 800, 2, 0, 4.5), thump, stone, slabs, crack, breath(900, -6, 40, 80, 1000, True))
    add("ribs", -3, iron(82, 1100, -2, 0, 2.6), drop(52, 520, 0, 0, 6), layer("air", -4, .42, 0, 60, 2600, 480, 30), layer("snap", -2, .6, 0, 180, 6200, 240), breath(620, -5, 10, 80, 1100, True))
    # ---- what is done to it. The only bright sounds of the phase: a parry has to be heard through all of this.
    add("crack", -1, layer("ring", -1, .62, 0, 260, 11000, 1300), iron(147, 1300, -3, 0, 2.4), layer("snap", -2, .7, 0, 300, 9000, 220), layer("shards", -4, .66, 25, 600, 14000, 1100), drop(60, 380, -2, 0, 9), n=2)
    add("stagger", -2, breath(1300, -2, 60, 60, 800, True), iron(61, 1900, -2, 0, 1.6), layer("shards", -4, .6, 40, 400, 9000, 1200), crack, drop(41, 900, 1, 120, 4), layer("stone", -5, .5, 140, 34, 2200, 900))
    add("ring", -11, layer("ring", -2, .9, 0, 420, 9500, 420), iron(233, 380, -4, 0, 8), n=3)
    add("tread", -11, drop(43, 420, 0, 0, 8), layer("boot", -7, .45, 0, 40, 900, 320), layer("stone", -10, .5, 20, 50, 1500, 400), n=3)
