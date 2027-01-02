"""Corrupted Rem, Act IV's last one: the sounds of all three phases and of the finale. Keys are boss_rem_*. See README.md for the layers.

Five voices, and nothing crosses over between them. STEEL is a dry cut with a second, thinner ring after it, from the split spine of Zankyo; its glint is that ring alone. The CLAW never rings: it is dry, low and torn,
and so is its warning. TIME is steel that is stuck or runs backwards, and one chime. What he has BORROWED speaks with its first owner's material: thunder, glass rings, a hanging edge and a click. The HOLLOW is air that
draws in, over two low tones that beat.

The chime of Blink Cancel is acted on by ear. It is one take without jitter (KageAudio's Steady), and it has the two thirds of an octave round 2.1 and 3.1 kHz for itself: the cut before it is kept out of them."""
import numpy as np
from scipy.signal import butter, sosfilt
if __package__:
    from .rage_arts import air, bell, noise, scatter, shape, tone, weight
    from .takashi_domain import GLASS, TEMPLE, hair, rent
else:
    from rage_arts import air, bell, noise, scatter, shape, tone, weight
    from takashi_domain import GLASS, TEMPLE, hair, rent

TAU = 2 * np.pi
# The two strokes of the chime, a fifth apart, and when the second falls.
CHIME, CHIME_GAP = (2093., 3139.5), .052


def chime(t, rng):
    """Two small clear strokes. Nothing in it is left to chance."""
    y = np.zeros_like(t)
    for hz, at, decay, much in ((CHIME[0], 0., 24, .86), (CHIME[1], CHIME_GAP, 15, 1.)):
        u = np.maximum(0, t - at)
        y += much * (t >= at) * np.sin(TAU * hz * u) * np.exp(-decay * u) * np.minimum(1, u / .0012)
    return y * shape(t, .0005, .04)


def spine(hz, decay=13):
    """The second ring: thin, high, and a little out with itself, because the spine is split."""
    def generate(t, rng):
        off = 1 + rng.uniform(-.018, .018)
        y = sum(amp * np.sin(TAU * hz * off * ratio * t) * np.exp(-decay * (1 + .5 * i) * t)
                for i, (ratio, amp) in enumerate(((1, 1), (1.0117, .8), (1.63, .42), (2.32, .2))))
        return y * shape(t, .0012, .04)
    return generate


def aside(source):
    """The cut without the chime's two notes in it."""
    def generate(t, rng):
        y = source(t, rng)
        for hz in CHIME:
            y = sosfilt(butter(2, (hz * .84, hz * 1.19), btype="bandstop", fs=1 / t[1], output="sos"), y)
        return y
    return generate


def claws(strokes, lo, hi, quicker=1.):
    """Nails over dry wood: single clicks that come faster and faster. It has no pitch."""
    def generate(t, rng):
        y, at = np.zeros_like(t), 0.
        gap = t[-1] * .8 / strokes * (1 + quicker) / 2
        for i in range(strokes):
            k = int(at / t[1])
            if k >= len(t) - 8:
                break
            u = t[:len(t) - k]
            y[k:] += noise(u, rng, lo, hi) * np.exp(-u / .0065) * (.7 + .3 * i / strokes)
            at += gap * (1 - (1 - 1 / quicker) * i / strokes)
        return y * shape(t, .0005, .02)
    return generate


def torn(lo, hi, decay, teeth=95):
    """Cloth and bark torn by four nails: bursts that are never even."""
    def generate(t, rng):
        x = noise(t, rng, lo, hi)
        beat = .5 + .5 * np.sin(TAU * (teeth * t + 2.2 * np.sin(TAU * 17 * t) + rng.uniform()))
        return x * (.15 + .85 * beat ** 3) * np.exp(-decay * t) * shape(t, .0008, .03)
    return generate


