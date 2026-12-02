"""KAGE's mono synthesis voice. Frequencies are Hz and envelope times are seconds.

A decay length is the time to -48 dB. Layers share a sample clock so e.g. a
second dagger contact can be placed exactly 45 ms after the first.
"""
import numpy as np
from scipy import signal


RATE = 44100
TAU = 2 * np.pi


def decay(t, length):
    return np.exp(-5.53 * t / length)


def attack(t, seconds):
    return np.sin(np.minimum(t / seconds, 1) * np.pi / 2) ** 2


def delay(samples, seconds):
    offset = round(seconds * RATE)
    result = np.zeros_like(samples)
    if offset < len(samples):
        result[offset:] = samples[:len(samples) - offset]
    return result


def biquad(samples, mode, hz, q=0.707):
    # RBJ low-pass, high-pass and constant-peak band-pass biquads.
    w = TAU * np.clip(hz, 25, RATE * .46) / RATE
    c, alpha = np.cos(w), np.sin(w) / (2 * q)
    if mode == "bp":
        b = [alpha, 0, -alpha]
    elif mode == "hp":
        b = np.array([1, -2, 1]) * ((1 + c) / 2)
    elif mode == "lp":
        b = np.array([1, 2, 1]) * ((1 - c) / 2)
    else:
        raise ValueError(mode)
    return signal.lfilter(b, [1 + alpha, -2 * c, 1 - alpha], samples)


def phase(hz):
    return TAU / RATE * np.cumsum(hz)


