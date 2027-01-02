"""Takashi: the sounds of phase III, the verdict and the rage art. Keys are boss_takashi_*. See README.md for the layers.

Silence is the instrument. There are four voices in it: a low temple bell, a heart, glass, and one edge. Nothing of his rumbles, and every sound but the bell is over before the next beat. What warns is always
thin and high, what strikes is dry, and only three things in the phase have weight: the sky that breaks, the verdict that breaks, and the pillar."""
import numpy as np
if __package__:
    from .rage_arts import air, bell, noise, scatter, shape, tone, weight
else:
    from rage_arts import air, bell, noise, scatter, shape, tone, weight

# A wide old casting: its hum under the strike note, and few partials, so that it is dark.
TEMPLE = (.5, 1, 1.19, 1.5, 2.0, 2.67)
# Thin glass: uneven and high.
GLASS = (1, 2.32, 4.25, 6.63, 9.38)


def heart(t, rng):
    """Two soft beats, the second the lesser, as it is heard from inside."""
    y = np.zeros_like(t)
    for at, much in ((0., 1.), (.135, .62)):
        u = np.maximum(0, t - at)
        y += much * np.sin(2 * np.pi * (44 * u + 1.1 * (1 - np.exp(-u / .02)))) * np.exp(-26 * u) * np.minimum(1, u / .004)
    return y * shape(t, .001, .02)


def hair(hz):
    """A hairline drawn in the air: a wet finger on the rim of a glass, for a moment."""
    def generate(t, rng):
        y = np.sin(2 * np.pi * (hz * t + 90 * t ** 2)) + .35 * np.sin(2 * np.pi * hz * 2.01 * t + 1)
        return (y + .25 * noise(t, rng, hz * .9, hz * 2.4)) * shape(t, .012, .05) * np.exp(-9 * t)
    return generate


def rent(lo, hi, decay):
    """Cloth of air torn across: a hiss that starts at once and runs down in pitch."""
    def generate(t, rng):
        x = noise(t, rng, lo, hi)
        grain = .55 + .45 * np.sign(np.sin(2 * np.pi * (210 * t - 260 * t ** 2)))
        return x * grain * np.exp(-decay * t) * shape(t, .0008, .02)
    return generate


