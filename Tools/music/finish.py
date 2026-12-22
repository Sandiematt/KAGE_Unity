"""Cut each boss's 2-minute composition into the game's music sections (BossScore.cs, BossMusic.cs).

    python -P Tools/music/finish.py              # every boss in cuts.json
    python -P Tools/music/finish.py raikon       # one

For each boss in cuts.json: decode its take, find the beat grid (librosa, seeded with the composed tempo) and the downbeats, snap every cut
to the nearest downbeat, bake the loops (combat, intense, dialogue) with a one-beat equal-power seam so they wrap without a click or a gap,
level the boss so its battle theme sits at TARGET_RMS (a look-ahead limiter holds peaks under -1 dBFS), and write
  Assets/Kage/Resources/Audio/Music/<boss>/{intro,combat,intense,dialogue,defeat}.ogg   (Vorbis q7, what the game loads)
  Tools/music/out/<boss>_full_loop.ogg        the whole composition, levelled, end crossfaded into its start
  Tools/music/out/<boss>_fight_preview.ogg    a simulated fight with the game's transition rules (MusicDirector.Plan), to listen to
  Tools/music/out/<boss>_report.json          grid, cuts, loop seams, gain, limiter
"""
import json, os, subprocess, sys, tempfile

import numpy as np
import librosa
import soundfile as sf
from scipy.ndimage import minimum_filter1d, uniform_filter1d

ROOT = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.abspath(os.path.join(ROOT, "..", ".."))
GAME = os.path.join(REPO, "Assets", "Kage", "Resources", "Audio", "Music")
OUT = os.path.join(ROOT, "out")
TARGET_RMS = -19.0      # dBFS of the battle theme, both bosses alike
CEILING = -1.0          # dBFS, the limiter's ceiling
SR = 48000


def db(x):
    return 20 * np.log10(max(float(x), 1e-12))


def rms(x):
    return float(np.sqrt(np.mean(np.square(x)))) if x.size else 0.0


def grid(y, sr, bpm):
    """Beat times and the downbeats (every 4th beat, at the phase with the strongest low-end onsets)."""
    mono = y.mean(axis=0)
    _, beats = librosa.beat.beat_track(y=mono, sr=sr, start_bpm=bpm, units="time", tightness=400)
    beat = float(np.median(np.diff(beats)))
    low = librosa.onset.onset_strength(y=mono, sr=sr, fmax=200, hop_length=512)
    t = librosa.frames_to_time(np.arange(len(low)), sr=sr, hop_length=512)
    score = [np.mean(np.interp(beats[p::4], t, low)) for p in range(4)]
    phase = int(np.argmax(score))
    return beats, beats[phase::4], beat


def snap(t, downs, end, beat=None):
    """The downbeat nearest t; t itself at the clip's ends, and where the grid has no downbeat within half a bar (a rubato quiet passage)."""
    if t <= 0.05:
        return 0.0
    if t >= end - 0.05:
        return end
    d = float(downs[np.argmin(np.abs(downs - t))])
    if beat is not None and abs(d - t) > beat * 2:
        return float(t)
    return d


def fade_gain(u):
    return np.sin(np.clip(u, 0, 1) * np.pi / 2)


def spectrum(y, sr, t, w):
    a, b = int((t - w) * sr), int((t + w) * sr)
    seg = y[:, max(a, 0):b].mean(axis=0)
    return np.abs(np.fft.rfft(seg * np.hanning(len(seg)), n=8192))[:2000]


def seam_score(y, sr, a, b, w):
    """How alike the music is just after a and just after b (cosine of their spectra): the loop jumps from b back to a."""
    p, q = spectrum(y, sr, a + w / 2, w / 2), spectrum(y, sr, b + w / 2, w / 2)
    return float(np.dot(p, q) / (np.linalg.norm(p) * np.linalg.norm(q) + 1e-9))


def wrap_step(y, sr, a, b):
    """dB from the last quarter second of the loop (before b) to its first (after a): the step the wrap makes."""
    q = sr // 4
    return db(rms(y[:, int(a * sr):int(a * sr) + q])) - db(rms(y[:, int(b * sr) - q:int(b * sr)]))


