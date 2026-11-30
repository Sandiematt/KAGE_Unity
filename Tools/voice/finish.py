"""Finish the downloaded voice takes (raw/<clip id>.wav, from vtrack.py unpack) into the game's clips.

  python finish.py            every clip -> Assets/Kage/Resources/Audio/Voice/<speaker>/<clip id>.ogg
  python finish.py raikon     only that speaker's clips
  python finish.py --report   loudness / length / pitch of what is already written

Each speaker's after-effect (cast.py CAST fx, plus Raikon's own voice treatment):
  raikon     pitched down ~2.4 semitones with the formants (a bigger chest), a low-shelf lift and a slow, tight room: the villain
  radio      the Survivor through his army set: 300-3400 Hz band, a little bit-crush, compressed hard, a bed of static
  whisper    the Hollow: a touch lower, with a long ghostly echo
  recording  Takashi's recorder: a clean, narrow tape with a slow wow and light hiss
  broken     the cracked recorder (broken_recording): worn tape that warbles and flickers, bit-crushed, under heavy hiss
Every clip: silence trimmed off both ends (a 40 ms lead kept), loudness-matched to -16 LUFS (true peak -1.5 dB), mono 44.1 kHz Vorbis.
"""
import json
import subprocess
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
ROOT = HERE.parent.parent
OUT = ROOT / "Assets" / "Kage" / "Resources" / "Audio" / "Voice"
sys.path.insert(0, str(HERE))
from vtrack import RAW  # noqa: E402

TRIM = ("silenceremove=start_periods=1:start_threshold=-48dB:start_silence=0.04,"
        "areverse,silenceremove=start_periods=1:start_threshold=-48dB:start_silence=0.08,areverse")
LOUD = "loudnorm=I=-16:TP=-1.5:LRA=11"

FX = {
    # deep, heavy, a monster of a man: pitch down with the formants, lift the chest, a short dark room behind him
    "raikon": "rubberband=pitch=0.87:tempo=1,bass=g=4:f=110:w=0.8,equalizer=f=3200:t=q:w=1.2:g=-2,"
              "acompressor=threshold=-20dB:ratio=3:attack=8:release=120,aecho=0.85:0.5:38|71:0.16|0.09",
    "radio": "highpass=f=300,lowpass=f=3400,acrusher=bits=11:mode=log:mix=0.35:aa=1,"
             "acompressor=threshold=-24dB:ratio=6:attack=3:release=80,volume=2",
    "whisper": "rubberband=pitch=0.94:tempo=1,aecho=0.8:0.7:110|230:0.32|0.18,highpass=f=120",
    # Takashi's gold-cased military recorder: a clean tape, a little narrow, a slow wow, compressed like a broadcast
    "recording": "highpass=f=200,lowpass=f=5000,vibrato=f=0.5:d=0.03,acrusher=bits=12:mode=log:mix=0.15:aa=1,"
                 "acompressor=threshold=-22dB:ratio=4:attack=5:release=100",
    # the cracked recorder looping a dying message: worn tape that warbles and flickers, crushed and narrow, under heavy hiss
    "broken": "highpass=f=260,lowpass=f=4200,vibrato=f=0.7:d=0.09,vibrato=f=6.5:d=0.02,tremolo=f=2.3:d=0.35,"
              "acrusher=bits=9:mode=log:mix=0.45:aa=1,acompressor=threshold=-24dB:ratio=5:attack=4:release=90,volume=2",
}
# a noise bed under the voice (linear amplitude before loudness matching, and its band): the radio's static, the tapes' hiss
NOISE = {"radio": (0.012, 400, 3000), "recording": (0.006, 800, 6000), "broken": (0.02, 600, 5000)}


def chain(job):
    fx = {"raikon": "raikon", "broken_recording": "broken"}.get(job["speaker"], job.get("fx"))
    return FX.get(fx), NOISE.get(fx)


def finish(job):
    src = RAW / (job["id"] + ".wav")
    if not src.exists():
        return "missing"
    dst = OUT / job["speaker"] / (job["id"] + ".ogg")
    dst.parent.mkdir(parents=True, exist_ok=True)
    fx, noise = chain(job)
    body = ",".join(f for f in (TRIM, fx) if f)
    if noise:
        amp, lo, hi = noise
        graph = (f"[0:a]{body}[v];anoisesrc=color=pink:amplitude={amp}:seed=7,highpass=f={lo},lowpass=f={hi}[n];"
                 f"[v][n]amix=inputs=2:duration=first:normalize=0,{LOUD},aresample=44100[o]")
        args = ["-filter_complex", graph, "-map", "[o]"]
    else:
        args = ["-af", f"{body},{LOUD},aresample=44100"]
    subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-i", str(src), *args, "-ac", "1", "-ar", "44100",
                    "-c:a", "libvorbis", "-q:a", "5", str(dst)], check=True)
    return "ok"


def report(jobs):
    import re
    for j in jobs:
        p = OUT / j["speaker"] / (j["id"] + ".ogg")
        if not p.exists():
            print(f"{j['id']:28s} MISSING")
            continue
        r = subprocess.run(["ffmpeg", "-hide_banner", "-i", str(p), "-af", "ebur128=peak=true", "-f", "null", "-"],
                           capture_output=True, text=True).stderr
        i = re.findall(r"I:\s+(-?[\d.]+) LUFS", r)
        pk = re.findall(r"Peak:\s+(-?[\d.]+) dBFS", r)
        d = subprocess.run(["ffprobe", "-v", "error", "-show_entries", "format=duration", "-of", "csv=p=0", str(p)],
                           capture_output=True, text=True).stdout.strip()
        print(f"{j['id']:28s} {float(d):6.2f}s  {i[-1] if i else '?':>6s} LUFS  peak {pk[-1] if pk else '?'}")


if __name__ == "__main__":
    jobs = json.loads((HERE / "jobs.json").read_text(encoding="utf-8"))
    a = sys.argv[1:]
    if a and a[0] == "--report":
        report([j for j in jobs if len(a) < 2 or j["speaker"] == a[1]])
        sys.exit()
    if a:
        jobs = [j for j in jobs if j["speaker"] in a]
    from concurrent.futures import ThreadPoolExecutor
    with ThreadPoolExecutor(8) as ex:
        res = list(ex.map(finish, jobs))
    print({r: res.count(r) for r in set(res)}, "->", OUT)
