"""Offline meters for shipped WAVs and repeatable high-density cue sheets.
Run with numpy, scipy and ffmpeg. Optional --limiter accepts a raw 48k stereo
f32le stdin/stdout processor. No game, editor or device is launched.
"""
from collections import defaultdict
from pathlib import Path
import argparse
import re
import subprocess
import sys

import numpy as np
from scipy.io import wavfile
from scipy.signal import resample_poly

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from foley.boss_mix import A, BLOOM, CONTACTS, DOMAIN, GIANT, GUARDS, RATE, TITANS, peak

ROOT = Path(__file__).resolve().parents[3] / "Assets/Kage"
AUDIO = ROOT / "Resources/Audio"
BANK = defaultdict(list)
MIX = (ROOT / "Content/CoreUI/Audio/AudioMix.asset").read_text()
CATS = [dict(re.findall(r"(\w+): ([\d.]+)", row)) for row in MIX.split("  - id: ")[1:]]
for folder in (AUDIO / "SFX", ROOT / "Content/CoreUI/Audio/SFX"):
    for path in sorted(folder.rglob("*.wav")):
        BANK[re.sub(r"_\d\d$", "", path.stem)].append(path)


def db(x):
    return 20 * np.log10(max(1e-12, x))


def audit():
    crests, attacks, widths, top, count = [], [], [], (-100, ""), 0
    centroid = defaultdict(list)
    for key, files in BANK.items():
        for path in files:
            rate, pcm = wavfile.read(path)
            x = pcm.astype(float).reshape(len(pcm), -1) / 32768
            level = db(peak(x))
            count += 1
            top = max(top, (level, path.name))
            if level > -1 or not np.isfinite(x).all():
                raise ValueError((path, level))
            if key not in CONTACTS:
                continue
            if x.shape[1] != (2 if key in TITANS | BLOOM else 1):
                raise ValueError(f"Channel mismatch: {path}")
            crest = db(abs(x).max() / np.sqrt(np.mean(x ** 2)))
            rise = np.flatnonzero(np.max(abs(x), axis=1) >= .75 * abs(x).max())[0] * 1000 / rate
            width = len(x) * 1000 / rate
            if not (8 <= crest <= 12 and rise < 5 and 150 <= width <= 450):
                raise ValueError((path, crest, rise, width))
            crests.append(crest)
            attacks.append(rise)
            widths.append(width)
            y = x.mean(axis=1)
            f = np.fft.rfftfreq(len(y), 1/rate)
            power = abs(np.fft.rfft(y)) ** 2
            if key == "def_parry_kage" or key in GUARDS:
                centroid["guard" if key in GUARDS else "steel"].append(np.average(f, weights=power))
            if key in TITANS:
                bass = power[(f >= 40) & (f <= 90)].sum()
                bite = power[(f >= 2500) & (f <= 5000)].sum()
                if bass < 10 * bite:
                    raise ValueError(f"Presence pocket too shallow: {path}")
    print(f"{count} WAVs, max {top[0]:.3f} dBTP ({top[1]})")
    print(f"{len(crests)} impacts: {min(crests):.2f}..{max(crests):.2f} dB crest, "
          f"75% peak by {max(attacks):.2f} ms, {min(widths):.0f}..{max(widths):.0f} ms")
    print("Power centroid Hz:", {k: round(np.mean(v)) for k, v in centroid.items()})
    if np.mean(centroid["guard"]) >= np.mean(centroid["steel"]):
        raise ValueError("Guard too bright")


def events(scene):
    # Frame, key, bus, gain, pitch. Deliberately omit hitstop gaps and keep
    # all events, even if the runtime cooldown would coalesce adjacent cues.
    if scene == "lock":
        yield 2, A + "tell_gold", 8, .64, 1
        for i, frame in enumerate((26, 40, 52, 63, 73)):
            yield frame - 13, A + "ring_whip", 10, .82, 1
            yield frame, A + "blade_catch", 0, .52, 1
            yield frame, "def_parry_perfect", 0, 1, 2 ** (i * .75 / 12)
        yield 73, A + "prison_shatter", 12, 1, 1
        yield 73, A + "ring_tail", 11, .67, .91
    elif scene == "judgment":
        for i, frame in enumerate((0, 28, 54, 78, 90, 112, 123, 134, 154, 188)):
            yield frame - 18, A + "tell_gold", 8, .68 * .64, 1
            if i < 9:
                yield frame, A + "requiem_bell", 4, 1, .9 + .045 * i
            else:
                yield frame, A + "requiem_last", 12, 1, 1
            yield frame, A + "blade_catch", 0, .52, 1
            yield frame, "def_parry_perfect", 0, 1, 2 ** (min(i, 5) * .75 / 12)
    elif scene == "susanoo":
        for i, frame in enumerate(range(0, 192, 26)):
            yield frame - 26, GIANT + ("glint" if i % 3 == 0 else "gold"), 8, 1, 1
            yield frame, GIANT + ("wave", "fist", "sweep")[i % 3], 1, 1, 1
            if i % 3 == 0:
                yield frame, GIANT + "crest", 1, 1, 1
            else:
                yield frame, GIANT + "crack", 1, 1, 1
                yield frame, "def_parry_perfect", 0, 1, 1
    else:
        yield 18, DOMAIN + "rally", 1, 1, 1
        yield 48, DOMAIN + "rush", 1, 1, 1
        for i in range(11):
            great = i == 10
            frame = 152 if great else 78 + i // 2 * 13 + i % 2 * 7
            yield 18 + 2*i, DOMAIN + "gathers", 1, 1 if great else .8, .7 if great else 1 + i * .05
            yield frame - (20 if great else 16), DOMAIN + "dives", 8, 1 if great else .85, .72 if great else 1 + i * .03
            yield frame, DOMAIN + ("deck" if great else "sticks"), 1, 1, .9 if great else 1 + i % 3 * .03
            if i % 2 == 0:
                yield frame, "def_parry_perfect", 0, 1, 2 ** (i / 2 * .75 / 12)


