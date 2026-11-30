"""The ElevenLabs takes for the combat bank (Assets/Kage/Editor/SfxSynth/CombatBank.cs).

Every take comes from the Sound Effects model (an `sfx` node on eleven_text_to_sound_v3, flow eAYinU1nIM3Lxi5CR5yO), prompted as plain
foley ending "isolated sound effect, no voice, no vocals". manifest.json is written by the bake harness from CombatBank.cs.

  python combat.py log FILE      add "key session generation signature" lines (from creative_run_flow_nodes / creative_get_generations)
  python combat.py fetch         download every logged take's own full-resolution mp3 and decode it (mono 44.1 kHz)
  python combat.py screen [KEY]  measure every take: level, length, and how voice-like it is
  python combat.py pick          keep the best takes per key (never a voice-like one, nor one in rejected.txt) as takes/<key>_NN.wav
  python combat.py sheet KEYS..  spectrogram sheet of a key's takes, for a look

Raw takes live outside the repo (RAW); only the kept takes, decoded to 16-bit WAV at -1 dBFS, go in takes/.
"""
import json
import os
import subprocess
import sys
import urllib.request
import wave
import zlib
from pathlib import Path

import numpy as np

HERE = Path(__file__).resolve().parent
RAW = Path(os.environ.get("COMBAT_RAW", r"C:\Users\sande\AppData\Local\Temp\claude\0846361b8cba9444\a7779c8a-78d2-4fc1-a4a5-2c2eb1af8950\scratchpad\combat_raw"))
TAKES = HERE / "takes"
GENS = HERE / "gens.tsv"
RATE = 44100
WS = "13050bed9d334e1fabc3425a9868f8c1"
URL = "https://elevenlabsusercontent.com/database/workspace/{ws}/content_generation/{s}/{g}/content.mp3?Expires=1796054400&KeyName=assets-cdn-key-1&Signature={sig}"
VOICE_LIMIT = 0.10      # share of a take's loud frames that are voiced at speech pitch, above which it is rejected


def manifest():
    return {r["key"]: r for r in json.load(open(HERE / "manifest.json", encoding="utf-8"))}


def gens():
    out = []
    if GENS.exists():
        for line in GENS.read_text().splitlines():
            p = line.split()
            if len(p) == 4:
                out.append(dict(key=p[0], session=p[1], gen=p[2], sig=p[3]))
    return out


def cmd_log(path):
    have = {g["gen"] for g in gens()}
    add = []
    for line in Path(path).read_text().splitlines():
        p = line.split()
        if len(p) == 4 and p[2] not in have:
            add.append(" ".join(p))
            have.add(p[2])
    with open(GENS, "a") as f:
        for a in add:
            f.write(a + "\n")
    print(f"logged {len(add)} takes ({len(have)} in all)")


def raw_mp3(g):
    return RAW / f"{g['key']}__{g['gen']}.mp3"


def decode(path):
    pcm = subprocess.run(["ffmpeg", "-loglevel", "error", "-i", str(path), "-af", "highpass=f=25", "-ac", "1", "-ar", str(RATE), "-f", "f32le", "-"],
                         capture_output=True, check=True).stdout
    return np.frombuffer(pcm, dtype=np.float32).astype(np.float64)


def cmd_fetch():
    RAW.mkdir(parents=True, exist_ok=True)
    got = 0
    for g in gens():
        p = raw_mp3(g)
        if p.exists() and p.stat().st_size > 1000:
            continue
        url = URL.format(ws=WS, s=g["session"], g=g["gen"], sig=g["sig"])
        req = urllib.request.Request(url, headers={"User-Agent": "kage-sfx-fetch"})
        with urllib.request.urlopen(req, timeout=60) as r:
            p.write_bytes(r.read())
        got += 1
    print(f"fetched {got} new takes into {RAW}")


# ------------------------------------------------------------------------------------------------ measuring