class Voice:
    def __init__(self, seconds, rng, pitch):
        self.t = np.arange(round(seconds * RATE)) / RATE
        self.length = seconds
        self.rng = rng
        self.pitch = pitch

    def noise(self, mode, hz, q=.8):
        y = biquad(self.rng.standard_normal(self.t.size), mode, hz * self.pitch, q)
        return y / np.sqrt(np.mean(y * y))

    def band(self, hz, length, q=.85):
        return self.noise("bp", hz, q) * decay(self.t, length)

    def sweep(self, start, end, span, bend=.7):
        progress = np.minimum(self.t / span, 1) ** bend
        instantaneous = start * (end / start) ** progress
        return np.sin(phase(instantaneous * self.pitch))

    def thump(self, start, end, length):
        t = self.t
        hz = end + (start - end) * np.exp(-t / (length * .13))
        p = phase(hz * self.pitch)
        return (np.sin(p) + .17 * np.sin(2 * p)) * decay(t, length)

    def knock(self, hz, length=.10):
        t = self.t
        p = TAU * self.pitch * hz * t
        return ((np.sin(p + .4) + .55 * np.sin(p * 1.59)) * decay(t, length)
                + .42 * np.sin(p * 2.83) * decay(t, length * .51))

    def blow(self, start, end, length, crack):
        return (self.thump(start, end, length) + .44 * self.knock(crack * .30, length * .38)
                + .41 * self.band(crack, .047) + .16 * self.band(4700, .021))

    def steel(self, hz, length, hardness=1, shimmer=0):
        # Struck bars have non-integer mode ratios. High modes lose energy first.
        t = self.t
        y = np.zeros_like(t)
        for i, (ratio, level) in enumerate(zip((1, 1.47, 2.41, 3.76, 5.12, 6.79),
                                                (1, .73, .55, .37, .22, .13))):
            freq = hz * self.pitch * ratio
            if freq > RATE * .45:
                continue
            angle = TAU * freq * t + self.rng.uniform(.0, 1.25)
            vibration = np.sin(angle)
            if shimmer:
                vibration += shimmer * np.sin(angle + TAU * (3 + i * .9) * t)
            y += level * hardness ** (i / 3) * vibration * decay(t, length / (1 + i * .24))
        return y

    def bell(self, midi, length):
        # Concert pitch. Timbre varies with the strike, never the note frequency.
        t = self.t
        p = TAU * (440 * 2 ** ((midi - 69) / 12)) * t
        return (np.sin(p) * decay(t, length)
                + .44 * np.sin(2 * p) * decay(t, length * .74)
                + self.rng.uniform(.17, .25) * np.sin(4 * p) * decay(t, length * .45))

    def gong(self, midi, length):
        t = self.t
        return (self.bell(midi, length) + .47 * self.bell(midi + 12, length * .81)
                + .32 * self.bell(midi + 19, length * .63) * (.68 + .32 * np.cos(TAU * 4 * t)))

    def air(self, start, end, length, rise=.16, q=1.35):
        # Slide through overlapping resonators driven by one noise excitation.
        t = self.t
        position = np.minimum(t / (length * .8), 1) * 6
        white = self.rng.standard_normal(t.size)
        y = np.zeros_like(t)
        for i, center in enumerate(np.geomspace(start, end, 7)):
            filtered = biquad(white, "bp", center * self.pitch, q)
            weight = np.maximum(0, 1 - np.abs(position - i))
            y += weight * filtered / np.sqrt(np.mean(filtered ** 2))
        return y * attack(t, length * rise) * decay(np.maximum(0, t - length * rise), length * .84)

    def spark(self, length, hz=5200):
        return .62 * self.band(hz, length, 1.6) + .38 * self.noise("hp", 6200) * decay(self.t, length * .43)

    def cut(self, hz, length, body=1):
        tear = self.air(8100, 2650, min(.15, length * .44), .018, 1.5)
        return (.58 * tear + .45 * self.spark(.026) + .46 * self.steel(hz, length, 1.12)
                + body * self.thump(208, 68, length * .69))

    def grains(self, length, rate, hz, width):
        # Sparse excitations through a ringing band, useful for coals and rubble.
        t = self.t
        n = max(1, round(length * rate))
        times = self.rng.uniform(0, length, n)
        ticks = np.zeros_like(t)
        indices = np.minimum((times * RATE).astype(int), len(t) - 1)
        np.add.at(ticks, indices, self.rng.uniform(.48, 1.0, n) * decay(times, length * 2.4))
        kernel_t = t[:max(2, round(width * RATE))]
        kernel = np.cos(TAU * hz * self.pitch * kernel_t) * decay(kernel_t, width)
        return signal.fftconvolve(ticks, kernel, mode="full")[:len(t)]

    def fire(self, length):
        return (.41 * self.air(1500, 4000, length, .08, .65)
                + .80 * self.grains(length, 170, 3020, .008) + .25 * self.band(740, length * .55))

    def electric(self, length):
        t = self.t
        p = phase((1700 + 1250 * np.exp(-t / .021)) * self.pitch)
        arc = np.sin(p + 2.8 * np.sin(1.43 * p) * decay(t, length * .6))
        gate = (.34 + .66 * (.5 + .5 * np.cos(TAU * (55 * t + 150 * t * t))) ** 5)
        return (.70 * arc * gate * decay(t, length) + .7 * self.spark(.024)
                + .85 * self.grains(length, 120, 4700, .006))

    def water(self, length):
        t = self.t
        spray = .49 * self.air(850, 4700, length, .065, .8)
        for at, hz in zip((.025, .073, .16, .29, .43), (570, 780, 630, 1170, 930)):
            dur = min(.085, length * .25)
            bubble = self.sweep(hz, hz * 2.4, dur) * attack(t, .002) * decay(t, dur)
            spray += .36 * delay(bubble, length * at)
        return spray

    def stone(self, length):
        return (.60 * self.band(750, length * .70, .65) + .85 * self.grains(length, 76, 480, .028)
                + .54 * self.grains(length * .84, 94, 1720, .013))

    def chain(self, length):
        y = np.zeros_like(self.t)
        for i, at in enumerate((0, .09, .20, .35, .54, .76)):
            ring = self.steel((1230, 1780, 940)[i % 3], length * .25)
            y += (1 - at * .94) * delay(ring, length * at)
        return y

    def plate(self, hz, length, buckle=.12):
        """A struck armour plate flexes flat. Its low modes slip down together."""
        t = self.t
        p = phase(hz * self.pitch * (1 + buckle * np.exp(-t / .026)))
        body = np.zeros_like(t)
        for ratio, gain, sustain in ((1, 1, 1), (1.38, .72, .80), (2.16, .47, .59), (3.14, .29, .37)):
            body += gain * np.sin(p * ratio + .46) * decay(t, length * sustain)
        return body

    def armour_break(self, hz, length, bass):
        # Rivets shear in quick succession. Heavier plates land progressively
        # farther apart; their short low modes leave space between contacts.
        y = (1.48 * self.thump(bass * 3.8, bass, length * .85)
             + .93 * self.plate(hz, length * .55, .30)
             + .72 * self.band(1160, .080) + .43 * self.knock(590, .062))
        for at in (.013, .033, .056):
            rivet = self.knock(self.rng.uniform(590, 820), .042) + .41 * self.band(1480, .031)
            y += .46 * delay(rivet, at * self.rng.uniform(.90, 1.10))
        for at, ratio, gain in ((.14, 1.16, .68), (.29, .83, .52), (.48, 1.28, .34), (.67, .76, .25)):
            panel = self.plate(hz * ratio, length * .29) + .42 * self.knock(330, .055)
            y += gain * delay(panel, length * at * self.rng.uniform(.93, 1.07))
        return y

    def shards(self, length):
        y = self.spark(.045) + .58 * self.band(2450, .085)
        for at in np.sort(self.rng.uniform(.025, .79, max(4, round(17 * length)))):
            shard = self.steel(self.rng.uniform(1310, 3680), min(.22, length * .48), .75)
            y += .36 * (1 - .8 * at) * delay(shard, at * length)
        return y

    def rumble(self, length):
        body = self.noise("lp", 170)
        return biquad(body, "hp", 40) * decay(self.t, length)

    def rise(self, samples, length):
        return samples * attack(self.t, length * .77) * decay(np.maximum(0, self.t - length * .77), length * .24)
