"""Thin exported combat sets without Blender. Requires Pillow and numpy.

Dry run by default. Close Unity, then run optimize_sheets.py --apply --backup PATH
(PATH must not exist, outside Assets). Run SpriteSheetImport.BuildRoster afterwards.
The legacy Kage prototype uses a different, unsliced manifest and is ignored.
"""
import argparse
import json
import math
import shutil
import tempfile
import time
from concurrent.futures import ProcessPoolExecutor
from pathlib import Path

import numpy as np
from PIL import Image

import layers

ROOT = Path(__file__).resolve().parents[2] / "Assets/Kage/Art/Sprites"
SLOW = {"Idle", "Walk", "Run", "Block", "Stun", "HitRecoil", "Death", "Kneel",
        "GetUp", "Launched", "Crouch", "IronGuard", "KnockOutLoser", "Impaled",
        "akari.requiem.judgment"}      # five seconds long: at 34 drawings a second it is larger than a sheet may be


LANDS = .648                            # KageFall.Lands: where in Death his back touches the deck


def select(c):
    """Preserve the original slot clock (including splices, travel and nonuniform starts).
    Sample at regular intervals (>=30 fps minimum), sliding samples onto strikes and their live follow-through.
    Prefer changes of pose over near-identical neighbours within each interval.
    """
    slots = c["drawings"]
    n, frames = len(slots), c["frameCount"]
    starts = c.get("starts")
    # Explicit paces in render.py are sampled in elapsed fight time at 45 Hz.
    seconds = n / 45 if starts else frames / c["fps"]
    rate = 30 if c["id"].split("@")[0] in SLOW else 34
    # Add 1 for non-looping clips so transition count (samples - 1) meets the >=30 fps minimum.
    target = min(n, max(2, math.ceil(seconds * rate) + (0 if c["loop"] else 1)))
    keep = {0}
    if not c["loop"]:
        keep.add(n - 1)
    def slot(k):
        return n if k >= frames else starts[k] if starts else k * n // frames

    # The two exposures of a strike keep every drawing: the weapon goes furthest there, and with one fewer it is
    # seen a frame behind its hit (WeaponAlignmentTests, up to a metre).
    for strike in c.get("strikes", []):
        for k in (strike, strike + 1):
            if 0 <= k < frames:
                keep.update(range(slot(k), slot(k + 1)))
    # The launch ends on the pose the landing goes on from (KageFall.Lands).
    if c["id"].split("@")[0] == "Death":
        e = LANDS * (frames - .01)
        k = int(e)
        keep.add(slot(k) + int((e - k) * (slot(k + 1) - slot(k))))
    images = c["images"]

    def motion(i):
        a, b = images[slots[i-1]], images[slots[i]]
        return sum(abs(u-v) for key in ("contact", "pivot", "hands", "feet", "Blade_Tip")
                   for u, v in zip(a.get(key, []), b.get(key, [])))

    for k in range(target):
        lo, hi = round(k*n/target), round((k+1)*n/target)
        if any(i in keep for i in range(lo, hi)):
            continue
        # A small timing penalty keeps smooth motion evenly spaced.
        keep.add(max(range(lo, hi), key=lambda i: min(motion(i), .2) - .04*abs(i-(lo+hi-1)/2)))
    # Held poses fill several slots with one picture, so samples on them change nothing.
    # Count visible changes and add the drawings the source still has until the rate is met.
    need = math.ceil(seconds * rate - 1e-6)
    shown = nearest(slots, keep)
    while changes(shown, c["loop"]) < need:
        now = changes(shown, c["loop"])
        gain, _, best = max(((changes(nearest(slots, keep | {i}), c["loop"]) - now, min(abs(i-k) for k in keep), -i)
                             for i in range(n) if slots[i] != shown[i]), default=(0, 0, 0))
        if gain <= 0:
            break   # the source has no more drawings
        keep.add(-best)
        shown = nearest(slots, keep)
    used = sorted(set(shown))
    index = {old: new for new, old in enumerate(used)}
    c["drawings"] = [index[v] for v in shown]
    return used


def nearest(slots, keep):
    """What each slot shows when only the kept ones are drawn: the nearest, the earlier of two."""
    keys, at, shown = sorted(keep), 0, []
    for i in range(len(slots)):
        while at + 1 < len(keys) and abs(keys[at+1]-i) < abs(keys[at]-i):
            at += 1
        shown.append(slots[keys[at]])
    return shown


def changes(shown, loop):
    return sum(a != b for a, b in zip(shown, shown[1:])) + (loop and shown[0] != shown[-1])


