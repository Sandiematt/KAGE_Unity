#!/usr/bin/env python3
"""Rebuild the bundled CJK UI font subsets from Google Fonts' official GitHub repo.

Downloads full SIL OFL TTFs into a cache outside the repository (TEMP/kage_ui_fonts_src
by default), cuts each subset with fontTools preserving tables, metrics and name records,
verifies every previously bundled glyph outline and metric is unchanged, and overwrites
only the .ttf files (never touching Unity .meta files).

Examples:
    py Tools/ui_fonts/subset.py
    py Tools/ui_fonts/subset.py --add 影門
    py Tools/ui_fonts/subset.py --only yuji_kanji.ttf --add 雷
"""

from __future__ import annotations

import argparse
import io
import os
import sys
import tempfile
import urllib.request
from pathlib import Path

from fontTools.pens.boundsPen import BoundsPen
from fontTools.pens.recordingPen import DecomposingRecordingPen, RecordingPen
from fontTools.pens.transformPen import TransformPen
from fontTools.pens.ttGlyphPen import TTGlyphPen
from fontTools.subset import Options, Subsetter
from fontTools.ttLib import TTFont

REPO_ROOT = Path(__file__).resolve().parents[2]
FONTS_DIR = REPO_ROOT / "Assets" / "Kage" / "Content" / "CoreUI" / "UI" / "Fonts"
DEFAULT_CACHE = Path(tempfile.gettempdir()) / "kage_ui_fonts_src"

GF_BASE = "https://raw.githubusercontent.com/google/fonts/main/ofl"

# Characters added for Act III chapters, sub-bosses, boss and weapons (SAN-336).
ACT3_COMMON = "門師導凪黙父閂雲雀鉄眼山猫不知火黒牙日蝕神龍天開"

FONT_SPECS = {
    "yuji_kanji.ttf": {
        "family": "Yuji Boku Regular",
        "source_file": "YujiBoku-Regular.ttf",
        "url": f"{GF_BASE}/yujiboku/YujiBoku-Regular.ttf",
        "license_url": f"{GF_BASE}/yujiboku/OFL.txt",
        "chars": (
            " 刃刈剣千参圧壁壱山岩崩嵐巨幻弐引弾影心怒打払投撃敗斬時月極水決波灰炎烈盾砕破突終裂読貫賢返連道避鉄鎖闘隙雷震霧風龍"
            + ACT3_COMMON + "霧弟鏡"
        ),
    },
    "mincho_400.ttf": {
        "family": "Shippori Mincho B1 Regular",
        "source_file": "ShipporiMinchoB1-Regular.ttf",
        "url": f"{GF_BASE}/shipporiminchob1/ShipporiMinchoB1-Regular.ttf",
        "license_url": f"{GF_BASE}/shipporiminchob1/OFL.txt",
        "chars": (
            " !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[]_abcdefghijklmnopqrstuvwxyz{|}~"
            "\u00b7\u00c1\u00c9\u00cd\u00d3\u00d7\u00da\u00dd\u00e1\u00e9\u00ed\u00f3\u00fa\u00fd\u0301"
            "\u014c\u014d\u016a\u016b"       # the long vowels of names: Ryūjin, Yūrei
            "\u2013\u2014\u2018\u2019\u201c\u201d\u2026\u2039\u203a\u25c6\u3001"
            "きぎてでのまよれ\u3099兄光兜刃器定対岩師度弟影後憶戦斬昇易最月武残流燕砕神終者蛟計記設鎌鎧閃闇難雷静音響鬼"
            + ACT3_COMMON + "霧弟鏡"
        ),
    },
    "mincho_700.ttf": {
        "family": "Shippori Mincho B1 Bold",
        "source_file": "ShipporiMinchoB1-Bold.ttf",
        "url": f"{GF_BASE}/shipporiminchob1/ShipporiMinchoB1-Bold.ttf",
        "license_url": f"{GF_BASE}/shipporiminchob1/OFL.txt",
        "chars": (
            " !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[]_abcdefghijklmnopqrstuvwxyz{|}~"
            "\u00b7\u00c1\u00c9\u00cd\u00d3\u00d7\u00da\u00dd\u00e1\u00e9\u00ed\u00f3\u00fa\u00fd\u0301"
            "\u014c\u014d\u016a\u016b"       # the long vowels of names: Ryūjin, Yūrei
            "\u2013\u2014\u2018\u2019\u201c\u201d\u2026\u2039\u203a\u25c6\u3001"
            "きぎてでのまよれ\u3099兄光兜刃器定対岩師度弟影後憶戦斬昇易最月武残流燕砕神終者蛟計記設鎌鎧閃闇難雷静音響鬼"
            + ACT3_COMMON + "霧弟鏡"
        ),
    },
    "syuku_kanji.ttf": {
        "family": "Yuji Syuku Regular",
        "source_file": "YujiSyuku-Regular.ttf",
        "url": f"{GF_BASE}/yujisyuku/YujiSyuku-Regular.ttf",
        "license_url": f"{GF_BASE}/yujisyuku/OFL.txt",
        "chars": (
            " 、きぎてでのまよれ兄光兜刃器定対岩師度弟影後憶戦斬昇易最月武残流燕砕神終者蛟計記設鎌鎧閃闇難雷静音響鬼"
            + ACT3_COMMON + "霧弟鏡"
        ),
    },
}

