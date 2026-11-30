"""Keep track of which ElevenLabs takes exist for which clip.

The free plan starts about a dozen generations a minute, so runs go in bursts of single takes.
  python track.py updates R          node updates for run R (creative_update_flow_nodes)
  python track.py todo R [N]         node ids in run R still short of takes (at most N)
  python track.py add R node=gen ... record the takes a burst started
  python track.py status             takes per key against the manifest
  python track.py inputs K           sandbox input lists (20 per call) for every take not yet packed, batch K
"""
import json
import sys
from pathlib import Path

from manifest import ROWS
import plan

STATE = Path(__file__).with_name("gens.json")
BATCH = Path(__file__).with_name("batch.json")
RAW = Path(r"C:\Users\sande\AppData\Local\Temp\claude\8ec766b165f136a9\0f203d86-748e-4526-b9de-590c7c57ec78\scratchpad\raw\takes")
WANT = {r[0]: r[2] for r in ROWS}
SECONDS = {r[0]: r[3] for r in ROWS}
SLOT = 2.5          # seconds each take gets in a downloaded pack


def load():
    if STATE.exists():
        return json.loads(STATE.read_text())
    return {"gens": {"def_parry_kage": ["APgnsiY6LDtZZ24KYoyg", "6XmIo2PxeWvCj2DUkvIC", "jZD1g0WYBnOis8XRCAdq"]}}


def save(s):
    STATE.write_text(json.dumps(s, indent=1))


def run_rows(r):
    if str(r).startswith("R"):
        s = load()
        return s["retake"]["rows"]
    return plan.runs()[int(r)]["rows"]


def retake(s, stems, busy):
    """Drop the named takes (their key is downloaded again in full) and lay their keys on free nodes for a retake run."""
    from manifest import ROWS as _rows
    by_key = {r[0]: r for r in _rows}
    keys = []
    for stem in stems:
        k = stem[:-3] if len(stem) > 3 and stem[-3] == "_" and stem[-2:].isdigit() else stem
        ids = s["gens"].get(k, [])
        if WANT[k] > 1:
            i = int(stem[-2:]) - 1
            if i < len(ids):
                ids[i] = None
        else:
            s["gens"][k] = [None]
        if k not in keys:
            keys.append(k)
    for k in keys:
        s["gens"][k] = [g for g in s["gens"][k] if g]
        s["packed"] = [g for g in s.get("packed", []) if g not in s["gens"][k]]      # the whole key comes down again
        for f in RAW.glob(f"{k}*.wav"):
            if f.stem == k or (f.stem[:-3] == k and f.stem[-2:].isdigit()):
                f.unlink()
    free = [n for n in plan.NODES if n not in busy]
    rows = []
    for n, k in zip(free, keys):
        r = by_key[k]
        rows.append({"node": n, "key": k, "folder": r[1], "seconds": r[3]})
    s["retake"] = {"rows": rows, "updates": [{
        "node_id": x["node"], "label": x["key"], "prompt": by_key[x["key"]][4] + RETAKE_HINT.get(by_key[x["key"]][1], ""),
        "model_parameters": {"duration_seconds": x["seconds"], "prompt_influence": 0.6, "loop": False}} for x in rows]}
    return keys[len(free):]


RETAKE_HINT = {"Unarmed": ", hard hit", "Defence": ", hard hit", "Weapons": ", hard hit"}


def main(argv):
    s = load()
    cmd = argv[0]
    if cmd == "updates":
        print(json.dumps(s["retake"]["updates"] if argv[1].startswith("R") else plan.runs()[int(argv[1])]["updates"]))
    elif cmd == "retake":
        # python track.py retake busy=node,node stem stem ...   (stems from quiet.txt)
        busy = set(argv[1].split("=", 1)[1].split(",")) if argv[1].startswith("busy=") else set()
        stems = [a for a in argv[1:] if not a.startswith("busy=")]
        left = retake(s, stems, busy)
        save(s)
        print("retake rows", len(s["retake"]["rows"]), "| no node for:", left)
    elif cmd == "todo":
        limit = int(argv[2]) if len(argv) > 2 else 12
        short = [x for x in run_rows(argv[1]) if len(s["gens"].get(x["key"], [])) < WANT[x["key"]]]
        short.sort(key=lambda x: len(s["gens"].get(x["key"], [])))
        out = [x["node"] for x in short]
        print(json.dumps(out[:limit]), len(out))
    elif cmd == "add":
        by_node = {x["node"]: x["key"] for x in run_rows(argv[1])}
        for pair in argv[2:]:
            node, gen = pair.split("=")
            s["gens"].setdefault(by_node[node], []).append(gen)
        save(s)
        print("recorded", len(argv) - 2)
    elif cmd == "status":
        have = sum(min(len(v), WANT[k]) for k, v in s["gens"].items())
        print(f"{have}/{sum(WANT.values())} takes")
        for k, n in WANT.items():
            got = len(s["gens"].get(k, []))
            if got < n:
                print(" short", k, got, "/", n)
    elif cmd == "batch":
        # the next (up to) 20 takes not yet downloaded, short clips only unless "long" is passed (one per slot of SLOT seconds)
        long_ok = len(argv) > 1 and argv[1] == "long"
        packed = set(s.get("packed", []))
        items = []
        for k, ids in s["gens"].items():
            if (SECONDS[k] > SLOT - 0.4) != long_ok:
                continue
            for i, g in enumerate(ids[:WANT[k]]):
                if g in packed:
                    continue
                name = f"{k}_{i + 1:02d}.mp3" if WANT[k] > 1 else f"{k}.mp3"
                items.append({"generation_id": g, "filename": name})
        items = items[:1 if long_ok else 20]
        BATCH.write_text(json.dumps(items))
        print(json.dumps(items), len(items))
    elif cmd == "unpack":
        # split a downloaded pack (sorted filenames, SLOT seconds each, or the one long clip) into raw/<name>.wav
        import subprocess
        items = sorted(json.loads(BATCH.read_text()), key=lambda x: x["filename"])
        src = argv[1]
        RAW.mkdir(parents=True, exist_ok=True)
        for n, it in enumerate(items):
            out = RAW / it["filename"].replace(".mp3", ".wav")
            if len(items) == 1:
                cmdline = ["ffmpeg", "-y", "-loglevel", "error", "-i", src, "-ac", "1", "-ar", "44100", str(out)]
            else:
                cmdline = ["ffmpeg", "-y", "-loglevel", "error", "-ss", f"{n * SLOT:.3f}", "-t", f"{SLOT:.3f}", "-i", src,
                           "-ac", "1", "-ar", "44100", str(out)]
            subprocess.run(cmdline, check=True)
        s.setdefault("packed", []).extend(it["generation_id"] for it in items)
        save(s)
        print("unpacked", len(items), "->", RAW)


if __name__ == "__main__":
    main(sys.argv[1:])