def hollow(hz, swell, decay=0., beat=5.5):
    """Two low tones that beat, with the octaves a small speaker can give."""
    def generate(t, rng):
        y = sum(amp * (np.sin(TAU * hz * r * t) + np.sin(TAU * (hz * r + beat * (1 + .3 * i)) * t + 1)) for i, (r, amp) in enumerate(((1, 1), (2.01, .62), (3.48, .34), (5.1, .16))))
        return y * shape(t, swell, .09) * np.exp(-decay * t)
    return generate


def drawn(lo, hi, curve=2.2):
    """Air that is drawn in, and shut off."""
    def generate(t, rng):
        return noise(t, rng, lo, hi) * (t / t[-1]) ** curve * np.minimum(1, (t[-1] - t) / .012)
    return generate


def stuck(hz, every=.021, decay=7, lo=900, hi=9000):
    """One grain of a sound that is played again and again."""
    def generate(t, rng):
        u = np.mod(t, every)
        grain = noise(t[:int(every / t[1]) + 2], rng, lo, hi)
        x = grain[np.minimum((u / t[1]).astype(int), len(grain) - 1)] + .6 * np.max(abs(grain)) * np.sin(TAU * hz * u)
        return x * np.exp(-95 * u) * np.exp(-decay * t) * shape(t, .0005, .02)
    return generate


