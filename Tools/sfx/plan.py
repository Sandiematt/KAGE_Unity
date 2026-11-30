"""Split the manifest into runs of up to 20 ElevenLabs flow nodes that share a variant count.

python plan.py            -> writes plan.json and prints each run's node updates
python plan.py 3          -> prints only run 3's update list (JSON for creative_update_flow_nodes)
"""
import json
import sys
from pathlib import Path

from manifest import ROWS, LOOPS

NODES = [
    "8kiEbbo2RgevVC6jDRNt", "8M3qhEHjgFr8l3xBfV35", "h0mFLw5je5Nyzogjig7C", "38ccy0tilmBPz4oOGFsh",
    "eYkfzVVeteHCLI4ejObI", "uLbGCQDxk903jbBw9UMM", "xqjEpI5EgWZ2cCabNkPq", "uN5V9iVrGh4ugQ49cQOJ",
    "ZHumVUFqoTDr8krLLODm", "TJVt2ogxyq8GeIf7ceHu", "CkoJaRYLnlZzlZMyrUGW", "KAvBs7B65Xp3ghzkQFV5",
    "GagHoyrLJ4JM4c9WqK6M", "4KTd0B7tf4g4q4pCBV2F", "kuW3NW3whmGgXI6zHhmi", "6flGmLhlqxdjmXnu0Nua",
    "qdbGpBbvaeaLRxdussxw", "v7r9UZGD7GWVqDA47TiJ", "LvVQcD4TePx9OhOg725O", "uGPC1l0GtddxGPaKUkuA",
]
DONE = {"def_parry_kage"}   # the pilot run


def influence(prompt):
    return 0.5


def runs():
    out = []
    for n in (3, 2, 1):
        rows = [r for r in ROWS if r[2] == n and r[0] not in DONE]
        for i in range(0, len(rows), len(NODES)):
            chunk = rows[i:i + len(NODES)]
            out.append({
                "variants": n,
                "rows": [{"node": NODES[j], "key": r[0], "folder": r[1], "seconds": r[3]} for j, r in enumerate(chunk)],
                "updates": [{
                    "node_id": NODES[j], "label": r[0], "prompt": r[4],
                    "model_parameters": {"duration_seconds": r[3], "prompt_influence": influence(r[4]), "loop": r[0] in LOOPS},
                } for j, r in enumerate(chunk)],
            })
    return out


if __name__ == "__main__":
    all_runs = runs()
    Path(__file__).with_name("plan.json").write_text(json.dumps(all_runs, indent=1))
    if len(sys.argv) > 1:
        print(json.dumps(all_runs[int(sys.argv[1])]["updates"]))
    else:
        for i, r in enumerate(all_runs):
            print(i, r["variants"], len(r["rows"]), sum(x["seconds"] for x in r["rows"]) * r["variants"])
