"""KAGE voice cast: which ElevenLabs voice speaks each story speaker, on which model, with which after-effect.

python cast.py            -> every spoken line (story scenes + fight lines) with its clip id, and the cost per speaker
python cast.py jobs       -> writes jobs.json: one entry per line to generate (speaker, voice, model, text, clip id, fx)

Clip ids match Kage.Rules.VoiceLine.Key: "<speaker>_<FNV-1a 32 of the UTF-8 text, 8 hex>". Clips go to
Assets/Kage/Resources/Audio/Voice/<speaker>/<id>.wav.
"""
import json
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
SCRIPT = HERE.parent.parent / "Assets" / "Kage" / "Resources" / "Story" / "story_script.json"

# speaker id -> (voice name, ElevenLabs voice id, model, fx). Voices are ElevenLabs library/premade voices (creative_list_voices).
# Models: eleven_v4 is the expressive one (1 credit a character), eleven_flash_v2_5 half that.
CAST = {
    # the villain: deep, gravelly, built for warlords; the expressive model so the rage and the menace land
    "raikon":            ("Obsidian", "QjEdRoRdZC2i3ncmFpNy", "eleven_v4", None),
    # the hero: a young swordsman with an edge
    "kage":              ("Jett - Gritty, Spunky Young Hero", "6IwYbsNENZgAB1dtBZDp", "eleven_v4", None),
    # the weathered old soldier, in person and through his army radio set
    "survivor":          ("B. Hardscrabble Oxley", "zQzvQBubVkDWYuqJYMFn", "eleven_v4", None),
    "survivor_radio":    ("B. Hardscrabble Oxley", "zQzvQBubVkDWYuqJYMFn", "eleven_v4", "radio"),
    # Raikon's four disciples
    "kuroe":             ("Jessica Anne Bogart (wickedly eloquent, calculating)", "flHkNRp1BlvT73UL6gyz", "eleven_v4", None),
    "garan":             ("Harry - Fierce Warrior", "SOYHLrjzK2X1ezoPC6cr", "eleven_v4", None),
    "hisame":            ("Serafina - Flirty Sensual Temptress", "4tRn1lSkEn13EVTuqb0g", "eleven_v4", None),
    "shiden":            ("Jerry B. - Military Commander", "TxWZERZ5Hc6h9dGxVmXa", "eleven_v4", None),
    # the dead and the machines
    "hollow":            ("Declan Graves - Haunted Rasps", "1BfrkuYXmEwp8AWqSLWk", "eleven_v4", "whisper"),
    "broken_recording":  ("Oxley Evil Character", "2gPFXx8pN3Avh27Dw5Ma", "eleven_v4", "recording"),
    "takashi_recording": ("W. Clint Oxley", "fbIG6gEosVIM95R5qOna", "eleven_v4", "recording"),
    # the road's people
    "npc_peddler":       ("Callum - Husky Trickster", "N2lVS1w4EtoT3dr4eOWO", "eleven_v4", None),
    "npc_watcher":       ("Cat - Droll and Dry", "54Cze5LrTSyLgbO6Fhlc", "eleven_v4", None),
    "npc_porter":        ("Rick - Raspy Narrator", "wcATjh8zBDfepqUbl99V", "eleven_v4", None),
    "npc_deserter":      ("Lukas - Excited youthful young man", "wSqOdjeNqDrHcoK0zorF", "eleven_v4", None),
    "npc_clerk":         ("Vivian", "luVEyhT3CocLZaLBps8v", "eleven_v4", None),
    "npc_scavenger":     ("Ezekiel Wren - The Voice Beneath the Floorboards", "2tTjAGX0n5ajDmazDcWk", "eleven_v4", None),
    "npc_archivist":     ("Jessie - Vintage Narrator", "KgUSWQPFmuiZ5ycRbnty", "eleven_v4", None),
}