def pack(sizes):
    # All origins must be even: depth is indexed from the bottom left at half scale.
    order = sorted(range(len(sizes)), key=lambda i: sizes[i][::-1], reverse=True)
    best = None
    for limit in range(4096, max(w for w, h in sizes) + 3, -16):
        spots = [None] * len(sizes)
        x = y = 2
        wide = row = 0
        for i in order:
            w, h = sizes[i]
            if x+w+2 > limit:
                x, y, row = 2, y+row+4, 0
            spots[i] = (x, y, w, h)
            x += w+4
            wide, row = max(wide, x-2), max(row, h)
        width, height = ((v+7)//8*8 for v in (wide, y+row+2))
        if height <= 4096 and (best is None or width*height < best[0]):
            best = width*height, (width, height), spots
    if not best:
        raise ValueError("Cannot fit clip inside 4096")
    return best[1:]


def crop(sheet, rect):
    x, y, w, h = rect
    if min(x, y) < 0 or x+w > sheet.width or y+h > sheet.height:
        raise ValueError(f"Out of bounds {rect} on {sheet.size}")
    return sheet.crop((x, sheet.height-y-h, x+w, sheet.height-y))


def convert(job):
    src, dest, old, new, size, depth = job
    with Image.open(src) as sheet:
        page = Image.new("L" if depth else "RGBA", size)
        for rect, (x, y, w, h) in zip(old, new):
            if depth:
                tile = crop(sheet, [v//2 for v in rect])
                # layers.depth_page: nearest nonzero surface, never average across limbs.
                values = np.asarray(tile.convert("L"), dtype=np.uint16)
                values[values == 0] = 256
                tile = Image.fromarray((values.reshape(h, 2, w, 2).min((1, 3)) % 256).astype("uint8"))
            else:
                tile = crop(sheet, rect).convert("RGBA").resize((w, h), Image.Resampling.BOX)
            page.paste(tile, (x, page.height-y-h))
        dest.parent.mkdir(exist_ok=True, parents=True)
        page.save(dest, compress_level=6)


def prepare(path, out, apply):
    m = json.loads(path.read_bytes())
    if not m["clips"] or "id" not in m["clips"][0]:
        print("Skipping legacy manifest", path)
        return []
    folder = path.parent
    pose = folder / path.name.replace("_anims.json", "_pose.bytes")
    poses = layers.read_poses(pose)
    jobs = []
    before = after = 0
    for c in m["clips"]:
        if c.get("halfScale"):
            continue
        key = c["id"]
        if c["cellHeight"] % 2 or c["cellWidth"] % 2:
            raise ValueError(f"Odd cell in {path} {key}")
        slots = c["drawings"]
        if (not slots or len(slots) != len(c["travel"]) or
                min(slots) < 0 or max(slots) >= len(c["images"])):
            raise ValueError(f"{path}: inconsistent drawings for {key}")
        starts = c.get("starts")
        if starts and (len(starts) != c["frameCount"]+1 or starts[0] or starts[-1] != len(slots)
                       or any(b <= a for a, b in zip(starts, starts[1:]))):
            raise ValueError(f"{path}: invalid exposure starts for {key}")
        retained = select(c)
        before += len(c["images"])
        after += len(retained)
        if key in poses:
            if len(poses[key]) != len(c["images"]):
                raise ValueError(f"{path}: pose count mismatch for {key}")
            poses[key] = [poses[key][i] for i in retained]
        c["images"] = [c["images"][i] for i in retained]
        old = [im["rect"] for im in c["images"]]
        if any(v % 4 for rect in old for v in rect):
            raise ValueError(f"{path}: {key} needs four-pixel aligned source rects")
        size, rects = pack([(w//2, h//2) for x, y, w, h in old])
        for im, rect in zip(c["images"], rects):
            im["rect"] = rect
        c["cellWidth"] //= 2
        c["cellHeight"] //= 2
        c["halfScale"] = True
        colour = folder / c["fileName"]
        depth = folder / "Depth" / (key + ".png")
        if colour.parent != folder or depth.parent != folder / "Depth":
            raise ValueError(f"{path}: invalid sheet path for {key}")
        if not colour.is_file() or (any(im.get("headAnchor") for im in c["images"]) and
                                    (key not in poses or not depth.is_file())):
            raise ValueError(f"{path}: incomplete export {key}")
        jobs.append((colour, out / colour.name, old, rects, size, False))
        if depth.is_file():
            jobs.append((depth, out / "Depth" / depth.name, old,
                         [[v//2 for v in rect] for rect in rects], tuple(v//2 for v in size), True))
    if jobs:
        print(f"{folder.name}: {before} -> {after} images", flush=True)
        if apply:
            out.mkdir(parents=True, exist_ok=True)
            (out / path.name).write_text(json.dumps(m, separators=(",", ":")), encoding="utf8")
            if poses:
                layers.write_poses(out / pose.name, poses)
    return jobs


def publish(src, dest):
    """Git maps a changed sheet while it reads it, and Windows refuses to replace it. Stopping there would leave half the tree converted."""
    for wait in (.1, .5, 1, 2, 4, 8, 15, 30, 60, None):
        try:
            return src.replace(dest)
        except PermissionError:
            if wait is None:
                raise
            time.sleep(wait)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--root", type=Path, default=ROOT)
    mode = parser.add_mutually_exclusive_group()
    mode.add_argument("--apply", action="store_true")
    mode.add_argument("--dry-run", action="store_true")
    parser.add_argument("--backup", type=Path, nargs="?", const=ROOT.parents[3] / "SpriteBackup",
                        help="Copy the original tree before applying (default: SpriteBackup in project root)")
    parser.add_argument("--workers", default=4, type=int)
    args = parser.parse_args()
    root = args.root.resolve(strict=True)
    if args.apply and args.backup:
        backup = args.backup.resolve()
        if backup.is_relative_to(root) or backup.is_relative_to(ROOT.parents[2]):
            parser.error("Backup must be outside Assets and source tree")
        shutil.copytree(root, backup)
    # Stage all output first. A failed conversion never publishes mismatched sheets/poses.
    with tempfile.TemporaryDirectory(dir=root.parents[3] if root == ROOT else root.parent) as temp:
        staging = Path(temp)
        jobs = []
        for path in sorted(root.rglob("*_anims.json")):
            out = staging / path.parent.relative_to(root)
            jobs.extend(prepare(path, out, args.apply))
        print("Converting" if args.apply else "Dry run:", len(jobs), "sheets", flush=True)
        if args.apply and jobs:
            with ProcessPoolExecutor(args.workers) as pool:
                for i, _ in enumerate(pool.map(convert, jobs), 1):
                    if i % 100 == 0:
                        print(i, flush=True)
            for src in staging.rglob("*"):
                if src.is_file():
                    publish(src, root / src.relative_to(staging))


if __name__ == "__main__":
    main()