METRIC_CHECKS = [
    ("head", ["unitsPerEm", "fontRevision", "macStyle", "xMin", "yMin", "xMax", "yMax"]),
    ("hhea", ["ascent", "descent", "lineGap", "advanceWidthMax", "minLeftSideBearing", "minRightSideBearing", "xMaxExtent"]),
    ("OS/2", ["version", "xAvgCharWidth", "usWeightClass", "sTypoAscender", "sTypoDescender", "sTypoLineGap", "usWinAscent", "usWinDescent", "fsSelection"]),
    ("vhea", ["ascent", "descent", "lineGap", "advanceHeightMax"]),
    ("post", ["formatType", "italicAngle", "underlinePosition", "underlineThickness"]),
]


def ensure_source(spec: dict, cache_dir: Path) -> Path:
    cache_dir.mkdir(parents=True, exist_ok=True)
    ttf_path = cache_dir / spec["source_file"]
    if not ttf_path.exists():
        print(f"Downloading {spec['url']} -> {ttf_path}")
        urllib.request.urlretrieve(spec["url"], ttf_path)
    return ttf_path


def glyph_outline(font: TTFont, gname: str) -> tuple:
    pen = RecordingPen()
    font.getGlyphSet()[gname].draw(pen)
    hmtx = font["hmtx"][gname]
    vmtx = font["vmtx"][gname] if "vmtx" in font and gname in font["vmtx"].metrics else None
    return (tuple(pen.value), hmtx, vmtx)


def verify_preserved(old_font: TTFont, new_font: TTFont, label: str) -> None:
    if sorted(old_font.keys()) != sorted(new_font.keys()):
        raise RuntimeError(f"{label}: table set changed: {sorted(old_font.keys())} != {sorted(new_font.keys())}")

    for tbl, attrs in METRIC_CHECKS:
        for attr in attrs:
            ov, nv = getattr(old_font[tbl], attr), getattr(new_font[tbl], attr)
            if ov != nv:
                raise RuntimeError(f"{label}: {tbl}.{attr} changed ({ov} -> {nv})")

    old_names = {(r.nameID, r.platformID, r.platEncID, r.langID): r.toUnicode() for r in old_font["name"].names}
    new_names = {(r.nameID, r.platformID, r.platEncID, r.langID): r.toUnicode() for r in new_font["name"].names}
    if old_names != new_names:
        raise RuntimeError(f"{label}: name table changed")

    old_cmap = old_font.getBestCmap()
    new_cmap = new_font.getBestCmap()
    for cp, old_g in old_cmap.items():
        if cp not in new_cmap:
            raise RuntimeError(f"{label}: dropped existing codepoint U+{cp:04X}")
        if glyph_outline(old_font, old_g) != glyph_outline(new_font, new_cmap[cp]):
            raise RuntimeError(f"{label}: outline/metric mismatch for U+{cp:04X} ({chr(cp)})")


# Shippori Mincho has no long vowels: each is made of the vowel and the font's own macron, which stands this far over a small letter.
LONG_VOWELS = {"\u014c": "O", "\u014d": "o", "\u016a": "U", "\u016b": "u"}
MACRON_GAP = 95