def loop(y, sr, a, b, beat, downs):
    """y[a:b] as a seamless loop. Tries the downbeats within a bar inside each edge, keeps the most alike pair, and crossfades the last beat into
    the beat before a (what naturally leads into a), so the wrap from the end to the top is continuous."""
    bar = beat * 4
    # only inward: the loop never takes in the bar of a neighbouring section (a quieter build or the next section's start)
    cands_a = [d for d in downs if a - beat * 0.5 <= d <= a + bar * 1.01 and d - beat >= 0]
    cands_b = [d for d in downs if b - bar * 2.01 <= d <= b + beat * 0.5]
    best = None
    for ca in cands_a:
        for cb in cands_b:
            if cb - ca < bar * 6:
                continue
            # alike spectra across the wrap, and no bigger a jump in level into the top than the music makes at its own downbeats
            s = seam_score(y, sr, ca, cb, beat) - 0.03 * max(0.0, wrap_step(y, sr, ca, cb) - 6.0) + 0.002 * (cb - ca) / bar
            if best is None or s > best[0]:
                best = (s, ca, cb)
    _, a, b = best
    s = seam_score(y, sr, a, b, beat)
    ia, ib, w = int(a * sr), int(b * sr), int(beat * sr)
    out = y[:, ia:ib].copy()
    u = np.linspace(0, 1, w, endpoint=False)
    # the seam borrows a beat from outside the loop: the one before a (what leads into the top) or the one after b (what follows the end),
    # whichever sits at the loop's own level, so the wrap neither dips into a quieter build nor swells into the next section
    pre = abs(db(rms(y[:, ia - w:ia])) - db(rms(y[:, ia:ia + w])))
    post = abs(db(rms(y[:, ib:ib + w])) - db(rms(y[:, ib - w:ib]))) if ib + w <= y.shape[1] else 1e9
    if pre <= post:
        out[:, -w:] = y[:, ib - w:ib] * fade_gain(1 - u) + y[:, ia - w:ia] * fade_gain(u)       # the end turns into what precedes the top
        seam = "end<-pre"
    else:
        out[:, :w] = y[:, ib:ib + w] * fade_gain(1 - u) + y[:, ia:ia + w] * fade_gain(u)       # the top starts as what follows the end
        seam = "top<-post"
    return out, {"seam": seam, "start": round(a, 3), "end": round(b, 3), "bars": round((b - a) / bar, 2), "seam_similarity": round(s, 3),
                 "wrap_step_db": round(wrap_step(y, sr, a, b), 1)}


def join(y, sr, spans, beat):
    """Spans played one after another, each join an equal-power crossfade of a beat."""
    w = int(beat * sr)
    parts = [y[:, int(a * sr):int(b * sr)] for a, b in spans]
    out = parts[0]
    for p in parts[1:]:
        u = np.linspace(0, 1, w, endpoint=False)
        mixed = out[:, -w:] * fade_gain(1 - u) + p[:, :w] * fade_gain(u)
        out = np.concatenate([out[:, :-w], mixed, p[:, w:]], axis=1)
    return out


def loop_whole(x, sr, beat):
    """A clip as a loop by crossfading its last beat into its first."""
    w = int(beat * sr)
    out = x[:, w:].copy()
    u = np.linspace(0, 1, w, endpoint=False)
    out[:, -w:] = x[:, -w:] * fade_gain(1 - u) + x[:, :w] * fade_gain(u)
    return out


def limit(y, sr, ceiling_db):
    """Look-ahead peak limiter: gain never above what keeps the peak under the ceiling, eased over 5 ms."""
    ceiling = 10 ** (ceiling_db / 20)
    peak = np.abs(y).max(axis=0)
    g = np.minimum(1.0, ceiling / np.maximum(peak, 1e-9))
    la = int(0.005 * sr)
    g = minimum_filter1d(g, size=2 * la + 1)
    g = uniform_filter1d(g, size=la)
    g = np.minimum(g, ceiling / np.maximum(peak, 1e-9))
    return y * g, float(db(g.min()))


def fades(x, sr, fin=0.0, fout=0.0):
    x = x.copy()
    if fin > 0:
        n = int(fin * sr)
        x[:, :n] *= fade_gain(np.linspace(0, 1, n))
    if fout > 0:
        n = int(fout * sr)
        x[:, -n:] *= fade_gain(np.linspace(1, 0, n))
    return x


def write_ogg(x, sr, path):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with tempfile.TemporaryDirectory() as tmp:
        wav = os.path.join(tmp, "x.wav")
        sf.write(wav, x.T, sr, subtype="PCM_24")
        subprocess.run(["ffmpeg", "-v", "error", "-y", "-i", wav, "-c:a", "libvorbis", "-q:a", "7", path], check=True)


