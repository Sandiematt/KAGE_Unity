"""Compose weapon UI PNGs (big_w_*, ui_w_*, icon_w_*) and .meta files from Blender masters,
and build review contact sheets.

Run after Tools/weapon_art/render_weapons.py:
    python Tools/weapon_art/compose_art.py --masters <tmp_dir> --weapons kannuki hibari --review Screenshots/review/act3-weapons/armory.png
"""
import argparse
import json
import sys
import uuid
from pathlib import Path
from PIL import Image, ImageDraw

HERE = Path(__file__).resolve().parent
REPO = HERE.parents[1]
sys.path.insert(0, str(HERE))
from catalog import CATALOG, PHASE1_WEAPONS

UI_IMG = REPO / "Assets" / "Kage" / "Content" / "CoreUI" / "UI" / "Img"
SPRITES = REPO / "Assets" / "Kage" / "Art" / "Sprites"
REF_DIR = REPO / "docs" / "reference" / "final-act-weapons"

# Exact TextureImporter settings of Assets/Kage/Content/CoreUI/UI/Img/{big_w_tsubame,icon_w_tsubame,ui_w_nichirin}.png.meta
# (matches UiTexturePostprocessor in Assets/Kage/Editor/FlowSceneBuilder.cs: Default, no mipmaps, uncompressed, bilinear, clamp, 2048).
META_TEMPLATE = """fileFormatVersion: 2
guid: {guid}
TextureImporter:
  internalIDToNameTable: []
  externalObjects: {{}}
  serializedVersion: 13
  mipmaps:
    mipMapMode: 0
    enableMipMap: 0
    sRGBTexture: 1
    linearTexture: 0
    fadeOut: 0
    borderMipMap: 0
    mipMapsPreserveCoverage: 0
    alphaTestReferenceValue: 0.5
    mipMapFadeDistanceStart: 1
    mipMapFadeDistanceEnd: 3
  bumpmap:
    convertToNormalMap: 0
    externalNormalMap: 0
    heightScale: 0.25
    normalMapFilter: 0
    flipGreenChannel: 0
  isReadable: 0
  streamingMipmaps: 0
  streamingMipmapsPriority: 0
  vTOnly: 0
  ignoreMipmapLimit: 0
  grayScaleToAlpha: 0
  generateCubemap: 6
  cubemapConvolution: 0
  seamlessCubemap: 0
  textureFormat: 1
  maxTextureSize: 2048
  textureSettings:
    serializedVersion: 2
    filterMode: 1
    aniso: 1
    mipBias: 0
    wrapU: 1
    wrapV: 1
    wrapW: 1
  nPOTScale: 0
  lightmap: 0
  compressionQuality: 50
  spriteMode: 2
  spriteExtrude: 1
  spriteMeshType: 1
  alignment: 0
  spritePivot: {{x: 0.5, y: 0.5}}
  spritePixelsToUnits: 100
  spriteBorder: {{x: 0, y: 0, z: 0, w: 0}}
  spriteGenerateFallbackPhysicsShape: 1
  alphaUsage: 1
  alphaIsTransparency: 1
  spriteTessellationMethod: 0
  spriteTessellationDetail: -1
  spriteGeometrySubdivision: -1
  textureType: 0
  textureShape: 1
  singleChannelComponent: 0
  flipbookRows: 1
  flipbookColumns: 1
  maxTextureSizeSet: 0
  compressionQualitySet: 0
  textureFormatSet: 0
  ignorePngGamma: 0
  applyGammaDecoding: 0
  swizzle: 50462976
  cookieLightType: 0
  platformSettings:
  - serializedVersion: 4
    buildTarget: DefaultTexturePlatform
    maxTextureSize: 2048
    resizeAlgorithm: 0
    textureFormat: -1
    textureCompression: 0
    compressionQuality: 50
    crunchedCompression: 0
    allowsAlphaSplitting: 0
    overridden: 0
    ignorePlatformSupport: 0
    androidETC2FallbackOverride: 0
    forceMaximumCompressionQuality_BC6H_BC7: 0
  - serializedVersion: 4
    buildTarget: Standalone
    maxTextureSize: 2048
    resizeAlgorithm: 0
    textureFormat: -1
    textureCompression: 1
    compressionQuality: 50
    crunchedCompression: 0
    allowsAlphaSplitting: 0
    overridden: 0
    ignorePlatformSupport: 0
    androidETC2FallbackOverride: 0
    forceMaximumCompressionQuality_BC6H_BC7: 0
  - serializedVersion: 4
    buildTarget: WebGL
    maxTextureSize: 2048
    resizeAlgorithm: 0
    textureFormat: -1
    textureCompression: 1
    compressionQuality: 50
    crunchedCompression: 0
    allowsAlphaSplitting: 0
    overridden: 0
    ignorePlatformSupport: 0
    androidETC2FallbackOverride: 0
    forceMaximumCompressionQuality_BC6H_BC7: 0
  spriteSheet:
    serializedVersion: 2
    sprites: []
    outline: []
    customData: 
    physicsShape: []
    bones: []
    spriteID: 
    internalID: 0
    vertices: []
    indices: 
    edges: []
    weights: []
    secondaryTextures: []
    spriteCustomMetadata:
      entries: []
    nameFileIdTable: {{}}
  mipmapLimitGroupName: 
  pSDRemoveMatte: 0
  userData: 
  assetBundleName: 
  assetBundleVariant: 
"""


