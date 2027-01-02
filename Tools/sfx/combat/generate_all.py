"""Bake the shipped combat mix, or explicitly export the legacy 177-key arena bank.

    python -m pip install numpy scipy
    python Tools/sfx/combat/generate_all.py --polish
    python Tools/sfx/combat/generate_all.py --legacy

Set OUT_DIR to choose a different destination. Paths in the default bank are
relative to the Unity project, independent of the current working directory.
Melee impacts use the checked-in WAVs in takes/. No Unity installation is needed.
"""
import os
from pathlib import Path
import wave

import numpy as np

from bank import BANK
from dsp_core import RATE, Voice, biquad


DEFAULT_ROOT = Path(__file__).resolve().parents[3] / "Assets/Kage/Resources/Audio/SFX"
OUT_DIR = Path(os.environ.get("OUT_DIR", DEFAULT_ROOT))
FADE = round(.015 * RATE)
CONTACT = int(.003 * RATE) + 1
PCM_SCALE = 32768


def align_contact(y):
    # Accentuate the first crest with a smooth gain envelope. Cutting to a
    # later maximum would erase the first stroke of a double hit or riposte.
    envelope = np.abs(y)
    early = int(np.argmax(envelope[:CONTACT]))
    gain = max(1.0, 1.035 * np.max(envelope) / max(envelope[early], 1e-12))
    # Release before the end of the allowed contact window.
    weight = np.ones(len(y))
    weight[early:CONTACT] = .5 + .5 * np.cos(np.linspace(0, np.pi, CONTACT - early))
    weight[CONTACT:] = 0
    return y * (1 + (gain - 1) * weight)


def master(samples, db, impact, rng):
    if not np.isfinite(samples).all() or not np.any(samples):
        raise ValueError("Recipe produced an invalid signal")
    y = biquad(samples, "hp", 18)
    if impact:
        y = align_contact(y)
    # Parallel harmonics and a denser body for hits at the top of the mix.
    drive = np.interp(db, [-7.5, -4, -2, -.5], [.87, 1.28, 1.91, 2.63])
    y = np.tanh(drive * y / np.max(np.abs(y)))
    target = 10 ** (db / 20)
    y *= target / np.max(np.abs(y))
    audible = np.flatnonzero(np.abs(y) >= .001)
    y = y[:audible[-1] + 1].copy()
    if not .05 < len(y) / RATE < 2.40:
        raise ValueError(f"Trimmed length {len(y) / RATE:.4f}s outside bank limits")
    taper = np.ones(len(y))
    taper[-FADE:] = .5 + .5 * np.cos(np.linspace(0, np.pi, FADE))
    y *= taper
    # Remove the finite clip's residual mean while preserving its faded end.
    y -= taper * (np.sum(y) / np.sum(taper))
    if impact:
        # Mastering can move a crest slightly. This pass is normally unity.
        if np.argmax(np.abs(y)) >= CONTACT:
            y = align_contact(y)
            y -= taper * (np.sum(y) / np.sum(taper))
    crest = int(np.argmax(np.abs(y)))
    target_code = round(target * PCM_SCALE)
    scaled = y * (target_code / abs(y[crest]))
    tpdf = rng.random(len(y)) - rng.random(len(y))
    pcm = np.clip(np.rint(scaled + tpdf), -target_code, target_code).astype("<i2")
    # Guarantee the closest representable sample peak even when dither at the
    # extremum rounds inward. The cosine tail terminates at digital silence.
    pcm[crest] = target_code if y[crest] > 0 else -target_code
    pcm[-1] = 0
    return pcm


def verify(path, db, impact):
    with wave.open(str(path), "rb") as wav:
        channels = wav.getnchannels()
        if (channels, wav.getsampwidth(), wav.getframerate(), wav.getcomptype()) != (1, 2, RATE, "NONE"):
            raise ValueError(f"{path}: expected mono 16-bit PCM at {RATE} Hz")
        frames = wav.getnframes()
        pcm = np.frombuffer(wav.readframes(frames), dtype="<i2").astype(np.int32)
    seconds = frames / RATE
    if len(pcm) != frames or not .05 < seconds < 2.40:
        raise ValueError(f"{path}: invalid duration or truncated data")
    level = np.abs(pcm)
    crest = int(level.argmax())
    peak = int(level[crest])
    if peak != round(PCM_SCALE * 10 ** (db / 20)):
        raise ValueError(f"{path}: peak did not quantize to the target")
    if abs(np.mean(pcm)) > .5 or pcm[-1] != 0:
        raise ValueError(f"{path}: DC or incomplete fade")
    if impact and (crest >= CONTACT or np.max(level[:8]) < 32):
        raise ValueError(f"{path}: late impact or silent onset")
    return seconds, channels, 20 * np.log10(peak / PCM_SCALE), crest / RATE


def bake(path, samples, db, impact):
    # Publish only after the new file passes readback, even on a rebake.
    temp = path.with_suffix("." + os.urandom(8).hex() + ".tmp")
    try:
        with wave.open(str(temp), "wb") as wav:
            wav.setparams((1, 2, RATE, 0, "NONE", "not compressed"))
            wav.writeframes(samples.tobytes())
        stats = verify(temp, db, impact)
        if not path.exists() or path.read_bytes() != temp.read_bytes():
            temp.replace(path)
        return stats
    finally:
        temp.unlink(missing_ok=True)


def generate(out_dir=OUT_DIR):
    keys = set()
    total = 0
    for folder, rows in BANK.items():
        destination = Path(out_dir) / folder
        destination.mkdir(parents=True, exist_ok=True)
        for key, variants, db, seconds, (impact, tonal), recipe in rows:
            if key in keys:
                raise ValueError(f"Duplicate bank key {key}")
            keys.add(key)
            for take in range(1, variants + 1):
                # Seed by key and take so edits to another row cannot alter this clip.
                rng = np.random.default_rng([*key.encode("ascii"), take])
                spread = rng.uniform(.03, .06)
                position = 0 if variants == 1 else 2 * (take - 1) / (variants - 1) - 1
                pitch = 1 if tonal else 1 + position * spread
                voice = Voice(seconds, rng, pitch)
                suffix = "" if variants == 1 else f"_{take:02d}"
                name = f"{key}{suffix}.wav"
                pcm = master(recipe(voice), db, impact, rng)
                duration, channels, peak, crest = bake(destination / name, pcm, db, impact)
                print(f"{folder}/{name:<40} {duration:.4f} s  {channels} ch  {peak:.4f} dBFS  "
                      f"peak at {crest * 1000:.2f} ms")
                total += 1
    if (len(keys), total) != (177, 305):
        raise ValueError(f"Incomplete manifest: {len(keys)} keys, {total} clips")
    print(f"Verified {total} WAVs for {len(keys)} keys in {len(BANK)} folders under {out_dir}")


if __name__ == "__main__":
    import argparse
    import sys
    parser = argparse.ArgumentParser(description=__doc__)
    mode = parser.add_mutually_exclusive_group()
    mode.add_argument("--polish", action="store_true", help="Only combat refinements and peak trims")
    mode.add_argument("--legacy", action="store_true", help="Export the previous arena bank to OUT_DIR")
    parser.add_argument("--check", action="store_true", help="Compare the shipped bake without writing")
    args = parser.parse_args()
    if args.legacy:
        if args.check or OUT_DIR.resolve() == DEFAULT_ROOT.resolve():
            parser.error("--legacy needs a separate OUT_DIR and does not support --check")
        generate()
    else:
        sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
        from foley import bake as foley
        foley.build(OUT_DIR, check=args.check, polish_only=args.polish)
