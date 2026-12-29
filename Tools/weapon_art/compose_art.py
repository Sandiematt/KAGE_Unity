"""Compose the 27 weapon UI PNGs (big_w_*, ui_w_*, icon_w_*) from Blender masters
and build a before/after contact sheet beside the in-game Kage sprites.

Run after Tools/weapon_art/render_weapons.py:
    python Tools/weapon_art/compose_art.py --masters D:/kage_renders/ui/masters --before D:/kage_renders/ui/before --sheet D:/kage_renders/ui/weapons_before_after.png
"""
import argparse
import json
from pathlib import Path
from PIL import Image, ImageDraw

REPO = Path(__file__).resolve().parents[2]
UI_IMG = REPO / "Assets" / "Kage" / "Resources" / "UI" / "Img"
SPRITES = REPO / "Assets" / "Kage" / "Art" / "Sprites"

WEAPONS = [
    "mumei", "kagetsu", "tsubame", "shizuka", "onikiri",
    "mizuchi", "yamigama", "nichirin", "iwakudaki",
]

# Exact target dimensions (preserving every existing file's size and .meta)
UI_SIZES = {
    "mumei": (392, 230),
    "kagetsu": (392, 230),
    "tsubame": (302, 219),
    "shizuka": (429, 233),
    "onikiri": (544, 350),
    "mizuchi": (994, 444),
    "yamigama": (265, 288),
    "nichirin": (1024, 512),
    "iwakudaki": (667, 397),
}

ICON_SIZES = {
    "mumei": (300, 174),
    "kagetsu": (300, 174),
    "tsubame": (300, 174),
    "shizuka": (300, 174),
    "onikiri": (300, 174),
    "mizuchi": (300, 174),
    "yamigama": (300, 174),
    "nichirin": (512, 256),
    "iwakudaki": (300, 174),
}

# Diagonal tilt angles (degrees CCW, hilt bottom-left -> tip top-right) matching the original UI art
DIAG_ANGLES = {
    "mumei": 34.0,
    "kagetsu": 31.0,
    "tsubame": 32.0,
    "shizuka": 29.0,
    "onikiri": 28.0,
    "mizuchi": 24.0,
    "yamigama": 22.0,
    "nichirin": 25.0,
    "iwakudaki": 26.0,
}

# big_w_* (1800x900) framing: matches ArmoryBladeSway pivot (525, 450) and original spans with safe margins
BIG_SPECS = {
    # mode "pivot": align weapon pivot_px to (525, 450) and scale to target_w
    "mumei":     {"master": "mumei",        "mode": "pivot",  "target_w": 740,  "max_h": 240, "px": 525, "py": 450},
    "kagetsu":   {"master": "kagetsu",      "mode": "pivot",  "target_w": 740,  "max_h": 260, "px": 525, "py": 450},
    "tsubame":   {"master": "tsubame_pair", "mode": "pivot",  "target_w": 590,  "max_h": 340, "px": 525, "py": 450},
    "shizuka":   {"master": "shizuka",      "mode": "pivot",  "target_w": 770,  "max_h": 260, "px": 525, "py": 450},
    "onikiri":   {"master": "onikiri",      "mode": "pivot",  "target_w": 890,  "max_h": 280, "px": 525, "py": 450},
    # mode "center": long polearms/hammer/chain-sickle centered in the 1800x900 canvas like the originals
    "mizuchi":   {"master": "mizuchi",      "mode": "center", "max_w": 1640,    "max_h": 320, "cx": 880, "cy": 450},
    "yamigama":  {"master": "yamigama",     "mode": "center", "max_w": 920,     "max_h": 700, "cx": 900, "cy": 450},
    "nichirin":  {"master": "nichirin",     "mode": "center", "max_w": 1620,    "max_h": 320, "cx": 880, "cy": 450},
    "iwakudaki": {"master": "iwakudaki",    "mode": "center", "max_w": 1420,    "max_h": 460, "cx": 900, "cy": 450},
}

SPRITE_FOLDERS = {
    "mumei": "KageCombat",
    "kagetsu": "KageKagetsu",
    "tsubame": "KageTsubame",
    "shizuka": "KageShizuka",
    "onikiri": "KageOnikiri",
    "mizuchi": "KageMizuchi",
    "yamigama": "KageYamigama",
    "nichirin": "KageNichirin",
    "iwakudaki": "KageIwakudaki",
}


