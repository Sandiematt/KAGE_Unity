"""How the picture moves between Raikon's standing drawings, so that the game can show him in between two of them.

No drawing has to be added for it. This measures where each piece of one drawing has gone in the next, and writes it as a
small map beside his other effects. RaikonCloth.shader draws both drawings, each carried its share of the way, and mixes them: he moves at
the screen's own rate, however slowly the drawings go by, and no line of ink shows twice.

  python idle_flow.py            measure again and write Assets/Kage/Resources/Kage/RaikonIdle.bytes
  python idle_flow.py --check    say whether the file fits the sheets, and how good the pictures in between are

Run it after his Idle sheets were packed again: the map goes by the number of a drawing. Needs Pillow, numpy and opencv-python.

  RaikonIdle.bytes  'KFLW', int32 version, clips; for each clip its id (a byte of length and ASCII), int32 images, side, across, down, then a
                    float32 for the furthest a map can say (cells), a float32 for the time of each image (0 the first, 1 the last), and
                    2 bytes for each texel of an atlas of across x down maps, side texels each, the bottom row first: x and y (up) of the way
                    from drawing k to k+1, 128 for none, 1 and 255 for the furthest.
"""
import argparse
import json
import struct
from pathlib import Path

import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
SHEETS = ROOT / "Assets/Kage/Art/Sprites/Roster/Raikon"
OUT = ROOT / "Assets/Kage/Resources/Kage/RaikonIdle.bytes"
CLIPS = ("Idle", "Idle@storm")
SIDE, ACROSS, FURTHEST = 48, 8, 12 / 384
CELL = 384


def drawings(folder, clip):
    """Each drawing in its cell, colour times alpha. Drawn twice as large and down again: a foot point may lie on half a pixel."""
    sheet = Image.open(folder / clip["fileName"]).convert("RGBA")
    size = CELL * 2
    twice = size // clip["cellHeight"]
    for im in clip["images"]:
        x, y, w, h = im["rect"]
        a = np.asarray(sheet.crop((x, sheet.height-y-h, x+w, sheet.height-y)), np.float32) / 255
        a[..., :3] *= a[..., 3:]
        a = a.repeat(twice, 0).repeat(twice, 1)
        h, w = a.shape[:2]
        left = round(clip["pivotNormalized"][0]*size - im["anchor"][0]*w)
        low = round(size - clip["pivotNormalized"][1]*size + im["anchor"][1]*h + 1e-3)
        page = np.zeros((size, size, 4), np.float32)
        # In the storm his hair and cape reach over the edge of the cell. The map ends there, and the shader carries its rim on.
        x0, x1, y0, y1 = max(0, left), min(size, left+w), max(0, low-h), min(size, low)
        page[y0:y1, x0:x1] = a[y0-(low-h):y1-(low-h), x0-left:x1-left]
        yield page.reshape(CELL, 2, CELL, 2, 4).mean((1, 3))


def between(a, b):
    """The way from a to b in pixels, y down, smooth and carried on past the edge of the picture. SIDE x SIDE x 2."""
    import cv2
    def grey(p):        # on a mid grey ground both his white plume and his black coat have an edge
        return (np.clip((p[..., :3] + (1-p[..., 3:])*.45).mean(2), 0, 1)*255).astype("uint8")
    seek = cv2.DISOpticalFlow_create(cv2.DISOPTICAL_FLOW_PRESET_MEDIUM)
    seek.setFinestScale(0)
    a, b, there = grey(a), grey(b), np.maximum(a[..., 3], b[..., 3])
    way = (seek.calc(a, b, None) - seek.calc(b, a, None)) / 2
    weight = cv2.GaussianBlur(there, (0, 0), 2) + 1e-3
    way = cv2.GaussianBlur(way*there[..., None], (0, 0), 2) / weight[..., None]
    return cv2.resize(way, (SIDE, SIDE), interpolation=cv2.INTER_AREA)


def middle(a, b, way, t=.5):
    """What the shader shows t of the way from a to b."""
    import cv2
    y, x = np.mgrid[0:CELL, 0:CELL].astype(np.float32)
    way = cv2.resize(way, (CELL, CELL), interpolation=cv2.INTER_LINEAR)
    def carried(p, by):
        return cv2.remap(p, x-way[..., 0]*by, y-way[..., 1]*by, cv2.INTER_LINEAR)
    return carried(a, t)*(1-t) + carried(b, t-1)*t