def register(cue, layer):
    def domain(key, db, *layers, n=1):
        cue("Boss", "boss_takashi_domain_" + key, n, db, *layers)

    def rage(key, db, *layers, n=1):
        cue("Boss", "boss_takashi_rage_" + key, n, db, *layers)

    def synth(source, length, db=0, delay=0):
        return layer(source, db, delay=delay, length=length)

    def toll(hz, length, db=0, delay=0, decay=1.5):
        return synth(bell(hz, TEMPLE, decay), length, db, delay)

    # ---- the entry. The bell, and the heart on each of the three rings that close: 0, 14 and 28 frames.
    domain("seal", -4, toll(98, 2200), synth(heart, 330, -3, 20), synth(heart, 330, -2, 253), synth(heart, 330, 0, 487))
    domain("breaks", -1.2, layer("snap", 0, .62, 0, 300, 9000, 190), layer("shards", -1, .58, 6, 500, 16000, 1400), layer("shards", -4, .92, 140, 1400, 17000, 900),
           synth(weight(41, 5), 900, 0), synth(bell(1730, GLASS, 5), 900, -11, 30), synth(air(90, 900, .01, 3.2), 1300, -9, 40))
    domain("stands", -5, layer("sing", -2, .82, 0, 700, 12000, 520), synth(weight(52, 12), 300, -4), toll(147, 900, -11, 10, 3))

    # ---- the lines
    domain("line", -13, synth(hair(2350), 260), n=2)
    domain("tear", -5, synth(rent(900, 9000, 17), 210), layer("edge", -3, 1.5, 0, 1200, 15500, 130, 12), layer("snap", -8, 1.8, 0, 2200, 15000, 60), n=3)
    domain("click", -3, layer("lock", 0, 1.12, 0, 700, 14000, 110), layer("saya", -5, 1.2, 0, 900, 12000, 100), synth(bell(2210, GLASS, 9), 420, -12, 4))
    domain("home", -10, layer("sing", -2, -1.22, 0, 900, 11000, 330), layer("scrape", -9, 1.7, 0, 1300, 9000, 250))

    # ---- what his feet and his body do
    domain("gone", -10, layer("air", -2, -1.5, 0, 300, 7000, 150), synth(hair(3100), 120, -9))
    domain("there", -7, layer("edge", 0, 1.34, 0, 800, 13000, 120, 16), layer("boot", -7, 1.3, 0, 160, 4200, 90))
    domain("foot", -3, layer("boot", 0, .74, 0, 60, 3200, 200), synth(weight(50, 13), 320, -1), layer("snap", -6, 1.24, 24, 1200, 13000, 130), synth(scatter(2400, 14000, 26, .014, 4), 620, -11, 50))
    domain("deck", -2, layer("snap", -1, .74, 0, 260, 9500, 170), layer("shards", 0, .78, 4, 500, 15000, 850), synth(weight(46, 10), 380, -3))
    domain("leap", -8, layer("air", 0, .9, 0, 120, 4200, 300, 60), layer("boot", -5, .9, 0, 90, 3000, 120))
    domain("sunfall", -1.8, layer("snap", -2, .66, 0, 240, 8600, 170), layer("stone", -1, .8, 2, 48, 620, 420), synth(weight(44, 9), 420, 0), synth(rent(400, 5200, 8), 420, -7, 10))
    domain("heel", -6, layer("air", 0, .82, 0, 90, 3600, 240, 40), layer("edge", -8, .74, 0, 400, 6000, 160, 40))
    domain("palm", -5, layer("thump", 0, .9, 0, 90, 1200, 170), layer("air", -2, .8, 0, 110, 3600, 260, 30))
    domain("kneel", -9, layer("sing", 0, .74, 0, 500, 9000, 420), synth(tone(320, 760, 0, .2), 420, -13))
    domain("burst", -1.6, layer("snap", -3, .7, 0, 300, 9000, 150), synth(weight(43, 7), 560, 0), synth(rent(260, 6400, 5), 700, -4), layer("ring", -9, .5, 6, 200, 3800, 700))

    # ---- Sword Rush. The steel of a whole sky answers his; then each one: a rim of glass as it joins the row (the game raises its pitch from one to the next), a thin fall, a dry stick in the mirror.
    domain("rally", -4.5, layer("sing", 0, .66, 0, 420, 11000, 640), toll(196, 1300, -8, 10, 2.2), synth(scatter(2600, 12000, 30, .03, 2.2), 900, -11, 60))
    domain("gathers", -12, synth(hair(1760), 240), layer("sing", -5, 1.5, 0, 1800, 14000, 200))
    domain("rush", -3.5, layer("edge", 0, .78, 0, 300, 13000, 200, 12), layer("air", -2, .74, 0, 90, 4200, 320, 40), synth(weight(52, 12), 300, -5))
    domain("dives", -9, synth(air(900, 7000, .22, 6), 270, 0), synth(tone(3200, 1500, 0, .2), 270, -12))
    domain("sticks", -4.5, layer("edge", 0, 1.3, 0, 900, 14500, 130, 8), layer("snap", -3, 1.25, 0, 700, 13000, 90), synth(weight(70, 20), 160, -7), synth(bell(1480, GLASS, 10), 260, -14, 4), n=2)

    # ---- the verdict. It falls silent: the bell, backwards, is drawn in. Then ticks, and dry cuts.
    domain("verdict", -6, layer("ring", -5, -.42, 0, 90, 2400, 700), toll(74, 1500, 0, 690, 1.3))
    domain("rises", -12, synth(tone(110, 164, 0, .5), 1300, 0), synth(air(200, 1400, .5, .7), 1300, -10))
    domain("points", -7, toll(196, 1100, 0, 0, 2.6), synth(hair(2640), 300, -9))
    domain("tick", -6, synth(bell(587, TEMPLE, 7), 560), synth(bell(2348, (1, 2.03), 22), 120, -7), n=1)
    domain("judgment", -3.5, layer("edge", 0, 1.16, 0, 700, 14500, 150, 10), synth(rent(700, 8000, 14), 240, -3), layer("snap", -6, 1.3, 0, 1500, 14000, 80), n=3)
    domain("answer", -6, synth(bell(1174, (1, 2.03, 3.06), 6), 620), layer("ring", -6, 1.5, 0, 1600, 14500, 320))
    domain("lands", -9, layer("boot", 0, .86, 0, 90, 2600, 130), layer("saya", -4, .9, 30, 700, 9000, 110))
    # The warning of the draw: one high ring that swells for twenty frames and stops.
    domain("ring", -4, synth(tone(1760, 1864, 0, .30, .35), 334), synth(tone(2637, 2793, 0, .30, .35), 334, -5), layer("ring", -7, 1.9, 0, 2600, 15500, 260), synth(heart, 300, -3, 10))
    domain("draw", -1.5, layer("edge", 0, .86, 0, 360, 15000, 220, 12), layer("sing", -3, 1.3, 0, 1400, 15000, 420), layer("snap", -4, 1.1, 0, 900, 14000, 90))
    domain("erased", -3, toll(65, 2200, 0, 60, 1.1), synth(rent(300, 6000, 5), 500, -6), layer("shards", -10, .5, 300, 500, 9000, 1400))
    domain("shatter", -1, layer("snap", 0, .8, 0, 320, 12000, 170), layer("shards", 0, .7, 4, 600, 16500, 1300), layer("shards", -3, 1.2, 110, 1800, 17500, 900), layer("ring", -4, .9, 0, 700, 13500, 900),
           synth(bell(1318, GLASS, 4), 1100, -9, 10), synth(weight(48, 8), 500, -3))
    domain("kneels", -7, layer("boot", 0, .7, 0, 70, 2400, 190), layer("ring", -6, .6, 20, 260, 5200, 620), layer("shards", -12, 1.3, 90, 2200, 15000, 500))

    # ---- the rage art. First a man's hands and no music at all. Then edges that climb. Then nothing, and a click.
    rage("coil", -2.5, layer("coil", -7, .8, 0, 140, 2600, 340), synth(tone(146, 440, 0, .30, .5), 367, -3), layer("ring", -5, 1.7, 0, 1900, 15000, 300), synth(heart, 300, 0, 0), synth(heart, 200, -1, 170))
    rage("run", -4, layer("air", 0, .7, 0, 70, 3800, 300, 40), layer("boot", -3, .8, 0, 70, 2800, 160), synth(rent(300, 4200, 9), 260, -8))
    rage("grip", -5, layer("grit", -3, 1.0, 0, 200, 6000, 120), layer("thump", 0, 1.2, 0, 110, 1300, 130))
    rage("blow", -2.6, layer("thump", 0, .84, 0, 60, 1300, 190), layer("snap", -5, .92, 0, 900, 7600, 90), synth(weight(58, 17), 200, -4), n=3)
    rage("upper", -1.8, layer("thump", 0, .7, 0, 50, 1200, 220), layer("snap", -3, .8, 0, 600, 8200, 120), synth(weight(50, 11), 320, -1), layer("air", -9, 1.1, 30, 200, 4200, 260, 60))
    rage("kick", -1.5, layer("thump", 0, .62, 0, 46, 1100, 240), layer("snap", -2, .72, 0, 500, 8000, 130), synth(weight(46, 9), 400, 0), layer("air", -6, .64, 0, 70, 3000, 330, 40))
    rage("gone", -9, layer("air", 0, -.9, 0, 160, 5200, 260), synth(hair(1980), 260, -8))
    rage("echo", -3, layer("edge", 0, 1.2, 0, 600, 15000, 150, 10), synth(rent(800, 9000, 13), 230, -4), synth(bell(880, TEMPLE, 6), 500, -11, 6), layer("thump", -8, 1.2, 0, 120, 1400, 110), n=3)
    rage("seal", -7, toll(110, 1900, 0, 0, 1.4), synth(hair(1320), 420, -14, 60))
    rage("land", -9, layer("boot", 0, .8, 0, 80, 2600, 150))
    rage("sheathe", -8, layer("sing", 0, -.62, 0, 500, 10500, 640), layer("scrape", -8, .82, 40, 900, 8200, 560))
    rage("click", -1.5, layer("lock", 0, .94, 0, 500, 14000, 130), layer("saya", -4, 1.0, 0, 700, 12000, 120), layer("wood", -7, 1.3, 0, 500, 7000, 90))
    rage("pillar", -.6, layer("snap", -3, .5, 0, 200, 8000, 240), synth(weight(36, 2.6), 1500, 0), layer("clap", -4, .74, 0, 50, 5200, 1500), synth(rent(160, 5200, 2.6), 1500, -5), toll(55, 2200, -3, 10, 1.2),
         layer("shards", -9, .7, 200, 900, 15000, 1200))