def loudness(x):
    args = ["ffmpeg", "-hide_banner", "-f", "f32le", "-ar", str(RATE), "-ac", "2",
            "-i", "-", "-af", "ebur128=peak=true", "-f", "null", "-"]
    log = subprocess.run(args, input=x.astype("<f4").tobytes(), capture_output=True, check=True).stderr.decode()
    return re.findall(r"I:\s+(-?[\d.]+) LUFS", log)[-1]


def render(scene, processor):
    rng = np.random.default_rng(17)
    active, takes = defaultdict(list), defaultdict(int)
    combat = np.zeros((RATE * 6, 2))
    duck = np.ones(len(combat))
    maximum = 0
    for frame, key, bus, gain, pitch in sorted(events(scene)):
        at = (frame + 36) * 800
        clips = BANK[key]
        cat = CATS[bus]
        rate, pcm = wavfile.read(clips[takes[key] % len(clips)])
        takes[key] += 1
        if key not in ("def_parry_perfect", A + "requiem_bell", A + "requiem_last"):
            pitch *= 1 + float(cat["pitchVariance"]) * rng.uniform(-1, 1)
        x = resample_poly(pcm.astype(float).reshape(len(pcm), -1) / 32768,
                          100, round(100 * pitch * rate / RATE), axis=0)
        end = at + len(x)
        combat[at:end] += x * gain * float(cat["level"])
        if int(cat["ducks"]):
            u = np.clip((np.arange(6720) / RATE - .1) / .04, 0, 1)
            duck[at:at+len(u)] = np.minimum(duck[at:at+len(u)], .58 + .42*u*u*(3-2*u))
        active[bus] = [v for v in active[bus] if v > at] + [end]
        if len(active[bus]) > int(cat["voices"]):
            raise ValueError(f"Bus {bus} full on {key} at frame {frame}")
        maximum = max(maximum, sum(v > at for group in active.values() for v in group))
    wind = wavfile.read(BANK["amb_wind_taiko_loop"][0])[1][:len(combat)] / 32768
    bed = np.column_stack((wind, wind)) * .6 * .67 * duck[:, None]
    music = np.zeros_like(combat)
    if scene in ("judgment", "lock"):
        bed *= .25
        args = ["ffmpeg", "-loglevel", "error", "-i", str(AUDIO / "Music/akari/intense.ogg"),
                "-t", "6", "-ar", str(RATE), "-ac", "2", "-f", "f32le", "-"]
        music = np.frombuffer(subprocess.check_output(args), "<f4").reshape(-1, 2) * .55 * duck[:, None]
    combat *= .46
    raw = combat + bed + music
    web = combat * (.32 / .46) + bed + music
    total = maximum + 1 + int(music.any())
    real = int(re.search(r"m_RealVoiceCount: (\d+)", (ROOT.parents[1] / "ProjectSettings/AudioManager.asset").read_text())[1])
    if total > real:
        raise ValueError(f"{total} voices exceeds {real}")
    print(f"{scene}: {total}/{real} voices, combat/wind/music LUFS {loudness(combat)}/{loudness(bed)}/"
          f"{loudness(music) if music.any() else 'absent'}, raw {db(peak(raw)):.2f} dBTP")
    if processor:
        limited = subprocess.check_output(processor, input=raw.astype("<f4").tobytes())
        output = np.frombuffer(limited, "<f4").reshape(raw.shape)
        # Force gain reduction even when the normal calibrated mix has headroom.
        hot = subprocess.check_output(processor, input=(raw * 3).astype("<f4").tobytes())
        overload = db(peak(np.frombuffer(hot, "<f4").reshape(raw.shape)))
        if not output.any() or db(peak(output)) > -1 or db(peak(web)) > -1 or not -4 <= overload <= -1:
            raise ValueError(f"Insufficient headroom in {scene}")
        print(f"  master {db(peak(output)):.2f} dBTP, WebGL reserve {db(peak(web)):.2f} dBTP, 3x overload {overload:.2f} dBTP")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--limiter", nargs="+")
    args = parser.parse_args()
    audit()
    for name in ("judgment", "lock", "susanoo", "rush"):
        render(name, args.limiter)
