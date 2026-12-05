"""Pack Akari's cleaned layers into a layered PSB (Phase 1 of the PSB rig).

    python Tools/akari_psb/pack_psb.py [--preview PNG]

Reads Tools/akari_psb/layers.json and the slices in Tools/akari_psb/layers/ (slice_layers.py), places every layer in her neutral
pure side-profile pose, mirrors the canvas so she faces right (the KAGE bind direction) and writes:

  Assets/Kage/Art/Akari/Akari.psb        the layered Photoshop Big document the 2D PSD Importer reads (RLE channels, one layer
                                         per slice, back to front, plus the flattened composite)
  Tools/akari_psb/rig.generated.json     the same layout in the mirrored canvas for AkariPsbRigBuilder: layer boxes and order,
                                         bones, chains, grips, sockets, swaps and skin rules, in canvas pixels (y down) and in rig
                                         units (x forward, y up, metres from the ground point between her feet)

--preview draws the assembled figure with its bones and chains on a grey card (for checking the layout by eye).
"""
import argparse
import json
import math
import os
import struct

import numpy as np
from PIL import Image, ImageDraw

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.normpath(os.path.join(HERE, "..", ".."))
LAYERS = os.path.join(HERE, "layers")
PSB = os.path.join(ROOT, "Assets", "Kage", "Art", "Akari", "Akari.psb")
GENERATED = os.path.join(HERE, "rig.generated.json")


# ------------------------------------------------------------------------------------------------------------ placing
def premultiply(a):
    out = a.astype(np.float32) / 255.0
    out[..., :3] *= out[..., 3:4]
    return out


def unpremultiply(p):
    out = p.copy()
    alpha = out[..., 3:4]
    out[..., :3] = np.where(alpha > 1e-6, out[..., :3] / np.maximum(alpha, 1e-6), 0.0)
    return out


def transformed(img, anchor, rot, scale, scale_y):
    """The slice turned `rot` degrees and scaled about its anchor: (premultiplied float image, anchor in it)."""
    w, h = img.size
    ax, ay = anchor
    if scale != 1.0 or scale_y != 1.0:
        nw, nh = max(1, round(w * scale)), max(1, round(h * scale * scale_y))
        # resample premultiplied so no dark or light fringe comes in from the transparent pixels
        p = premultiply(np.asarray(img))
        chans = [Image.fromarray(p[..., c]).resize((nw, nh), Image.LANCZOS) for c in range(4)]
        p = np.clip(np.stack([np.asarray(c) for c in chans], axis=-1), 0.0, 1.0)
        ax, ay = ax * nw / w, ay * nh / h
        w, h = nw, nh
    else:
        p = premultiply(np.asarray(img))
    r = int(rot) % 360
    if r == 0:
        return p, (ax, ay)
    if r == 180:  # lossless half turn about the anchor
        return p[::-1, ::-1].copy(), (w - ax, h - ay)
    if r == 90:  # counter-clockwise on screen
        return np.rot90(p, 1).copy(), (ay, w - ax)
    if r == 270:
        return np.rot90(p, 3).copy(), (h - ay, ax)
    raise SystemExit(f"rot {rot}: only quarter turns are lossless; repaint the slice instead")


def place(spec, canvas):
    img = Image.open(os.path.join(LAYERS, spec["name"] + ".png")).convert("RGBA")
    p, (ax, ay) = transformed(img, spec["anchor"], spec.get("rot", 0), float(spec.get("scale", 1.0)), spec.get("scaleY", 1.0))
    W, H = canvas
    ox, oy = int(round(spec["at"][0] - ax)), int(round(spec["at"][1] - ay))
    layer = np.zeros((H, W, 4), np.float32)
    h, w = p.shape[:2]
    x0, y0, x1, y1 = max(0, ox), max(0, oy), min(W, ox + w), min(H, oy + h)
    if x1 <= x0 or y1 <= y0:
        raise SystemExit(f"{spec['name']} is off the canvas")
    layer[y0:y1, x0:x1] = p[y0 - oy:y1 - oy, x0 - ox:x1 - ox]
    return layer


# ------------------------------------------------------------------------------------------------------------ PSB
def packbits(row):
    """PackBits (Apple RLE) of one scan line of bytes."""
    out = bytearray()
    n = len(row)
    i = 0
    while i < n:
        # a run of equal bytes
        j = i + 1
        while j < n and j - i < 128 and row[j] == row[i]:
            j += 1
        if j - i >= 3:
            out.append((257 - (j - i)) & 0xFF)
            out.append(row[i])
            i = j
            continue
        # a literal stretch up to the next run of three
        j = i
        while j < n and j - i < 128:
            if j + 2 < n and row[j] == row[j + 1] == row[j + 2]:
                break
            j += 1
        out.append(j - i - 1)
        out += bytes(row[i:j])
        i = j
    return bytes(out)