def load_master(masters_dir, meta, key):
    im = Image.open(masters_dir / f"{key}.png").convert("RGBA")
    bb = im.getbbox()
    if bb is None:
        raise RuntimeError(f"Empty master image: {key}")
    px, py = meta[key]["pivot_px"]
    cropped = im.crop(bb)
    return cropped, (px - bb[0], py - bb[1])


def make_big(masters_dir, meta, wid):
    spec = BIG_SPECS[wid]
    crop, (px, py) = load_master(masters_dir, meta, spec["master"])
    W, H = 1800, 900
    canvas = Image.new("RGBA", (W, H), (0, 0, 0, 0))

    if spec["mode"] == "pivot":
        scale = min(spec["target_w"] / crop.width, spec["max_h"] / crop.height)
        nw = max(1, int(round(crop.width * scale)))
        nh = max(1, int(round(crop.height * scale)))
        resized = crop.resize((nw, nh), Image.LANCZOS)
        dx = int(round(spec["px"] - px * scale))
        dy = int(round(spec["py"] - py * scale))
        # Clamp within canvas with safe margin
        dx = max(24, min(W - nw - 24, dx))
        dy = max(24, min(H - nh - 24, dy))
    else:
        scale = min(spec["max_w"] / crop.width, spec["max_h"] / crop.height)
        nw = max(1, int(round(crop.width * scale)))
        nh = max(1, int(round(crop.height * scale)))
        resized = crop.resize((nw, nh), Image.LANCZOS)
        dx = int(round(spec["cx"] - nw * 0.5))
        dy = int(round(spec["cy"] - nh * 0.5))
        dx = max(24, min(W - nw - 24, dx))
        dy = max(24, min(H - nh - 24, dy))

    canvas.alpha_composite(resized, (dx, dy))
    return canvas


def make_diagonal(masters_dir, meta, wid, size, pad_frac=0.04):
    crop, _ = load_master(masters_dir, meta, wid)
    angle = DIAG_ANGLES[wid]
    rotated = crop.rotate(angle, resample=Image.BICUBIC, expand=True)
    bb = rotated.getbbox()
    if bb:
        rotated = rotated.crop(bb)

    W, H = size
    pad_x = max(4, int(round(W * pad_frac)))
    pad_y = max(4, int(round(H * pad_frac)))
    avail_w = W - 2 * pad_x
    avail_h = H - 2 * pad_y
    scale = min(avail_w / rotated.width, avail_h / rotated.height)
    nw = max(1, int(round(rotated.width * scale)))
    nh = max(1, int(round(rotated.height * scale)))
    resized = rotated.resize((nw, nh), Image.LANCZOS)

    canvas = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    dx = (W - nw) // 2
    dy = (H - nh) // 2
    canvas.alpha_composite(resized, (dx, dy))
    return canvas


def extract_ingame_sprite(wid):
    folder = SPRITES / SPRITE_FOLDERS[wid]
    jfiles = list(folder.glob("*_anims.json"))
    if not jfiles:
        return None
    data = json.loads(jfiles[0].read_text(encoding="utf8"))
    clips = data.get("clips", [])
    idle = next((c for c in clips if c.get("name") == "Idle"), clips[0])
    sheet = folder / (idle.get("sheet") or (idle.get("name", "Idle") + ".png"))
    if not sheet.exists():
        sheet = folder / "Idle.png"
    im = Image.open(sheet).convert("RGBA")
    img0 = (idle.get("images") or idle.get("frames"))[0]
    rx, ry, rw, rh = img0["rect"]
    cell = im.crop((rx, im.height - ry - rh, rx + rw, im.height - ry))
    if not cell.getbbox():
        cell = im.crop((rx, ry, rx + rw, ry + rh))
    bb = cell.getbbox()
    return cell.crop(bb) if bb else cell