def add_long_vowels(font: TTFont, codepoints: list[int]) -> None:
    cmap = font.getBestCmap()
    for long, base in LONG_VOWELS.items():
        if ord(long) not in codepoints or ord(long) in cmap or not {ord(base), 0xAF} <= set(cmap):
            continue
        glyphs, letter, macron, name = font.getGlyphSet(), cmap[ord(base)], cmap[0xAF], f"uni{ord(long):04X}"
        boxes = []
        for g in (letter, macron):
            pen = BoundsPen(glyphs)
            glyphs[g].draw(pen)
            boxes.append(pen.bounds)
        (l, _, r, top), (ml, bottom, mr, _) = boxes
        up = max(0, top + 60 - bottom) if base.isupper() else top + MACRON_GAP - bottom
        out = TTGlyphPen(None)
        for g, shift in ((letter, (0, 0)), (macron, (round((l + r - ml - mr) / 2), up))):
            pen = DecomposingRecordingPen(glyphs)
            glyphs[g].draw(pen)
            pen.replay(TransformPen(out, (1, 0, 0, 1, *shift)))
        font.setGlyphOrder(font.getGlyphOrder() + [name])
        font["glyf"][name] = out.glyph()
        font["glyf"][name].recalcBounds(font["glyf"])
        font["hmtx"][name] = font["hmtx"][letter]
        if "vmtx" in font:
            font["vmtx"][name] = font["vmtx"][letter]
        for table in font["cmap"].tables:
            if table.isUnicode():
                table.cmap[ord(long)] = name


def build_subset(src_path: Path, codepoints: list[int]) -> bytes:
    src = TTFont(src_path, recalcBBoxes=False, recalcTimestamp=False)
    add_long_vowels(src, codepoints)
    src_cmap = src.getBestCmap()
    missing = [cp for cp in codepoints if cp not in src_cmap]
    if missing:
        chars = "".join(chr(cp) for cp in missing)
        raise RuntimeError(f"{src_path.name} is missing codepoints: {chars}")

    opts = Options()
    opts.hinting = False
    opts.name_IDs = [0, 1, 2, 3, 4, 5, 6, 14]
    opts.recalc_bounds = False
    opts.recalc_max_values = False
    opts.recalc_average_width = False
    opts.recalc_timestamp = False

    subsetter = Subsetter(options=opts)
    subsetter.populate(unicodes=codepoints)
    subsetter.subset(src)

    buf = io.BytesIO()
    src.save(buf)
    return buf.getvalue()


def main(argv: list[str]) -> int:
    parser = argparse.ArgumentParser(description="Subset bundled UI CJK fonts from official Google Fonts TTFs.")
    parser.add_argument("--add", default="", help="Extra characters to include in every selected font.")
    parser.add_argument("--only", nargs="*", choices=sorted(FONT_SPECS.keys()), help="Limit to specific font files.")
    parser.add_argument("--cache-dir", type=Path, default=DEFAULT_CACHE, help="External download cache directory.")
    parser.add_argument("--dry-run", action="store_true", help="Build and verify without overwriting files.")
    args = parser.parse_args(argv)

    if REPO_ROOT in args.cache_dir.resolve().parents or args.cache_dir.resolve() == REPO_ROOT:
        print("Refusing to put font download cache inside the repository.", file=sys.stderr)
        return 2

    targets = args.only or list(FONT_SPECS.keys())
    for name in targets:
        spec = FONT_SPECS[name]
        dst_path = FONTS_DIR / name
        old_font = TTFont(dst_path)
        old_cps = set(old_font.getBestCmap().keys())

        desired_cps = set(old_cps) | {ord(ch) for ch in spec["chars"]} | {ord(ch) for ch in args.add}
        ordered_cps = sorted(desired_cps)

        src_path = ensure_source(spec, args.cache_dir)
        data = build_subset(src_path, ordered_cps)
        new_font = TTFont(io.BytesIO(data))
        verify_preserved(old_font, new_font, name)

        old_size = dst_path.stat().st_size
        added = sorted(desired_cps - old_cps)
        added_str = "".join(chr(cp) for cp in added)
        if not args.dry_run:
            dst_path.write_bytes(data)
        action = "DRY-RUN" if args.dry_run else "WROTE"
        print(
            f"[{action}] {name} ({spec['family']}): "
            f"{len(old_cps)} -> {len(ordered_cps)} chars (+{len(added)}: {added_str or 'none'}), "
            f"{old_size} -> {len(data)} bytes, outlines/metrics/tables verified"
        )
    return 0


if __name__ == "__main__":
    raise SystemExit(main(sys.argv[1:]))