def ensure_meta(png_path: Path):
    """Create a Unity .meta file with a fresh GUID if one does not already exist."""
    meta_path = png_path.with_name(png_path.name + ".meta")
    if meta_path.exists():
        return False
    guid = uuid.uuid4().hex
    meta_path.write_text(META_TEMPLATE.format(guid=guid), encoding="utf8", newline="\r\n")
    return True


def load_master(masters_dir, meta, key):
    im = Image.open(masters_dir / f"{key}.png").convert("RGBA")
    bb = im.getbbox()
    if bb is None:
        raise RuntimeError(f"Empty master image: {key}")
    px, py = meta[key]["pivot_px"]
    cropped = im.crop(bb)
    return cropped, (px - bb[0], py - bb[1])


def make_big(masters_dir, meta, wid):
    spec = CATALOG[wid]
    master_key = f"{wid}_pair" if (spec.pair is not None and not spec.pair_ui) else wid
    crop, (px, py) = load_master(masters_dir, meta, master_key)
    W, H = 1800, 900
    canvas = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    span_w, span_h = spec.big_span
    pos_x, pos_y = spec.big_pos

    scale = min(span_w / crop.width, span_h / crop.height)
    nw = max(1, int(round(crop.width * scale)))
    nh = max(1, int(round(crop.height * scale)))
    resized = crop.resize((nw, nh), Image.LANCZOS)

    if spec.big_mode == "pivot":
        dx = int(round(pos_x - px * scale))
        dy = int(round(pos_y - py * scale))
    else:
        dx = int(round(pos_x - nw * 0.5))
        dy = int(round(pos_y - nh * 0.5))

    dx = max(24, min(W - nw - 24, dx))
    dy = max(24, min(H - nh - 24, dy))
    canvas.alpha_composite(resized, (dx, dy))
    return canvas


def make_diagonal(masters_dir, meta, wid, size, pad_frac=0.04):
    spec = CATALOG[wid]
    crop, _ = load_master(masters_dir, meta, wid)
    rotated = crop.rotate(spec.angle, resample=Image.BICUBIC, expand=True)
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


