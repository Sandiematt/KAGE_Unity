"""Track the voice generation (jobs.json from cast.py) through a pool of ElevenLabs tts nodes.

  python vtrack.py next N           lay the next N ungenerated lines on the pool; print the creative_update_flow_nodes list
  python vtrack.py nodes            the node ids of the current lay-out (for creative_run_flow_nodes)
  python vtrack.py add node=gen ... record the takes a run started (from the current lay-out)
  python vtrack.py batch            the next 20 generated, not yet downloaded takes (sandbox inputs)
  python vtrack.py unpack PACK DURS split a downloaded pack (clips joined with 0.5 s gaps, durations from the sandbox) into raw/
  python vtrack.py status
"""
import json
import subprocess
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
STATE = HERE / "voice_gens.json"
RAW = Path(r"C:\Users\sande\AppData\Local\Temp\claude\8ec766b165f136a9\0f203d86-748e-4526-b9de-590c7c57ec78\scratchpad\voice\raw")
GAP = 0.5

POOL = [
    "G8N0ZspVmEjAVh3wZBGu",
]


def load():
    if STATE.exists():
        return json.loads(STATE.read_text())
    return {"gens": {}, "packed": [], "layout": {}, "pool": POOL}


def save(s):
    STATE.write_text(json.dumps(s, indent=1))


def jobs():
    return json.loads((HERE / "jobs.json").read_text(encoding="utf-8"))


def main(a):
    s = load()
    cmd = a[0]
    if cmd == "pool":
        s["pool"] = a[1:]
        save(s)
        print("pool", len(s["pool"]))
    elif cmd == "next":
        n = int(a[1])
        todo = [j for j in jobs() if j["id"] not in s["gens"]]
        lay, ups = {}, []
        for node, j in zip(s["pool"], todo[:n]):
            lay[node] = j["id"]
            ups.append({"node_id": node, "label": j["id"], "prompt": j["prompt"], "voice_id": j["voice"], "model_id": j["model"]})
        s["layout"] = lay
        save(s)
        print(json.dumps(ups, ensure_ascii=False))
        print("left after this:", len(todo) - len(lay))
    elif cmd == "nodes":
        print(json.dumps(list(s["layout"].keys())))
    elif cmd == "add":
        for p in a[1:]:
            node, gen = p.split("=")
            s["gens"][s["layout"][node]] = gen
        save(s)
        print("recorded", len(a) - 1, "| total", len(s["gens"]), "/", len(jobs()))
    elif cmd == "batch":
        items = [{"generation_id": g, "filename": cid + ".mp3"} for cid, g in s["gens"].items() if g not in s["packed"]][:20]
        (HERE / "vbatch.json").write_text(json.dumps(items))
        print(json.dumps(items), len(items))
    elif cmd == "unpack":
        items = sorted(json.loads((HERE / "vbatch.json").read_text()), key=lambda x: x["filename"])
        durs = json.loads(Path(a[2]).read_text()) if Path(a[2]).exists() else json.loads(a[2])
        RAW.mkdir(parents=True, exist_ok=True)
        t = 0.0
        for it in items:
            d = durs[it["filename"]]
            out = RAW / it["filename"].replace(".mp3", ".wav")
            subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-ss", f"{max(0.0, t - 0.1):.3f}", "-t", f"{d + 0.3:.3f}", "-i", a[1],
                            "-ac", "1", "-ar", "44100", str(out)], check=True)
            t += d + GAP
        s["packed"].extend(it["generation_id"] for it in items)
        save(s)
        print("unpacked", len(items))
    elif cmd == "status":
        print(len(s["gens"]), "/", len(jobs()), "generated;", len(s["packed"]), "downloaded")


if __name__ == "__main__":
    main(sys.argv[1:])
