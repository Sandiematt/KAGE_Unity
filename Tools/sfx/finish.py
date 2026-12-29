"""Clean every downloaded take and copy it into the game, then draw a review sheet.

For each raw take (mono 44.1 kHz WAV, from track.py unpack):
  * the leading silence goes (the first sample within 40 dB of the take's peak starts it, minus 2 ms),
  * the tail ends where the sound drops 50 dB below its peak (with a 15 ms fade so it never clicks),
  * the peak is normalised to -1 dBFS, then written as 16-bit mono WAV to Assets/Kage/Resources/Audio/SFX/<folder>/.
Loops (manifest.LOOPS) keep their full length and get a crossfaded seam instead.

python finish.py            -> process every raw take, print a table, write review sheets to the scratch folder
"""
import os
import subprocess
import sys
import wave
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw

from manifest import ROWS, LOOPS

HERE = Path(__file__).resolve().parent
# SFX_RAW points at a folder of <stem>.wav takes. Decode them from each generation's own full_res_url file
# (creative_get_generations), not from a sandbox pack: the pack's mp3 preview is a second lossy encode, folded to mono.
RAW = Path(os.environ.get("SFX_RAW", r"C:\Users\sande\AppData\Local\Temp\claude\8ec766b165f136a9\0f203d86-748e-4526-b9de-590c7c57ec78\scratchpad\raw\takes"))
SHEETS = RAW.parent / "sheets"
GAME = HERE.parent.parent / "Assets" / "Kage" / "Resources" / "Audio" / "SFX"
# the menus' sounds ship in the CoreUI Addressables group (docs/adr/0017)
MENU = HERE.parent.parent / "Assets" / "Kage" / "Content" / "CoreUI" / "Audio" / "SFX"
RATE = 44100
LOOP_SECONDS = 10.0     # amb_wind_taiko_loop's generated length
QUIET_DB = -24         # a take this far under full scale came out thin: it gets a retake
FOLDER = {r[0]: r[1] for r in ROWS}
# The fight's sounds are synthesised now (Assets/Kage/Editor/SfxSynth, Kage > Audio > Bake Combat Sounds): this script never writes or removes
# anything in those folders. Only the HUD, UI and Ambience clips still come from ElevenLabs takes.
SYNTH_FOLDERS = {"Defence", "Unarmed", "Weapons", "RageArts", "Locomotion", "Boss", "Core"}
# The menus' click is baked by the same synth (the arena game's own click, CombatBank.UiKeys), so this script leaves it alone too.
SYNTH_KEYS = {"ui_nav_confirm"}


def key_of(stem):
    if len(stem) > 3 and stem[-3] == "_" and stem[-2:].isdigit():
        return stem[:-3]
    return stem


def read(path):
    raw = subprocess.run(["ffmpeg", "-loglevel", "error", "-i", str(path), "-af", "highpass=f=30", "-ac", "1", "-ar", str(RATE), "-f", "s16le", "-"],
                         capture_output=True, check=True).stdout
    return np.frombuffer(raw, dtype=np.int16).astype(np.float32) / 32768.0