def finish(boss, cfg):
    y, sr = librosa.load(os.path.join(ROOT, cfg["take"]), sr=SR, mono=False)
    end = y.shape[1] / sr
    beats, downs, beat = grid(y, sr, cfg["bpm"])
    bpm = 60 / beat

    g_db = TARGET_RMS - db(rms(y[:, int(cfg["combat"][0] * sr):int(cfg["combat"][1] * sr)]))
    y = y * 10 ** (g_db / 20)
    y, reduction = limit(y, sr, CEILING)

    report = {"bpm": round(bpm, 3), "beat": round(beat, 4), "first_downbeat": round(float(downs[0]), 3), "gain_db": round(g_db, 2),
              "limiter_max_reduction_db": round(reduction, 2), "sections": {}}
    clips = {}
    a, b = (snap(t, downs, end, beat) for t in cfg["intro"])
    clips["intro"] = fades(y[:, int(a * sr):int(b * sr)], sr, fout=beat)
    report["sections"]["intro"] = {"start": a, "end": b}
    for name in ("combat", "intense"):
        a, b = (snap(t, downs, end, beat) for t in cfg[name])
        clips[name], info = loop(y, sr, a, b, beat, downs)
        report["sections"][name] = info
    spans = [tuple(float(t) for t in s) for s in cfg["dialogue"]]          # quiet, rubato: cut where cuts.json says
    clips["dialogue"] = loop_whole(join(y, sr, spans, beat), sr, beat)
    report["sections"]["dialogue"] = {"spans": spans, "seconds": round(clips["dialogue"].shape[1] / sr, 2)}
    a, b = (snap(t, downs, end, beat) for t in cfg["defeat"])
    clips["defeat"] = fades(y[:, int(a * sr):int(b * sr)], sr, fin=0.05, fout=2.0)
    report["sections"]["defeat"] = {"start": a, "end": b}

    for name, x in clips.items():
        write_ogg(x, sr, os.path.join(GAME, boss, name + ".ogg"))
        report["sections"][name]["rms_db"] = round(db(rms(x)), 1)
        report["sections"][name]["seconds"] = round(x.shape[1] / sr, 2)
    write_ogg(loop_whole(y, sr, beat), sr, os.path.join(OUT, boss + "_full_loop.ogg"))
    render_preview(clips, sr, beat, os.path.join(OUT, boss + "_fight_preview.ogg"))
    with open(os.path.join(OUT, boss + "_report.json"), "w") as f:
        json.dump(report, f, indent=2)
    print(boss, json.dumps(report, indent=1))


def render_preview(clips, sr, beat, path):
    """A simulated fight with MusicDirector.Plan's timings: intro 12 s, FIGHT (bar), battle 30 s, a phase dialogue (beat) 16 s, the battle
    rebuilding where it paused, the next phase (bar crossfade) 30 s, the boss falls (lament at once)."""
    bar = beat * 4
    events = [  # (section asked, seconds it is held before the next change is asked for), and that change's plan
        ("intro", 12.0, None),
        ("combat", 30.0, ("bar", 1.5, 1.0)),
        ("dialogue", 16.0, ("beat", 2.2, 1.6)),
        ("combat", 14.0, ("beat", 1.8, 3.0)),
        ("intense", 30.0, ("bar", min(max(bar, 1.2), 2.6), min(max(bar, 1.2), 2.6))),
        ("defeat", None, ("now", 1.2, 0.25)),
    ]
    loops = {"combat", "intense", "dialogue"}
    # build a list of (clip, playhead_start, out_start, out_end, fade_in_at, fade_in_len, fade_out_at, fade_out_len)
    spans, heads = [], {k: 0 for k in clips}
    t, cur, cur_from, cur_fin = 0.0, None, 0.0, 2.0
    for name, hold, plan in events:
        if cur is None:
            cur, cur_from, cur_fin, cur_fin_at = name, 0.0, 2.0, 0.0
            t = hold
            continue
        q, fo, fi = plan
        step = {"bar": bar, "beat": beat, "now": 0.0}[q]
        played = heads[cur] / sr + (t - cur_from)
        wait = 0.0 if step == 0 else float(np.ceil(played / step - 1e-4) * step - played)
        if step and wait < 0.06:
            wait += step
        sw = t + wait
        spans.append((cur, heads[cur], cur_from, sw + fo, cur_fin_at, cur_fin, sw, fo))
        heads[cur] += int((sw + fo - cur_from) * sr)          # a loop that pauses resumes about where its fade ended
        cur, cur_from, cur_fin, cur_fin_at = name, sw, fi, sw
        t = sw + (hold or 0.0)
    spans.append((cur, heads[cur], cur_from, cur_from + clips[cur].shape[1] / sr, cur_fin_at, cur_fin, 1e9, 0.0))
    total = int(max(s[3] for s in spans) * sr) + sr
    out = np.zeros((2, total))
    for name, head, a, b, fia, fil, foa, fol in spans:
        c = clips[name]
        ia, ib = int(a * sr), int(b * sr)
        n = ib - ia
        idx = head + np.arange(n)
        if name in loops:
            seg = c[:, idx % c.shape[1]]
        else:
            seg = np.where(idx < c.shape[1], c[:, np.minimum(idx, c.shape[1] - 1)], 0.0)
        tt = a + np.arange(n) / sr
        g = fade_gain((tt - fia) / max(fil, 1e-3)) * fade_gain(1 - (tt - foa) / max(fol, 1e-3))
        out[:, ia:ib] += seg * g
    out, _ = limit(out, sr, CEILING)
    write_ogg(out, sr, path)


if __name__ == "__main__":
    with open(os.path.join(ROOT, "cuts.json")) as f:
        cuts = {k: v for k, v in json.load(f).items() if not k.startswith("_")}
    for boss in sys.argv[1:] or list(cuts):
        finish(boss, cuts[boss])