def rle_channel(plane):
    """One channel as PSB RLE: compression 1, the rows' byte counts (4 bytes each in a PSB), then the rows."""
    rows = [packbits(plane[y].tobytes()) for y in range(plane.shape[0])]
    head = struct.pack(">H", 1) + b"".join(struct.pack(">I", len(r)) for r in rows)
    return head + b"".join(rows)


def pascal(name, pad):
    raw = name.encode("ascii")[:255]
    s = bytes([len(raw)]) + raw
    while len(s) % pad:
        s += b"\0"
    return s


def unicode_name(name):
    data = struct.pack(">I", len(name)) + name.encode("utf-16-be")
    if len(data) % 2:
        data += b"\0"
    while len(data) % 4:
        data += b"\0"
    return b"8BIMluni" + struct.pack(">I", len(data)) + data


def write_psb(path, size, layers):
    """layers: [(name, straight RGBA uint8 full-canvas array)] back to front."""
    W, H = size
    records, channel_data = b"", b""
    for name, rgba in layers:
        ys, xs = np.nonzero(rgba[..., 3])
        if len(ys) == 0:
            raise SystemExit(f"{name} is empty")
        top, left, bottom, right = int(ys.min()), int(xs.min()), int(ys.max()) + 1, int(xs.max()) + 1
        crop = rgba[top:bottom, left:right]
        chans = [(-1, crop[..., 3]), (0, crop[..., 0]), (1, crop[..., 1]), (2, crop[..., 2])]
        blobs = [(cid, rle_channel(np.ascontiguousarray(plane))) for cid, plane in chans]
        rec = struct.pack(">iiiiH", top, left, bottom, right, len(blobs))
        for cid, blob in blobs:
            rec += struct.pack(">hQ", cid, len(blob))
        extra = struct.pack(">I", 0)                      # no layer mask
        extra += struct.pack(">I", 0)                     # no blending ranges
        extra += pascal(name, 4)
        extra += unicode_name(name)
        rec += b"8BIMnorm" + struct.pack(">BBBB", 255, 0, 0, 0) + struct.pack(">I", len(extra)) + extra
        records += rec
        channel_data += b"".join(blob for _, blob in blobs)
    info = struct.pack(">h", len(layers)) + records + channel_data
    if len(info) % 2:
        info += b"\0"
    layer_info = struct.pack(">Q", len(info)) + info
    section = layer_info + struct.pack(">I", 0)           # empty global layer mask
    # the flattened composite (straight colour, alpha as a fourth channel)
    comp = np.zeros((H, W, 4), np.float32)
    for _, rgba in layers:
        src = premultiply(rgba)
        comp = src + comp * (1.0 - src[..., 3:4])
    comp = np.clip(np.round(unpremultiply(comp) * 255.0), 0, 255).astype(np.uint8)
    planes = [comp[..., 0], comp[..., 1], comp[..., 2], comp[..., 3]]
    counts, data = b"", b""
    for plane in planes:
        for y in range(H):
            r = packbits(np.ascontiguousarray(plane[y]).tobytes())
            counts += struct.pack(">I", len(r))
            data += r
    out = b"8BPS" + struct.pack(">H", 2) + b"\0" * 6 + struct.pack(">HIIHH", 4, H, W, 8, 3)
    out += struct.pack(">I", 0)                           # colour mode data
    out += struct.pack(">I", 0)                           # image resources
    out += struct.pack(">Q", len(section)) + section
    out += struct.pack(">H", 1) + counts + data
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with open(path, "wb") as f:
        f.write(out)
    return len(out)