def write(path, x):
    path.parent.mkdir(parents=True, exist_ok=True)
    pcm = (np.clip(x, -1, 1) * 32767).astype(np.int16)
    with wave.open(str(path), "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(RATE)
        w.writeframes(pcm.tobytes())


def envelope_db(x, win=256):
    n = len(x) // win
    if n == 0:
        return np.array([-120.0])
    frames = x[: n * win].reshape(n, win)
    return 20 * np.log10(np.sqrt((frames ** 2).mean(axis=1)) + 1e-9)


def clean(x, loop=False):
    peak = float(np.abs(x).max()) + 1e-9
    if loop:
        # ElevenLabs made it seamless (loop=true): find its true start past the codec's delay and keep exactly its length
        idx = np.flatnonzero(np.abs(x) >= peak * 10 ** (-60 / 20))
        s = idx[0] if len(idx) else 0
        n = int(round(LOOP_SECONDS * RATE))
        x = x[s:s + n].copy()
        edge = int(0.004 * RATE)                                          # a 4 ms blend across the seam against any codec click
        ramp = np.linspace(0, 1, edge, dtype=np.float32)
        x[:edge] = x[:edge] * ramp + x[-edge:] * (1 - ramp)
    else:
        start_thr = peak * 10 ** (-40 / 20)
        idx = np.flatnonzero(np.abs(x) >= start_thr)
        if len(idx) == 0:
            return None
        s = max(0, idx[0] - int(0.002 * RATE))
        env = envelope_db(x[s:])
        loud = np.flatnonzero(env >= max(20 * np.log10(peak) - 45, -62))    # the tail ends at the sound, not the codec's hiss
        e = s + (loud[-1] + 1) * 256 if len(loud) else len(x)
        x = x[s:min(len(x), e)].copy()
        fade = min(len(x) // 4, int(0.015 * RATE))
        if fade > 0:
            x[-fade:] *= np.linspace(1, 0, fade, dtype=np.float32)
    return x * (10 ** (-1 / 20) / (float(np.abs(x).max()) + 1e-9))


def stats(x, raw_peak):
    spec = np.abs(np.fft.rfft(x * np.hanning(len(x))))
    freqs = np.fft.rfftfreq(len(x), 1 / RATE)
    centroid = float((spec * freqs).sum() / (spec.sum() + 1e-9))
    attack = int(np.argmax(np.abs(x) >= 0.5 * np.abs(x).max())) / RATE * 1000
    return {"dur": len(x) / RATE, "raw_peak_db": 20 * np.log10(raw_peak + 1e-9), "centroid": centroid, "attack_ms": attack}


def sheet(rows, path):
    """A strip per take: waveform on top, a log-frequency spectrogram below, the name and numbers on the left."""
    W, H, L = 900, 70, 260
    img = Image.new("RGB", (W + L, H * 2 * len(rows)), (16, 16, 20))
    d = ImageDraw.Draw(img)
    for r, (name, x, st) in enumerate(rows):
        y0 = r * H * 2
        d.text((6, y0 + 6), name, fill=(235, 235, 235))
        d.text((6, y0 + 24), f"{st['dur']:.2f}s  raw {st['raw_peak_db']:.0f}dB", fill=(170, 170, 170))
        d.text((6, y0 + 42), f"centroid {st['centroid'] / 1000:.1f}k  atk {st['attack_ms']:.0f}ms", fill=(170, 170, 170))
        scale = W / 2.0                                                     # 2 s across the strip
        cols = int(min(W, len(x) / RATE * scale))
        for c in range(cols):
            a, b = int(c / scale * RATE), int((c + 1) / scale * RATE)
            seg = x[a:b]
            if len(seg) == 0:
                continue
            m = float(np.abs(seg).max())
            d.line([(L + c, y0 + H / 2 - m * H / 2), (L + c, y0 + H / 2 + m * H / 2)], fill=(120, 200, 255))
        n = 1024
        hop = max(1, int(RATE / scale))
        for c in range(cols):
            a = c * hop
            seg = x[a:a + n]
            if len(seg) < n:
                seg = np.pad(seg, (0, n - len(seg)))
            mag = 20 * np.log10(np.abs(np.fft.rfft(seg * np.hanning(n))) + 1e-6)
            for yy in range(H):
                f = 40 * (18000 / 40) ** (yy / (H - 1))                       # 40 Hz .. 18 kHz, log
                v = mag[min(len(mag) - 1, int(f / RATE * n))]
                t = np.clip((v + 20) / 60, 0, 1)
                img.putpixel((L + c, y0 + 2 * H - 1 - yy), (int(255 * t), int(180 * t * t), int(60 + 120 * (1 - t) * t)))
    img.save(path)


def main():
    dropped = set((HERE / "dropped.txt").read_text().split()) if (HERE / "dropped.txt").exists() else set()
    takes = [p for p in sorted(RAW.glob("*.wav")) if p.stem not in dropped]
    only = set(sys.argv[1:])
    if not only:
        # the game folder holds exactly the kept takes: anything else (a dropped take, an old name) goes, with its .meta
        keep = {p.name for p in takes}
        for old in [*GAME.rglob("*.wav"), *MENU.rglob("*.wav")]:
            if old.parent.name in SYNTH_FOLDERS or key_of(old.stem) in SYNTH_KEYS:
                continue
            if old.name not in keep:
                old.unlink()
                meta = old.with_name(old.name + ".meta")
                if meta.exists():
                    meta.unlink()
                print("removed", old.name)
    rows, table = [], []
    for p in takes:
        k = key_of(p.stem)
        if only and k not in only and FOLDER.get(k) not in only:
            continue
        if k not in FOLDER:
            print("not in manifest:", p.name)
            continue
        if FOLDER[k] in SYNTH_FOLDERS or k in SYNTH_KEYS:
            continue
        x = read(p)
        raw_peak = float(np.abs(x).max())
        y = clean(x, k in LOOPS)
        if y is None or raw_peak < 10 ** (-60 / 20):
            print("EMPTY", p.name)
            continue
        write((MENU if FOLDER[k] == "UI" else GAME) / FOLDER[k] / p.name, y)
        st = stats(y, raw_peak)
        rows.append((p.stem, y, st))
        table.append((p.stem, st))
    SHEETS.mkdir(parents=True, exist_ok=True)
    for i in range(0, len(rows), 12):
        sheet(rows[i:i + 12], SHEETS / f"sheet_{i // 12:02d}.png")
    quiet = []
    for name, st in table:
        flag = "  QUIET" if st["raw_peak_db"] < QUIET_DB else ""
        if flag:
            quiet.append(name)
        print(f"{name:34s} {st['dur']:5.2f}s raw {st['raw_peak_db']:6.1f}dB  centroid {st['centroid']:6.0f}Hz  attack {st['attack_ms']:4.0f}ms{flag}")
    (RAW.parent / "quiet.txt").write_text("\n".join(quiet))
    print(len(table), "takes ->", GAME, "| sheets:", SHEETS)


if __name__ == "__main__":
    main()