def register(cue, layer):
    def rem(key, db, *layers, n=1):
        cue("Boss", "boss_rem_" + key, n, db, *layers)

    def synth(source, length, db=0, delay=0):
        return layer(source, db, delay=delay, length=length)

    # ---- steel
    rem("glint", -10, synth(spine(3720, 16), 210), layer("saya", -7, 1.5, 0, 2400, 15000, 90))
    rem("steel", -4, synth(aside(air(520, 9500, .003, 21)), 170), layer("edge", -5, 1.3, 0, 4300, 15500, 110, 7), layer("lock", -6, .8, 0, 300, 1500, 90), synth(weight(86, 20), 150, -5), synth(spine(5150, 19), 200, -3, 46), n=3)
    rem("vault", -11, layer("air", 0, 1.1, 0, 320, 4200, 230, 70))
    rem("kasumi", -11, layer("sing", 0, 1.25, 0, 900, 12000, 200), synth(spine(2870, 15), 210, -6, 20))

    # ---- the claw
    rem("claw_warn", -7, synth(claws(9, 420, 2300, 2.6), 270), layer("grind", -7, .62, 0, 220, 1700, 250), synth(torn(140, 620, 3, 38), 250, -6))
    rem("claw", -3, synth(torn(380, 5200, 15), 210), layer("snap", -4, .92, 0, 500, 5200, 80), synth(weight(74, 22), 150, -6), n=2)
    rem("snare", -7, synth(claws(13, 260, 2600, 1.9), 250), layer("scrape", -5, .7, 0, 200, 3000, 260), synth(weight(62, 14), 220, -5))
    rem("snare_hold", -6, layer("lock", 0, .62, 0, 260, 4200, 120), layer("thump", -3, .9, 0, 90, 1400, 130))
    rem("snare_slam", -2.5, layer("thump", -2, .62, 0, 60, 1200, 220), layer("stone", -3, .8, 0, 60, 2600, 340), synth(weight(47, 10), 330), synth(torn(300, 3400, 12), 190, -8))
    rem("snare_empty", -11, synth(claws(4, 500, 2800, 1.), 110), layer("wood", -5, 1.25, 0, 300, 3600, 90))

    # ---- what he has taken. The change: folded, a wisp goes in three times, thrown open.
    rem("siphon_fold", -12, synth(hollow(82, .22, 0), 520), synth(drawn(300, 3800), 520, -5))
    rem("siphon_wisp", -11, synth(drawn(700, 6200, 1.6), 130), synth(bell(932, (1, 2.03), 15), 210, -4, 118))
    rem("siphon_open", -3, synth(weight(46, 6), 620), synth(rent(240, 5600, 6), 480, -4), synth(hollow(98, .01, 4.5), 760, -3), layer("shards", -10, .8, 20, 900, 13000, 420))
    rem("siphon_orbs", -14, synth(bell(466, TEMPLE, 9), 330), synth(hair(1865), 200, -10, 20))
    # Raikon's. The mark is as long as the bolt is on its way (34 frames), and stops short of it.
    rem("scar_mark", -7, layer("coil", -2, .8, 0, 220, 5200, 540), synth(tone(196, 588, 0, .06, .35), 540, -3), synth(scatter(1800, 9000, 34, .010, 0), 540, -8))
    rem("scar_bolt", -1.5, layer("clap", 0, 1.08, 0, 70, 9000, 560), layer("snap", -3, .7, 0, 300, 9000, 150), synth(weight(44, 7), 460, -1))
    rem("scar_step", -7, layer("spark", 0, .9, 0, 400, 9000, 170), layer("boot", -3, .8, 0, 80, 2600, 130), layer("air", -7, 1.2, 0, 200, 5000, 200, 60))
    # Akari's. One shard, which the game plays on three rising notes; so nothing in it may be out of tune.
    rem("scar_shards", -11, synth(bell(587, (1, 2.03, 3.06), 8), 380), synth(scatter(3200, 13000, 16, .02, 3), 340, -10))
    rem("scar_shard", -5.5, synth(bell(784, (1, 2.03, 3.06, 5.41), 11), 290), layer("edge", -8, 1.2, 0, 900, 9000, 120, 14))
    rem("scar_shard_hit", -6, layer("snap", -3, 1.3, 0, 900, 12000, 80), layer("shards", 0, 1.35, 0, 1500, 15000, 180))
    rem("scar_shards_broken", -3, layer("shards", 0, .86, 0, 700, 15000, 560), layer("snap", -3, .85, 0, 400, 9000, 130), synth(bell(1176, GLASS, 8), 420, -9, 6))
    rem("scar_rings", -11, synth(bell(698, (1, 1.5, 2.46), 9), 300), layer("ring", -6, 1.4, 0, 1100, 9000, 260))
    rem("scar_caught", -4, layer("lock", 0, .84, 0, 400, 8000, 120), synth(bell(698, (1, 1.5, 2.46), 15), 230, -3), layer("links", -8, 1.3, 0, 1200, 9000, 180))
    # Takashi's: the cut that hangs, the click, and it opens.
    rem("scar_echo", -16, synth(hair(1480), 400), synth(hollow(148, .1, 0, 7), 420, -8))
    rem("scar_click", -3.5, layer("lock", 0, 1.06, 0, 700, 13000, 110), layer("saya", -5, 1.1, 0, 900, 12000, 90))
    rem("scar_opens", -3.5, synth(rent(700, 8200, 15), 210), layer("edge", -3, 1.3, 0, 900, 14000, 130, 10), synth(spine(4300, 17), 230, -9, 46))
    rem("burst", -4, synth(stuck(310, .017, 6, 500, 9000), 330), layer("spark", -3, .7, 0, 300, 9000, 220), synth(weight(58, 13), 240, -2))
    rem("chain", -13, synth(stuck(233, .034, 5, 400, 4200), 240))

    # ---- time
    rem("blink_freeze", -4, synth(chime, 290))
    rem("blink_out", -9, layer("air", 0, -1.9, 0, 380, 1900, 90), synth(stuck(420, .012, 4, 300, 1500), 90, -7))
    rem("blink_in", -6.5, layer("edge", 0, 1.25, 0, 400, 3000, 110, 12), layer("boot", -5, 1.2, 0, 120, 3000, 90))
    rem("ghost_pin", -10, layer("sing", 0, -1.7, 0, 800, 10000, 130), layer("lock", -4, 1.3, 112, 900, 11000, 80))
    rem("ghost_snap", -6, layer("snap", -2, 1.25, 0, 700, 11000, 80), layer("edge", 0, 1.1, 0, 500, 11000, 140, 8))
    rem("rewind", -8.5, layer("sing", -1, -1.15, 0, 380, 9000, 285), synth(tone(1250, 260, 0, .03, .25), 285, -6), synth(stuck(180, .028, -4, 500, 6000), 285, -7))
    rem("rewind_end", -8, layer("lock", 0, .8, 0, 300, 7000, 110), synth(tone(260, 232, 20, .001), 170, -4))

    # ---- the mask. The wisps break, it closes over his face, he roars.
    rem("phase3_wisps", -7, layer("shards", 0, .7, 0, 500, 12000, 330), synth(bell(466, GLASS, 10), 300, -6))
    rem("phase3_mask", -4, layer("lock", 0, .5, 0, 160, 5200, 190), layer("wood", -3, .62, 24, 120, 2800, 200), synth(weight(60, 13), 230, -3))
    rem("phase3_roar", -2, synth(hollow(74, .05, 1.6, 9), 900), synth(torn(140, 2600, 2.4, 41), 900, 1), synth(rent(260, 5200, 4), 620, -7), synth(weight(41, 5), 560, -2))
    rem("phase3_hang", -15, synth(air(120, 1800, .12, 5), 320), synth(hollow(110, .1, 3), 320, -4))
    rem("rift_runs", -6, synth(torn(220, 4200, 3.2, 36), 520), layer("grind", -4, .7, 0, 200, 4200, 460), synth(weight(56, 9), 340, -4))
    rem("rift_hit", -6, layer("snap", 0, .9, 0, 300, 7000, 110), synth(torn(300, 4200, 16), 170, -2))
    rem("rift_burns", -8, synth(torn(500, 6200, 11, 60), 230), synth(tone(190, 120, 12), 180, -5))
    rem("crush_leaps", -9, layer("air", 0, .76, 0, 90, 3800, 300, 60), layer("boot", -5, .8, 0, 70, 2800, 130))
    rem("crush_lands", -1.8, layer("stone", -2, .7, 0, 50, 2400, 420), layer("snap", -3, .7, 0, 240, 7200, 140), synth(weight(43, 7.5), 480), synth(torn(200, 3600, 6, 33), 460, -5, 20))
    rem("predation_falls", -5, layer("boot", 0, .66, 0, 60, 2200, 200), synth(hollow(104, .004, 8), 380, -3), layer("shards", -9, .8, 10, 800, 11000, 300))
    rem("void_push", -3.5, synth(drawn(180, 2600, 1.3), 70, -6), synth(weight(50, 10), 340, 0, 62), synth(rent(200, 3600, 10), 290, -4, 62))
    rem("shell", -10, layer("wood", 0, .55, 0, 120, 2400, 190), synth(hollow(174, .004, 16), 240, -3))

    # ---- the Chorus: the light goes, and comes again. They meet, and the mask gives.
    rem("finale_start", -6, synth(hollow(55, .12, 1.1), 820), synth(drawn(160, 2400, 1.2), 560, -6), synth(bell(196, TEMPLE, 4), 760, -5, 30))
    rem("finale_end", -13, synth(air(140, 2600, .16, 4.5), 480), synth(bell(294, TEMPLE, 7), 460, -5))
    rem("clash_lands", -1.2, layer("ring", -1, .72, 0, 420, 11000, 620), layer("snap", -1, .7, 0, 280, 8500, 150), synth(weight(42, 7), 480), synth(spine(3330, 7), 480, -8, 50))
    rem("mask_crack", -1.5, layer("snap", 0, .6, 0, 220, 9500, 190), layer("wood", -2, .5, 0, 110, 3000, 210), layer("snap", -3, .95, 95, 500, 11000, 120), layer("shards", -2, .66, 100, 400, 13000, 640), synth(weight(50, 9), 340, -3))