# ------------------------------------------------------------------------------------------------------------ main
def flat_for_unity(gen):
    """The generated layout in the shape Unity's JsonUtility reads: lists of records (no maps, no nested lists, no nulls)."""
    out = {"source": gen["source"], "canvas": gen["canvas"], "ppu": gen["ppu"], "ground": gen["ground"], "layers": gen["layers"],
           "face": gen["face"], "faceRadius": gen["faceRadius"]}
    out["bones"] = [{"name": b["name"], "parent": b["parent"] or "", "head": b["head"], "tail": b["tail"]} for b in gen["bones"]]
    out["chains"] = [{"name": k, "parent": c["parent"], "points": [v for p in c["points"] for v in p]} for k, c in gen["chains"].items()]
    out["grips"] = [{"bone": k, "grip": g["grip"]["px"], "fanPivot": g["fanPivot"]["px"], "fanTip": g["fanTip"]["px"]}
                    for k, g in gen["grips"].items()]
    out["sockets"] = [{"name": k, "after": s["after"], "bone": s["bone"]} for k, s in gen["sockets"].items()]
    out["swaps"] = [{"category": k, "labels": list(v.keys()), "layers": list(v.values())} for k, v in gen["swaps"].items()]
    skin = []
    for layer, rule in gen["skin"].items():
        r = {"layer": layer, "bones": rule.get("bones", []), "chains": rule.get("chains", [])}
        if "blend" in rule:
            b = rule["blend"]
            r.update(blendBone=b["bone"], blendBelow=b["below"], blendFull=b["full"], blendMax=b["max"])
        if "capelet" in rule:
            c = rule["capelet"]
            r.update(capelet=True, collar=c["collar"], helper=c["helper"], arm=c["arm"], top=c["top"], hem=c["hem"],
                     chest=c["chest"], helperShare=c["helperShare"], armShare=c["armShare"])
        skin.append(r)
    out["skin"] = skin
    return out


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--preview", help="write a preview PNG of the assembled figure here")
    ap.add_argument("--no-psb", action="store_true", help="only the preview and the generated json")
    args = ap.parse_args()
    cfg = json.load(open(os.path.join(HERE, "layers.json")))
    W, H = cfg["canvas"]
    ppu = float(cfg["ppu"])
    mirror = bool(cfg.get("mirror", True))
    gx, gy = cfg["ground"]

    def M(p):  # an art-space point in the mirrored canvas (continuous pixel coordinates)
        return [W - p[0], p[1]] if mirror else [p[0], p[1]]

    gxm, gym = M([gx, gy])

    def U(p):  # a mirrored-canvas point in rig units: x forward from the ground point, y up
        return [round((p[0] - gxm) / ppu, 6), round((gym - p[1]) / ppu, 6)]

    placed = []
    for spec in cfg["layers"]:
        layer = place(spec, (W, H))
        if mirror:
            layer = layer[:, ::-1].copy()
        rgba = np.clip(np.round(unpremultiply(layer) * 255.0), 0, 255).astype(np.uint8)
        rgba[rgba[..., 3] == 0, :3] = 0
        placed.append((spec["name"], rgba))

    gen = {"source": "Tools/akari_psb/layers.json", "canvas": [W, H], "ppu": ppu, "ground": [gxm, gym],
           "face": M(cfg["face"]), "faceRadius": cfg["faceRadius"],
           "layers": [], "bones": [], "chains": {}, "grips": {}, "sockets": cfg.get("sockets", {}), "swaps": cfg.get("swaps", {}),
           "skin": {}}
    for order, (name, rgba) in enumerate(placed):
        ys, xs = np.nonzero(rgba[..., 3])
        gen["layers"].append({"name": name, "order": order, "box": [int(xs.min()), int(ys.min()), int(xs.max()) + 1, int(ys.max()) + 1]})
    for b in cfg["bones"]:
        head, tail = M(b["head"]), M(b["tail"])
        gen["bones"].append({"name": b["name"], "parent": b["parent"], "head": head, "tail": tail, "headUnits": U(head), "tailUnits": U(tail)})
    for name, c in cfg["chains"].items():
        pts = [M(p) for p in c["points"]]
        gen["chains"][name] = {"parent": c["parent"], "points": pts, "units": [U(p) for p in pts]}
    for name, g in cfg.get("grips", {}).items():
        gen["grips"][name] = {k: {"px": M(v), "units": U(M(v))} for k, v in g.items()}

    def mirror_rule(rule):
        rule = json.loads(json.dumps(rule))
        if "capelet" in rule:
            rule["capelet"]["top"] = M(rule["capelet"]["top"])
        return rule
    gen["skin"] = {k: mirror_rule(v) for k, v in cfg["skin"].items()}
    with open(GENERATED, "w") as f:
        json.dump(flat_for_unity(gen), f, indent=1)

    if not args.no_psb:
        n = write_psb(PSB, (W, H), placed)
        print(f"{PSB}: {len(placed)} layers, {n / 1e6:.2f} MB")
    print(f"{GENERATED}")

    if args.preview:
        card = np.zeros((H, W, 4), np.float32)
        card[..., :3] = 0.55
        card[..., 3] = 1.0
        # the far-side layers a touch transparent in the preview only would hide nothing: draw them as they are
        for _, rgba in placed:
            src = premultiply(rgba)
            card = src + card * (1.0 - src[..., 3:4])
        img = Image.fromarray(np.clip(np.round(card * 255), 0, 255).astype(np.uint8), "RGBA")
        dr = ImageDraw.Draw(img, "RGBA")
        dr.line([(0, gym), (W, gym)], fill=(255, 255, 255, 120))
        for b in gen["bones"]:
            dr.line([tuple(b["head"]), tuple(b["tail"])], fill=(0, 255, 255, 200), width=2)
            x, y = b["head"]
            dr.ellipse([x - 3, y - 3, x + 3, y + 3], outline=(255, 255, 0, 255))
        for c in gen["chains"].values():
            dr.line([tuple(p) for p in c["points"]], fill=(255, 80, 255, 200), width=2)
            for x, y in c["points"]:
                dr.ellipse([x - 2, y - 2, x + 2, y + 2], fill=(255, 80, 255, 255))
        for g in gen["grips"].values():
            for k, v in g.items():
                x, y = v["px"]
                dr.ellipse([x - 3, y - 3, x + 3, y + 3], outline=(255, 120, 0, 255))
        img.save(args.preview)
        print(args.preview)


if __name__ == "__main__":
    main()