def paste_fit(sheet, im, box, crop_first=False):
    x0, y0, x1, y1 = box
    if im is None:
        return
    src = im
    if crop_first:
        bb = src.getbbox()
        if bb:
            src = src.crop(bb)
    bw, bh = x1 - x0, y1 - y0
    scale = min(bw / src.width, bh / src.height)
    nw = max(1, int(round(src.width * scale)))
    nh = max(1, int(round(src.height * scale)))
    resized = src.resize((nw, nh), Image.LANCZOS)
    sheet.alpha_composite(resized, (x0 + (bw - nw) // 2, y0 + (bh - nh) // 2))


def build_contact_sheet(before_dir, out_dir, sheet_path):
    """Side-by-side contact sheet: Old ui_w | Old big_w | New big_w | New ui_w | New icon_w | In-game sprite."""
    col_w = [260, 380, 380, 260, 220, 240]
    headers = ["OLD ui_w", "OLD big_w (cropped)", "NEW big_w (cropped)", "NEW ui_w", "NEW icon_w", "IN-GAME SPRITE"]
    row_h = 200
    head_h = 36
    W = sum(col_w)
    H = head_h + row_h * len(WEAPONS)
    sheet = Image.new("RGBA", (W, H), (72, 76, 86, 255))
    draw = ImageDraw.Draw(sheet)

    x = 0
    for cw, h in zip(col_w, headers):
        draw.rectangle([x, 0, x + cw - 1, head_h - 1], fill=(42, 46, 54, 255))
        draw.text((x + 10, 10), h, fill=(255, 224, 130, 255))
        x += cw

    for r, wid in enumerate(WEAPONS):
        y = head_h + r * row_h
        bg = (68, 72, 82, 255) if r % 2 == 0 else (58, 62, 72, 255)
        draw.rectangle([0, y, W - 1, y + row_h - 1], fill=bg)
        draw.line([0, y, W - 1, y], fill=(95, 100, 112, 255))

        old_ui = Image.open(before_dir / f"ui_w_{wid}.png").convert("RGBA") if (before_dir / f"ui_w_{wid}.png").exists() else None
        old_big = Image.open(before_dir / f"big_w_{wid}.png").convert("RGBA") if (before_dir / f"big_w_{wid}.png").exists() else None
        new_big = Image.open(out_dir / f"big_w_{wid}.png").convert("RGBA")
        new_ui = Image.open(out_dir / f"ui_w_{wid}.png").convert("RGBA")
        new_icon = Image.open(out_dir / f"icon_w_{wid}.png").convert("RGBA")
        ingame = extract_ingame_sprite(wid)

        cells = [
            (old_ui, False),
            (old_big, True),
            (new_big, True),
            (new_ui, False),
            (new_icon, False),
            (ingame, True),
        ]
        x = 0
        for idx, (im, crop_first) in enumerate(cells):
            cw = col_w[idx]
            if idx > 0:
                draw.line([x, y, x, y + row_h - 1], fill=(84, 88, 98, 255))
            paste_fit(sheet, im, (x + 10, y + 26, x + cw - 10, y + row_h - 10), crop_first=crop_first)
            if idx == 0:
                draw.text((x + 8, y + 6), wid.upper(), fill=(255, 224, 130, 255))
            x += cw

    sheet_path.parent.mkdir(parents=True, exist_ok=True)
    sheet.save(sheet_path)
    print(f"[compose_art] Saved contact sheet -> {sheet_path}")


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--masters", default="D:/kage_renders/ui/masters")
    ap.add_argument("--before", default="D:/kage_renders/ui/before")
    ap.add_argument("--out", default=str(UI_IMG))
    ap.add_argument("--sheet", default="D:/kage_renders/ui/weapons_before_after.png")
    ns = ap.parse_args()

    masters_dir = Path(ns.masters)
    before_dir = Path(ns.before)
    out_dir = Path(ns.out)
    meta = json.loads((masters_dir / "masters.json").read_text(encoding="utf8"))

    for wid in WEAPONS:
        big = make_big(masters_dir, meta, wid)
        big.save(out_dir / f"big_w_{wid}.png")

        ui = make_diagonal(masters_dir, meta, wid, UI_SIZES[wid])
        ui.save(out_dir / f"ui_w_{wid}.png")

        icon = make_diagonal(masters_dir, meta, wid, ICON_SIZES[wid])
        icon.save(out_dir / f"icon_w_{wid}.png")
        print(f"[compose_art] Wrote big_w_{wid}, ui_w_{wid} ({UI_SIZES[wid]}), icon_w_{wid} ({ICON_SIZES[wid]})")

    build_contact_sheet(before_dir, out_dir, Path(ns.sheet))


if __name__ == "__main__":
    main()