def paste_fit(sheet, im, box, crop_first=False, fixed_scale=None):
    x0, y0, x1, y1 = box
    if im is None:
        return
    src = im
    if crop_first:
        bb = src.getbbox()
        if bb:
            src = src.crop(bb)
    bw, bh = x1 - x0, y1 - y0
    if fixed_scale is not None:
        scale = min(fixed_scale, bw / src.width, bh / src.height)
    else:
        scale = min(bw / src.width, bh / src.height)
    nw = max(1, int(round(src.width * scale)))
    nh = max(1, int(round(src.height * scale)))
    resized = src.resize((nw, nh), Image.LANCZOS)
    sheet.alpha_composite(resized, (x0 + (bw - nw) // 2, y0 + (bh - nh) // 2))


def crop_white_bg(im, thresh=246):
    """Trim pure-white padding on owner reference PNGs so they compare cleanly at the same scale."""
    rgba = im.convert("RGBA")
    px = rgba.load()
    w, h = rgba.size
    x0, y0, x1, y1 = w, h, 0, 0
    for y in range(h):
        for x in range(w):
            r, g, b, a = px[x, y]
            if a > 16 and not (r >= thresh and g >= thresh and b >= thresh):
                if x < x0: x0 = x
                if y < y0: y0 = y
                if x + 1 > x1: x1 = x + 1
                if y + 1 > y1: y1 = y + 1
    return rgba.crop((x0, y0, x1, y1)) if x1 > x0 and y1 > y0 else rgba


# Default two Phase-1 neighbours per weapon for the review contact sheet
ROW_NEIGHBORS = {
    "kannuki":  ("tsubame", "kagetsu"),
    "hibari":   ("kagetsu", "mumei"),
    "tetsugan": ("onikiri", "iwakudaki"),
    "yamaneko": ("tsubame", "yamigama"),
    "shiranui": ("mizuchi", "nichirin"),
    "kurokiba": ("onikiri", "iwakudaki"),
    "nisshoku": ("tsubame", "yamigama"),
    "ryujin":   ("mizuchi", "nichirin"),
    "tenkai":   ("onikiri", "iwakudaki"),
}


def build_review_sheet(out_dir: Path, weapons, default_neighbors, sheet_path: Path):
    """Review contact sheet: each new weapon beside the owner's picture and two of today's weapons at the exact same Armory tile & big_w scale."""
    col_w = [260, 320, 260, 320, 320, 320]
    headers = [
        "OWNER REF",
        "NEW ui_w (tile scale)",
        "NEW icon_w / 1:1 tile",
        "NEW big_w (1800x900)",
        "TODAY NEIGHBOUR 1 (tile / big_w)",
        "TODAY NEIGHBOUR 2 (tile / big_w)",
    ]
    row_h = 376
    head_h = 40
    W = sum(col_w)
    H = head_h + row_h * len(weapons)
    sheet = Image.new("RGBA", (W, H), (54, 58, 68, 255))
    draw = ImageDraw.Draw(sheet)

    x = 0
    for cw, h in zip(col_w, headers):
        draw.rectangle([x, 0, x + cw - 1, head_h - 1], fill=(32, 35, 42, 255))
        draw.text((x + 10, 12), h, fill=(255, 224, 130, 255))
        x += cw

    # Uniform 96:58 Armory-tile fit box (276x167 inside 296x180) so weapons of different PNG resolutions compare at identical in-game display scale
    big_scale = 296.0 / 1800.0  # 1800x900 -> 296x148 at identical scale across new and today's weapons

    for r, wid in enumerate(weapons):
        spec = CATALOG[wid]
        n1, n2 = ROW_NEIGHBORS.get(wid, tuple(default_neighbors))
        y = head_h + r * row_h
        bg = (64, 68, 78, 255) if r % 2 == 0 else (54, 58, 68, 255)
        draw.rectangle([0, y, W - 1, y + row_h - 1], fill=bg)
        draw.line([0, y, W - 1, y], fill=(95, 100, 112, 255))

        ref_im = None
        if spec.ref and (REF_DIR / spec.ref).exists():
            ref_im = crop_white_bg(Image.open(REF_DIR / spec.ref))
        new_ui = Image.open(out_dir / f"ui_w_{wid}.png").convert("RGBA")
        new_icon = Image.open(out_dir / f"icon_w_{wid}.png").convert("RGBA")
        new_big = Image.open(out_dir / f"big_w_{wid}.png").convert("RGBA")

        x = 0
        # Col 0: Owner ref (on white card for crisp contrast, matching ref)
        cw = col_w[0]
        draw.rectangle([x + 10, y + 28, x + cw - 10, y + row_h - 12], fill=(245, 244, 240, 255))
        paste_fit(sheet, ref_im, (x + 16, y + 34, x + cw - 16, y + row_h - 18))
        draw.text((x + 10, y + 8), f"{wid.upper()} ({spec.ref or 'no ref'})", fill=(255, 224, 130, 255))
        x += cw

        # Col 1: NEW ui_w (fitted into exact 276x167 Armory-tile aspect box, same as neighbours)
        cw = col_w[1]
        draw.line([x, y, x, y + row_h - 1], fill=(84, 88, 98, 255))
        draw.rectangle([x + 12, y + 28, x + 308, y + 208], fill=(40, 42, 50, 255), outline=(120, 106, 72, 255))
        paste_fit(sheet, new_ui, (x + 22, y + 35, x + 298, y + 202))
        # Lower half: ui_w on light card to check ink edges & alpha cleanliness
        draw.rectangle([x + 12, y + 216, x + 308, y + row_h - 12], fill=(235, 234, 230, 255))
        paste_fit(sheet, new_ui, (x + 20, y + 222, x + 300, y + row_h - 18))
        draw.text((x + 10, y + 8), f"ui_w_{wid} {new_ui.size[0]}x{new_ui.size[1]}", fill=(220, 226, 236, 255))
        x += cw

        # Col 2: NEW icon_w + simulated 1:1 Armory tile (96x58 weapon inside 127x110 card)
        cw = col_w[2]
        draw.line([x, y, x, y + row_h - 1], fill=(84, 88, 98, 255))
        draw.rectangle([x + 10, y + 28, x + cw - 10, y + 208], fill=(40, 42, 50, 255), outline=(120, 106, 72, 255))
        paste_fit(sheet, new_icon, (x + 14, y + 32, x + cw - 14, y + 204), fixed_scale=0.76)
        tx, ty = x + (cw - 127) // 2, y + 236
        draw.rectangle([tx, ty, tx + 127, ty + 110], fill=(22, 22, 28, 255), outline=(180, 150, 90, 255))
        paste_fit(sheet, new_ui, (tx + 15, ty + 10, tx + 111, ty + 68))
        draw.text((tx + 24, ty + 84), wid.upper(), fill=(235, 225, 200, 255))
        draw.text((x + 10, y + 8), f"icon_w_{wid} {new_icon.size[0]}x{new_icon.size[1]}", fill=(220, 226, 236, 255))
        x += cw

        # Col 3: NEW big_w (exact 1800x900 canvas box at identical scale + zoomed crop below)
        cw = col_w[3]
        draw.line([x, y, x, y + row_h - 1], fill=(84, 88, 98, 255))
        draw.rectangle([x + 12, y + 28, x + 308, y + 176], fill=(34, 36, 44, 255), outline=(160, 130, 80, 255))
        paste_fit(sheet, new_big, (x + 12, y + 28, x + 308, y + 176), fixed_scale=big_scale)
        draw.rectangle([x + 12, y + 216, x + 308, y + row_h - 12], fill=(44, 46, 54, 255))
        paste_fit(sheet, new_big, (x + 18, y + 220, x + 302, y + row_h - 16), crop_first=True)
        draw.text((x + 10, y + 8), f"big_w_{wid} {new_big.size[0]}x{new_big.size[1]}", fill=(220, 226, 236, 255))
        x += cw

        # Cols 4 & 5: Today's two neighbours at the EXACT same tile box (276x167) and big_scale (296x148)
        for nid in (n1, n2):
            cw = col_w[4]
            draw.line([x, y, x, y + row_h - 1], fill=(84, 88, 98, 255))
            n_ui = Image.open(out_dir / f"ui_w_{nid}.png").convert("RGBA")
            n_big = Image.open(out_dir / f"big_w_{nid}.png").convert("RGBA")
            draw.rectangle([x + 12, y + 28, x + 308, y + 208], fill=(40, 42, 50, 255), outline=(120, 106, 72, 255))
            paste_fit(sheet, n_ui, (x + 22, y + 35, x + 298, y + 202))
            draw.rectangle([x + 12, y + 216, x + 308, y + row_h - 12], fill=(34, 36, 44, 255), outline=(160, 130, 80, 255))
            paste_fit(sheet, n_big, (x + 12, y + 216, x + 308, y + row_h - 12), fixed_scale=big_scale)
            draw.text((x + 10, y + 8), f"{nid} ui:{n_ui.size[0]}x{n_ui.size[1]}", fill=(180, 210, 240, 255))
            x += cw

    sheet_path.parent.mkdir(parents=True, exist_ok=True)
    sheet.save(sheet_path)
    print(f"[compose_art] Saved review contact sheet -> {sheet_path} ({sheet.size[0]}x{sheet.size[1]})")


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--masters", required=True)
    ap.add_argument("--out", default=str(UI_IMG))
    ap.add_argument("--weapons", nargs="*", default=list(PHASE1_WEAPONS))
    ap.add_argument("--review", default=None, help="Path for review contact sheet beside owner ref & today's weapons")
    ap.add_argument("--review-weapons", nargs="*", default=None, help="Weapons to include as rows on the review sheet (defaults to --weapons)")
    ap.add_argument("--neighbors", nargs=2, default=["tsubame", "kagetsu"], help="Fallback two existing weapons to compare against")
    ns = ap.parse_args()

    masters_dir = Path(ns.masters)
    out_dir = Path(ns.out)
    out_dir.mkdir(parents=True, exist_ok=True)
    meta = json.loads((masters_dir / "masters.json").read_text(encoding="utf8"))

    for wid in ns.weapons:
        spec = CATALOG[wid]
        big_path = out_dir / f"big_w_{wid}.png"
        ui_path = out_dir / f"ui_w_{wid}.png"
        icon_path = out_dir / f"icon_w_{wid}.png"

        make_big(masters_dir, meta, wid).save(big_path)
        make_diagonal(masters_dir, meta, wid, spec.ui_size).save(ui_path)
        make_diagonal(masters_dir, meta, wid, spec.icon_size).save(icon_path)

        m_big = ensure_meta(big_path)
        m_ui = ensure_meta(ui_path)
        m_icon = ensure_meta(icon_path)
        metas_made = [n for n, made in (("big", m_big), ("ui", m_ui), ("icon", m_icon)) if made]
        meta_note = f" (+meta: {','.join(metas_made)})" if metas_made else ""
        print(f"[compose_art] Wrote big_w_{wid} (1800x900), ui_w_{wid} ({spec.ui_size[0]}x{spec.ui_size[1]}), icon_w_{wid} ({spec.icon_size[0]}x{spec.icon_size[1]}){meta_note}")

    if ns.review:
        build_review_sheet(out_dir, ns.review_weapons or ns.weapons, ns.neighbors, Path(ns.review))


if __name__ == "__main__":
    main()