def frames(x, win, hop):
    n = max(0, 1 + (len(x) - win) // hop)
    if n == 0:
        return np.zeros((0, win))
    idx = np.arange(win)[None, :] + hop * np.arange(n)[:, None]
    return x[idx]


def voice_share(x):
    """Share of the loud 40 ms frames that are periodic at a speech pitch (75-450 Hz) with a wandering pitch, as a voice is.
    A steel ring is periodic too, but higher and steady; noise (swings, fire, water, rock) is not periodic at all."""
    win, hop = int(0.04 * RATE), int(0.01 * RATE)
    # band-limit to the voice band first, so a ring's high partials and a thump's sub don't decide it
    X = np.fft.rfft(x)
    f = np.fft.rfftfreq(len(x), 1 / RATE)
    X[(f < 70) | (f > 3500)] = 0
    y = np.fft.irfft(X, len(x))
    F = frames(y, win, hop)
    if len(F) == 0:
        return 0.0, 0
    e = (F ** 2).mean(axis=1)
    loud = e > e.max() * 10 ** (-30 / 10)
    lo, hi = int(RATE / 450), int(RATE / 75)
    f0 = np.zeros(len(F))
    r = np.zeros(len(F))
    w = np.hanning(win)
    for i in np.flatnonzero(loud):
        a = F[i] * w
        spec = np.fft.rfft(a, 2 * win)
        ac = np.fft.irfft(np.abs(spec) ** 2)[:win]
        if ac[0] <= 0:
            continue
        ac = ac / ac[0]
        k = lo + int(np.argmax(ac[lo:hi]))
        r[i] = ac[k]
        f0[i] = RATE / k
    periodic = loud & (r > 0.55)
    # A voice is rich in harmonics: at least three of the 2nd..10th within 20 dB of the strongest. A sine glide has none, a triangle one.
    harmonic = np.zeros(len(F), bool)
    nfft = 8192
    for i in np.flatnonzero(periodic):
        mag = np.abs(np.fft.rfft(F[i] * w, nfft))
        hs = []
        for k in range(1, 11):
            fk = k * f0[i]
            if fk > 3400:
                break
            b = int(round(fk * nfft / RATE))
            span = max(1, int(round(0.03 * b)))
            hs.append(mag[max(0, b - span): b + span + 1].max())
        if len(hs) >= 4:
            hs = 20 * np.log10(np.array(hs) + 1e-12)
            # and the voice's own low harmonics carry it: one of the first three within 12 dB of the strongest. A pitch tracked under a
            # steel ring's high partials (a phantom fundamental) has nothing down there.
            harmonic[i] = (hs[1:] > hs.max() - 20).sum() >= 3 and hs[:3].max() > hs.max() - 12
    # A voice's pitch rises and falls; a swept tone (a saw glide, a charge) moves one way and a held ring not at all. The harmonic share
    # counts only when the pitch, inside runs of harmonic frames, turns round at least twice.
    turns = 0
    i = 0
    while i < len(F):
        if not harmonic[i]:
            i += 1
            continue
        j = i
        while j < len(F) and harmonic[j]:
            j += 1
        if j - i >= 3:
            run = f0[i:j]
            d = np.diff(run) / run[:-1]
            d = d[(np.abs(d) > 0.005) & (np.abs(d) < 0.25)]                # an octave jump is a tracking slip, not a voice
            if len(d) > 1:
                turns += int((np.diff(np.sign(d)) != 0).sum())
        i = j
    n_loud = int(loud.sum())
    share = float(harmonic.sum()) / max(1, n_loud)
    return (share if turns >= 2 else 0.0), n_loud


def trimmed_len(x):
    peak = np.abs(x).max() + 1e-12
    idx = np.flatnonzero(np.abs(x) >= peak * 10 ** (-40 / 20))
    if len(idx) == 0:
        return 0.0
    env = np.abs(x)
    tail = np.flatnonzero(env >= peak * 10 ** (-55 / 20))
    return (tail[-1] - idx[0]) / RATE


def crest(x, hit):
    """For a blow: how much of the energy sits in its first 60 ms after the onset (a punchy hit is front-loaded)."""
    peak = np.abs(x).max() + 1e-12
    on = np.flatnonzero(np.abs(x) >= peak * 10 ** (-12 / 20))
    if len(on) == 0:
        return 0.0
    s = on[0]
    head = (x[s:s + int(0.06 * RATE)] ** 2).sum()
    return float(head / ((x[s:] ** 2).sum() + 1e-12))


def measure(g, m):
    x = decode(raw_mp3(g))
    peak = float(np.abs(x).max() + 1e-12)
    v, loud = voice_share(x)
    d = m[g["key"]]
    return dict(key=g["key"], gen=g["gen"], peak_db=20 * np.log10(peak), length=trimmed_len(x), voice=v, punch=crest(x, d["hit"]))


def score(t, d):
    if t["voice"] > VOICE_LIMIT or t["peak_db"] < -36 or t["length"] < 0.05:
        return -1.0
    s = 1.0 - 2.0 * t["voice"]
    want = d["seconds"]
    s -= 0.5 * max(0.0, t["length"] - (want + 0.4))             # drifted on past what was asked
    if d["hit"]:
        s += 0.8 * t["punch"]
    return s


def cmd_screen(only=None):
    m = manifest()
    for g in gens():
        if only and g["key"] != only:
            continue
        if not raw_mp3(g).exists():
            continue
        t = measure(g, m)
        flag = "VOICE" if t["voice"] > VOICE_LIMIT else ""
        print(f"{t['key']:32s} {t['gen']}  peak {t['peak_db']:6.1f} dB  len {t['length']:.2f}s  voice {t['voice']:.2f}  punch {t['punch']:.2f}  {flag}")


def write_wav(path, x):
    path.parent.mkdir(parents=True, exist_ok=True)
    x = x / (np.abs(x).max() + 1e-12) * 10 ** (-1 / 20)
    rng = np.random.default_rng(zlib.crc32(path.name.encode()))          # a stable seed: the same take writes the same bytes
    pcm = np.clip(np.round(x * 32767 + rng.random(len(x)) - rng.random(len(x))), -32768, 32767).astype(np.int16)
    with wave.open(str(path), "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(RATE)
        w.writeframes(pcm.tobytes())


def rejected():
    f = HERE / "rejected.txt"
    return {l.strip() for l in f.read_text().splitlines() if l.strip() and not l.startswith("#")} if f.exists() else set()


def cmd_pick():
    m = manifest()
    by = {}
    out = rejected()
    for g in gens():
        if raw_mp3(g).exists() and g["gen"] not in out:
            by.setdefault(g["key"], []).append(g)
    picks, short = {}, []
    for key, d in m.items():
        rows = []
        for g in by.get(key, []):
            t = measure(g, m)
            rows.append((score(t, d), t, g))
        rows.sort(key=lambda r: -r[0])
        good = [r for r in rows if r[0] >= 0][: d["takes"]]
        if len(good) < d["takes"]:
            short.append(f"{key} ({len(good)}/{d['takes']} of {len(rows)})")
        for f in TAKES.glob(key + "_*.wav"):
            if f.stem[:-3] == key:
                f.unlink()
        for i, (s, t, g) in enumerate(good):
            write_wav(TAKES / f"{key}_{i + 1:02d}.wav", decode(raw_mp3(g)))
        picks[key] = [dict(gen=t["gen"], voice=round(t["voice"], 3), length=round(t["length"], 2), score=round(s, 2)) for s, t, g in good]
    (HERE / "picks.json").write_text(json.dumps(picks, indent=1))
    print(f"kept takes for {sum(1 for v in picks.values() if v)} of {len(m)} keys")
    if short:
        print("short of good takes: " + ", ".join(short))


def cmd_sheet(keys):
    from PIL import Image, ImageDraw
    rows = []
    for key in keys:
        for g in gens():
            if g["key"] == key and raw_mp3(g).exists():
                rows.append((key, g, decode(raw_mp3(g))))
    W, H = 640, 110
    img = Image.new("RGB", (W, H * max(1, len(rows))), (8, 8, 12))
    dr = ImageDraw.Draw(img)
    for r, (key, g, x) in enumerate(rows):
        win, hop = 1024, 256
        F = frames(np.pad(x, (0, win)), win, hop) * np.hanning(win)
        S = 20 * np.log10(np.abs(np.fft.rfft(F, axis=1)) + 1e-9)
        S = S - S.max()
        S = np.clip((S + 80) / 80, 0, 1)
        S = S[:, : int(len(S[0]) * 16000 / (RATE / 2))]
        im = Image.fromarray((np.flipud(S.T) * 255).astype(np.uint8)).resize((W, H - 14))
        img.paste(Image.merge("RGB", (im, im.point(lambda v: v * 0.7), im.point(lambda v: v * 0.4))), (0, r * H + 14))
        dr.text((4, r * H + 1), f"{key} {g['gen']}  {len(x) / RATE:.2f}s (0-16 kHz)", fill=(230, 230, 230))
    out = RAW / ("sheet_" + "_".join(keys)[:80] + ".png")
    img.save(out)
    print(out)


if __name__ == "__main__":
    c = sys.argv[1] if len(sys.argv) > 1 else ""
    if c == "log":
        cmd_log(sys.argv[2])
    elif c == "fetch":
        cmd_fetch()
    elif c == "screen":
        cmd_screen(sys.argv[2] if len(sys.argv) > 2 else None)
    elif c == "pick":
        cmd_pick()
    elif c == "sheet":
        cmd_sheet(sys.argv[2:])
    else:
        print(__doc__)