def bake(folder=SHEETS):
    m = json.loads((folder / "raikon_anims.json").read_bytes())
    out = [struct.pack("<4sii", b"KFLW", 1, len(CLIPS))]
    for name in CLIPS:
        clip = next(c for c in m["clips"] if c["id"] == name)
        pages = list(drawings(folder, clip))
        down = -(-(len(pages)-1) // ACROSS)
        atlas = np.full((down*SIDE, ACROSS*SIDE, 2), 128, np.uint8)
        for k in range(len(pages)-1):
            way = between(pages[k], pages[k+1]) / CELL / FURTHEST
            print(f"{name} {k}: {abs(way).max()*FURTHEST*CELL:.1f} px", end="  " if k % 8 < 7 else "\n")
            way = np.stack([way[::-1, :, 0], -way[::-1, :, 1]], 2)
            y, x = k//ACROSS*SIDE, k % ACROSS*SIDE
            atlas[y:y+SIDE, x:x+SIDE] = np.clip(np.round(128 + way*127), 1, 255)
        print()
        times = np.array([im["sourceFrame"] for im in clip["images"]], np.float32)
        times = (times-times[0]) / (times[-1]-times[0])
        assert (np.diff(times) > 0).all(), (name, "is not drawn in order")
        out += [bytes([len(name)]), name.encode("ascii"), struct.pack("<iiiif", len(pages), SIDE, ACROSS, down, FURTHEST),
                times.astype("<f4").tobytes(), atlas.tobytes()]
    return b"".join(out)


def read(path=OUT):
    """{clip id: (times, [way of each pair in pixels, y down])}"""
    data, found = Path(path).read_bytes(), {}
    mark, version, clips = struct.unpack_from("<4sii", data)
    assert mark == b"KFLW" and version == 1, (path, "is another kind of file")
    at = 12
    for _ in range(clips):
        n = data[at]
        name = data[at+1:at+1+n].decode("ascii")
        images, side, across, down, furthest = struct.unpack_from("<iiiif", data, at+1+n)
        at += 21+n
        times = np.frombuffer(data, "<f4", images, at)
        at += images*4
        atlas = np.frombuffer(data, np.uint8, across*down*side*side*2, at).reshape(down*side, across*side, 2)
        at += atlas.size
        ways = []
        for k in range(images-1):
            y, x = k//across*side, k % across*side
            way = (atlas[y:y+side, x:x+side].astype(np.float32)-128) / 127*furthest*CELL
            ways.append(np.stack([way[::-1, :, 0], -way[::-1, :, 1]], 2))
        found[name] = times, ways
    assert at == len(data), (path, "is cut off")
    return found


def check():
    m, found = json.loads((SHEETS / "raikon_anims.json").read_bytes()), read()
    for name in CLIPS:
        clip = next(c for c in m["clips"] if c["id"] == name)
        times, ways = found[name]
        assert len(times) == len(clip["images"]), (name, "was packed again: run this without --check")
        pages = list(drawings(SHEETS, clip))
        # half way to the next, each drawing must look like the other one carried to it
        held = np.mean([np.abs(a-b).mean() for a, b in zip(pages, pages[1:])])
        import cv2
        y, x = np.mgrid[0:CELL, 0:CELL].astype(np.float32)
        left = []
        for a, b, way in zip(pages, pages[1:], ways):
            way = cv2.resize(way, (CELL, CELL), interpolation=cv2.INTER_LINEAR)
            left.append(np.abs(cv2.remap(a, x-way[..., 0]/2, y-way[..., 1]/2, cv2.INTER_LINEAR)
                               - cv2.remap(b, x+way[..., 0]/2, y+way[..., 1]/2, cv2.INTER_LINEAR)).mean())
        print(f"{name}: {len(pages)} drawings; two neighbours differ by {held*1000:.2f}, carried to the middle by {np.mean(left)*1000:.2f} (of 1000)")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--check", action="store_true")
    if not parser.parse_args().check:
        OUT.write_bytes(bake())
        print(OUT, OUT.stat().st_size, "bytes")
    check()