# How each speaker is directed: eleven_v4 reads inline audio tags. One tag leads every line of the speaker.
DIRECTION = {
    "raikon": "[menacing, deep and slow]",
    "kuroe": "[cold, precise]",
    "garan": "[booming, boastful]",
    "hisame": "[teasing, sly]",
    "shiden": "[stern, measured]",
    "hollow": "[whispering]",
    "survivor_radio": "[quietly, over a radio]",
    "npc_scavenger": "[whispering]",
    "npc_deserter": "[nervous]",
    "broken_recording": "[weak, fading, desperate]",
    "takashi_recording": "[urgent, commanding, shouting over alarms]",
}

# Words whose sound the model guesses wrong.
SAY = {"Raikon": "Rye-kon", "Kage": "Kah-geh", "Yomi": "Yoh-mee", "Kagetsu": "Kah-geh-tsoo"}


def key(speaker, text):
    h = 2166136261
    for b in (text or "").encode("utf-8"):
        h ^= b
        h = (h * 16777619) & 0xFFFFFFFF
    return f"{speaker or 'line'}_{h:08x}"


def lines():
    d = json.loads(SCRIPT.read_text(encoding="utf-8"))
    out = []

    def walk(o, scene):
        if isinstance(o, dict):
            # a spoken line, or a recording found as a clue (a document step with a speaker: the machine that plays it)
            if o.get("kind") in ("line", "document") and o.get("speaker") and o.get("text"):
                out.append({"scene": scene, "speaker": o["speaker"], "text": o["text"]})
            for v in o.values():
                walk(v, scene)
        elif isinstance(o, list):
            for v in o:
                walk(v, scene)

    for s in d["scenes"]:
        walk(s.get("steps", []), s["id"])
    for fl in d["fightLines"]:
        out.append({"scene": "fight:" + fl.get("trigger", ""), "speaker": fl["speaker"], "text": fl["text"], "clip": fl.get("voice")})
    seen, unique = set(), []
    for x in out:
        x["id"] = x.get("clip") or key(x["speaker"], x["text"])
        if (x["speaker"], x["id"]) in seen:
            continue                                  # the same words said twice share one clip
        seen.add((x["speaker"], x["id"]))
        unique.append(x)
    return unique


def spoken(speaker, text):
    """The text the model reads: the speaker's direction tag, names spelled the way they sound."""
    t = text
    for fx in ("—crackle—", "—click—"):                      # written sound effects: the radio filter makes them, the voice mustn't say them
        t = t.replace(fx, " ").strip()
    for word, sound in sorted(SAY.items(), key=lambda kv: -len(kv[0])):      # "Kagetsu" before "Kage"
        t = t.replace(word, sound)
    tag = DIRECTION.get(speaker)
    return f"{tag} {t}" if tag else t


if __name__ == "__main__":
    ls = lines()
    missing = sorted({x["speaker"] for x in ls if x["speaker"] not in CAST})
    cost = {}
    for x in ls:
        voice, vid, model, fx = CAST.get(x["speaker"], ("?", "?", "eleven_v4", None))
        rate = 0.5 if "flash" in model or "turbo" in model else 1.0
        cost[x["speaker"]] = cost.get(x["speaker"], 0) + len(spoken(x["speaker"], x["text"])) * rate
    if len(sys.argv) > 1 and sys.argv[1] == "jobs":
        jobs = [{**x, "voice": CAST[x["speaker"]][1], "model": CAST[x["speaker"]][2], "fx": CAST[x["speaker"]][3],
                 "prompt": spoken(x["speaker"], x["text"])} for x in ls if x["speaker"] in CAST]
        (HERE / "jobs.json").write_text(json.dumps(jobs, indent=1, ensure_ascii=False), encoding="utf-8")
        print("jobs", len(jobs))
    for sp, c in sorted(cost.items(), key=lambda kv: -kv[1]):
        n = sum(1 for x in ls if x["speaker"] == sp)
        print(f"{sp:18s} {n:4d} lines  ~{c:7.0f} credits  {CAST.get(sp, ('NOT CAST',))[0]}")
    print(f"total {len(ls)} lines ~{sum(cost.values()):.0f} credits | not cast: {missing}")
