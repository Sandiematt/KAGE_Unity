"""Slice Akari's parts sheet into clean transparent PNG layers (Phase 0 of the PSB rig, docs in layers.json).

    python Tools/akari_psb/slice_layers.py [--debug DIR]

Reads Tools/akari_psb/akari_parts_sheet.png (21 painted pieces on #FFFFFF, the character facing left) and writes one tight,
straight-alpha PNG per layer into Tools/akari_psb/layers/, plus layers/manifest.json (each layer's crop box on the sheet).

The white is taken out by unmixing, not by a threshold: every edge pixel is solved as a blend of its nearest dark ink and white
(I = a*F + (1-a)*W), its colour replaced by that ink (so no light fringe survives on the dark outline), and the colour bled out
under the transparent pixels so bilinear sampling never pulls white or black in. The bracelet's glow is unmixed against its own
magenta, so it stays a soft translucent glow rather than a pink cloud.

Multi-segment pieces are cut where the spec says (the far forearm below its elbow circle, the near shin guard below the knee,
the near boot above its ankle cuff, the far thigh and shin either side of the knee circle) and each cut end gets a rounded,
outlined joint cap, so a joint that turns never shows a square stump. The far sleeve drape and the far open hand are derived
from the near ones (darker and cooler, as the rest of the far side is painted).
"""
import argparse
import json
import os
import sys

import numpy as np
from PIL import Image
from scipy import ndimage as ndi

HERE = os.path.dirname(os.path.abspath(__file__))
SHEET = os.path.join(HERE, "akari_parts_sheet.png")
OUT = os.path.join(HERE, "layers")

TOP = ["Head", "Hair_Back", "Torso_Full", "Pauldron_Capelet", "Dress_Skirt", "Coat_Back", "Scarf"]
BOTTOM = ["Arm_Near_Upper", "Arm_Near_Fore", "SleeveDrape_Near", "Hand_Near_Grip", "Hand_Near_Open", "Arm_Far_Upper",
          "Arm_Far_Fore", "Hand_Far_Grip", "Leg_Near_Upper", "Leg_Near_Lower", "Boot_Near", "Leg_Far_Upper", "Leg_Far_Lower",
          "Boot_Far"]
# the far side of her body is painted cooler and lighter (dusk violet); the derived far pieces take the same turn
DUSK = np.array([64, 38, 63], np.float32)


def load():
    return np.asarray(Image.open(SHEET).convert("RGB")).astype(np.float32)


def ink(rgb):
    """How far a pixel is from the white paper: 0 (white) .. 255 (a fully saturated or black channel)."""
    return 255.0 - rgb.min(axis=2)


def fill_small_holes(mask, d):
    """Fills holes in a piece's mask that are paint (light highlights ringed by ink), never real gaps of white paper."""
    holes, n = ndi.label(~mask)
    out = mask.copy()
    border = set(np.unique(np.concatenate([holes[0], holes[-1], holes[:, 0], holes[:, -1]])))
    for i in range(1, n + 1):
        if i in border:
            continue
        region = holes == i
        area = region.sum()
        # paper showing through a ribbon loop or between two locks reaches pure white somewhere; a painted highlight is tinted
        # (a glint of a pixel or three stays paint either way)
        if area < 4 or d[region].min() > 12.0:
            out |= region
    return out


def components(rgb):
    """The sheet's pieces as pixel masks, grouped into the top row (7) and bottom row (14), left to right."""
    d = ink(rgb)
    solid = d > 24
    grouped, n = ndi.label(ndi.binary_dilation(solid, iterations=4))
    sizes = ndi.sum(np.ones_like(d), grouped, index=range(1, n + 1))
    boxes = ndi.find_objects(grouped)
    big = [i + 1 for i in range(n) if sizes[i] > 900]
    small = [i + 1 for i in range(n) if sizes[i] <= 900]
    # stray specks join the nearest big piece (a tassel bead, a kanzashi tip)
    centres = {i: ((boxes[i - 1][0].start + boxes[i - 1][0].stop) / 2, (boxes[i - 1][1].start + boxes[i - 1][1].stop) / 2) for i in range(1, n + 1)}
    owner = {i: i for i in big}
    for s in small:
        cy, cx = centres[s]
        best = min(big, key=lambda b: (max(0, boxes[b - 1][0].start - cy, cy - boxes[b - 1][0].stop) ** 2
                                       + max(0, boxes[b - 1][1].start - cx, cx - boxes[b - 1][1].stop) ** 2))
        dist = (max(0, boxes[best - 1][0].start - cy, cy - boxes[best - 1][0].stop) ** 2
                + max(0, boxes[best - 1][1].start - cx, cx - boxes[best - 1][1].stop) ** 2) ** .5
        if dist < 40:
            owner[s] = best
    pieces = {}
    for i, o in owner.items():
        pieces.setdefault(o, np.zeros(d.shape, bool))
        pieces[o] |= (grouped == i)
    masks = []
    for o, m in pieces.items():
        ys, xs = np.nonzero(m)
        masks.append((ys.mean(), xs.min(), m))
    top = sorted([p for p in masks if p[0] < 395], key=lambda p: p[1])
    bottom = sorted([p for p in masks if p[0] >= 395], key=lambda p: p[1])
    if len(top) != len(TOP) or len(bottom) != len(BOTTOM):
        raise SystemExit(f"expected {len(TOP)} + {len(BOTTOM)} pieces, found {len(top)} + {len(bottom)}")
    return [m for _, _, m in top], [m for _, _, m in bottom]


def matte(rgb, region, glow=None):
    """
    Straight-alpha RGBA for the pixels of one piece (region: its dilated pixels on the sheet).
    Solid paint keeps its own colour; every pixel on the rim is unmixed from white against the darkest ink beside it.
    glow: an RGB the soft glow is unmixed against instead (the bracelet), for the light saturated pixels near it.
    """
    d = ink(rgb)
    solid = fill_small_holes((d > 30) & region, d)
    # paper reaching into the paint as a light grey sliver (the narrowing gap between two locks) is still paper: grow the
    # outside and every paper hole through connected light, unsaturated pixels (gold trim and pink petals are saturated)
    sat = rgb.max(axis=2) - rgb.min(axis=2)
    paperish = (rgb.min(axis=2) >= 140) & (sat <= 45)
    solid &= ~ndi.binary_propagation(~solid, mask=~solid | paperish)
    inside = ndi.distance_transform_edt(solid)
    outside = ndi.distance_transform_edt(~solid)
    rim = ((inside > 0) & (inside <= 2.5)) | ((outside > 0) & (outside <= 2.5) & region & (d > 2.0))
    # the darkest ink within a few pixels: the outline the anti-aliased rim was painted from
    dark = ndi.maximum_filter(np.where(solid, d, -1.0), size=7)
    h, w = d.shape
    rgba = np.zeros((h, w, 4), np.float32)
    rgba[..., :3] = rgb
    rgba[..., 3] = np.where(solid, 1.0, 0.0)
    ys, xs = np.nonzero(rim)
    white = np.array([255.0, 255.0, 255.0], np.float32)
    # F for each rim pixel: the colour of the darkest solid pixel in its 7x7 neighbourhood
    pad = 3
    for y, x in zip(ys, xs):
        y0, y1, x0, x1 = max(0, y - pad), min(h, y + pad + 1), max(0, x - pad), min(w, x + pad + 1)
        win = d[y0:y1, x0:x1] * solid[y0:y1, x0:x1]
        k = np.unravel_index(np.argmax(win), win.shape)
        F = rgb[y0 + k[0], x0 + k[1]]
        wf = white - F
        den = float(wf @ wf)
        I = rgb[y, x]
        if den < 900.0:  # light paint touching the paper with no outline: keep it, fading only what is near white
            a = min(1.0, d[y, x] / 30.0)
            rgba[y, x, :3] = I
        else:
            a = float(np.clip((white - I) @ wf / den, 0.0, 1.0))
            # a fully covered rim pixel keeps its own colour; a partial one takes the ink it was blended from
            rgba[y, x, :3] = I if a > .97 else F
        rgba[y, x, 3] = a
    if glow is not None:
        g = np.asarray(glow, np.float32)
        sat = rgb.max(axis=2) - rgb.min(axis=2)
        near = ndi.distance_transform_edt(~(sat > 140)) < 16
        # the hand itself (dark paint and everything it rings, the gem included) stays solid: only the light spill outside it glows
        body = ndi.binary_fill_holes(ndi.binary_closing((d > 140) & region, iterations=2))
        halo = near & region & (sat > 12) & (rgb.min(axis=2) > 90) & ~ndi.binary_erosion(body, iterations=1)
        wf = white - g
        den = float(wf @ wf)
        a = np.clip(((white - rgb) @ wf) / den, 0.0, 1.0)
        rgba[halo, 3] = a[halo]
        rgba[halo, :3] = g
    return rgba


def bleed(rgba, steps=6):
    """Spreads the edge colours out under the transparent pixels (premultiplied-safe sampling: no white or black creeps in)."""
    a = rgba[..., 3]
    known = a > 0.02
    if not known.any():
        return rgba
    idx = ndi.distance_transform_edt(~known, return_distances=False, return_indices=True)
    out = rgba.copy()
    out[..., :3] = rgba[idx[0], idx[1], :3]
    return out


def tight(rgba, pad=3):
    ys, xs = np.nonzero(rgba[..., 3] > 0.004)
    y0, y1, x0, x1 = max(0, ys.min() - pad), ys.max() + pad + 1, max(0, xs.min() - pad), xs.max() + pad + 1
    return rgba[y0:y1, x0:x1].copy(), (int(x0), int(y0))


def extract(rgb, mask, glow=None):
    region = ndi.binary_dilation(mask, iterations=4)
    ys, xs = np.nonzero(region)
    y0, y1, x0, x1 = max(0, ys.min() - 6), ys.max() + 7, max(0, xs.min() - 6), xs.max() + 7
    sub = matte(rgb[y0:y1, x0:x1], region[y0:y1, x0:x1], glow)
    sub[~region[y0:y1, x0:x1], 3] = 0.0
    crop, (cx, cy) = tight(sub)
    return crop, (x0 + cx, y0 + cy)


# ----------------------------------------------------------------------------------------------------- cuts and caps
def span(rgba, row):
    """The limb's painted columns on one row: (left, right) of its alpha > .5 run, widest run kept."""
    on = rgba[row, :, 3] > .5
    runs, n = ndi.label(on)
    if n == 0:
        raise ValueError(f"nothing painted on row {row}")
    best = max(range(1, n + 1), key=lambda i: (runs == i).sum())
    xs = np.nonzero(runs == best)[0]
    return int(xs.min()), int(xs.max())


def cut(rgba, keep, at, cap=True, squash=.85, cap_outline=True):
    """
    Cuts a piece on row `at` (keep 'below' or 'above' it) and caps the cut with a rounded end: the limb's fill on that row continued
    as a half-ellipse (width of the limb, height `squash` x half its width). Under-pieces keep a full dark outline around the cap so
    the bent joint's outer silhouette stays crisp; over-pieces keep the outline only along the shaft sides and fade it away across
    the crown so the cap melts seamlessly into the limb underneath instead of drawing a doll-joint seam.
    """
    h, w = rgba.shape[:2]
    left, right = span(rgba, at)
    width = right - left + 1
    radius_x = width / 2.0
    radius_y = radius_x * squash
    centre = (left + right) / 2.0
    # the fill: the median of the solid interior on the cut row (away from the outline); the outline: its darkest pixels
    row = rgba[at, left:right + 1, :3]
    margin = max(2, width // 6)
    interior = row[margin:width - margin] if width > 2 * margin + 2 else row
    fill = np.median(interior, axis=0)
    lum = row.mean(axis=1)
    ring = row[np.argsort(lum)[:max(2, width // 8)]].mean(axis=0)
    extra = int(np.ceil(radius_y)) + 3
    if keep == "below":
        body = rgba[at:].copy()
        out = np.zeros((body.shape[0] + extra, w, 4), np.float32)
        out[extra:] = body
        base = extra  # the cut row in out
        direction = -1
    else:
        body = rgba[:at + 1].copy()
        out = np.zeros((body.shape[0] + extra, w, 4), np.float32)
        out[:body.shape[0]] = body
        base = body.shape[0] - 1
        direction = 1
    yy, xx = np.mgrid[0:out.shape[0], 0:w].astype(np.float32)
    dy = (yy - base) * direction  # > 0 beyond the cut
    nx = (xx + .5 - (centre + .5)) / radius_x
    ny = dy / max(radius_y, 1.0)
    r = np.sqrt(nx * nx + ny * ny)
    beyond = dy > 0
    # analytic coverage of the ellipse edge in pixels (about one pixel of anti-aliasing)
    edge_px = (1.0 - r) * min(radius_x, max(radius_y, 1.5))
    cover = np.clip(edge_px + .5, 0.0, 1.0)
    outline_w = max(1.6, min(3.0, width / 18.0))
    is_ring = np.clip(outline_w - edge_px + .5, 0.0, 1.0)
    if not cap_outline:
        # keep the side contour near the cut row, fade out across the interior crown so no dark line cuts across the limb
        side_keep = np.clip((np.abs(nx) - 0.72) / 0.22, 0.0, 1.0) * np.clip(1.0 - ny / 0.55, 0.0, 1.0)
        is_ring = is_ring * side_keep
    cap_rgb = fill[None, None, :] * (1 - is_ring[..., None]) + ring[None, None, :] * is_ring[..., None]
    a = np.where(beyond, cover, 0.0)
    # composite the cap under nothing (it only lies beyond the cut, where the cut piece is empty)
    m = beyond & (a > 0)
    out[m, :3] = cap_rgb[m]
    out[m, 3] = a[m]
    return out


# --------------------------------------------------------------------------------------------- refinement passes
def clean_torso_armhole(rgba):
    """Paints out the bright pink hollow-mannequin armhole oval on the side of Torso_Full while preserving outer outlines & collar."""
    out = rgba.copy()
    h, w = out.shape[:2]
    yy, xx = np.mgrid[0:h, 0:w]
    solid = out[..., 3] > 0.5
    inside = ndi.distance_transform_edt(solid)
    # right-side armhole oval (below the mandarin collar at y < 36, above the waist sash at y > 128)
    zone = solid & (inside > 2.8) & (xx >= 78) & (yy >= 36) & (yy <= 126)
    r, g, b = out[..., 0], out[..., 1], out[..., 2]
    pink = zone & ((r > 46.0) | ((r - g) > 26.0))
    if pink.any():
        mask = ndi.binary_dilation(pink, iterations=2) & zone
        # smooth bodice shadow matching the surrounding dark plum-obsidian velvet
        fill = np.array([29.0, 5.0, 12.0], np.float32)
        blend = ndi.gaussian_filter(mask.astype(np.float32), sigma=1.2)
        blend = np.clip(blend * 1.4, 0.0, 1.0) * zone
        out[..., :3] = out[..., :3] * (1.0 - blend[..., None]) + fill[None, None, :] * blend[..., None]
    return out


def clean_far_elbow_ring(rgba):
    """Removes the interior black ball-joint circle drawn across the elbow of Arm_Far_Upper while keeping its outer silhouette outline."""
    out = rgba.copy()
    h, w = out.shape[:2]
    yy, _ = np.mgrid[0:h, 0:w]
    solid = out[..., 3] > 0.5
    inside = ndi.distance_transform_edt(solid)
    lum = out[..., :3].mean(axis=2)
    zone = solid & (inside > 3.2) & (yy >= 108) & (yy <= 148)
    ring = zone & (lum < 48.0)
    if ring.any():
        # sample the clean limb fill just above the elbow circle
        ref_mask = solid & (inside > 4.0) & (yy >= 75) & (yy <= 105) & (lum >= 45.0)
        fill = np.median(out[ref_mask, :3], axis=0) if ref_mask.any() else np.array([84.0, 38.0, 53.0], np.float32)
        mask = ndi.binary_dilation(ring, iterations=2) & zone
        blend = np.clip(ndi.gaussian_filter(mask.astype(np.float32), sigma=1.1) * 1.5, 0.0, 1.0) * zone
        out[..., :3] = out[..., :3] * (1.0 - blend[..., None]) + fill[None, None, :] * blend[..., None]
    return out


def clean_near_shoulder_socket(rgba):
    """Softens the bright oval shoulder-socket highlight at the top of Arm_Near_Upper into continuous velvety obsidian sleeve."""
    out = rgba.copy()
    h, w = out.shape[:2]
    yy, _ = np.mgrid[0:h, 0:w]
    solid = out[..., 3] > 0.5
    inside = ndi.distance_transform_edt(solid)
    zone = solid & (inside > 2.5) & (yy <= 52)
    fill = np.array([22.0, 4.0, 7.0], np.float32)
    fade = np.clip((52.0 - yy) / 28.0, 0.0, 1.0) * zone
    # only tone down the lighter purple socket patch (keep dark creases)
    bright = np.clip((out[..., 0] - 26.0) / 25.0, 0.0, 1.0)
    w_blend = fade * bright * 0.85
    out[..., :3] = out[..., :3] * (1.0 - w_blend[..., None]) + fill[None, None, :] * w_blend[..., None]
    return out


def soften_top_cap_outline(rgba, rows=26, target_fill=None):
    """Removes the dark outline across the top rounded cap of an overlapping forearm so it fuses seamlessly with the upper arm."""
    out = rgba.copy()
    h, w = out.shape[:2]
    yy, xx = np.mgrid[0:h, 0:w]
    solid = out[..., 3] > 0.4
    if not solid.any():
        return out
    ys, xs = np.nonzero(solid)
    y0 = int(ys.min())
    # find limb width near the base of the cap
    ref_row = min(h - 1, y0 + rows)
    try:
        l, r = span(out, ref_row)
    except ValueError:
        l, r = int(xs.min()), int(xs.max())
    cx = (l + r) * 0.5
    rx = max(1.0, (r - l) * 0.5)
    if target_fill is None:
        interior = solid & (yy >= y0 + 8) & (yy <= y0 + rows + 6) & (np.abs(xx - cx) < rx * 0.55)
        target_fill = np.median(out[interior, :3], axis=0) if interior.any() else np.array([21.0, 4.0, 6.0], np.float32)
    # crown region: top rows, away from the lower left/right shaft edges
    ny = np.clip((y0 + rows - yy) / float(rows), 0.0, 1.0)
    nx = np.abs(xx - cx) / rx
    crown = solid & (yy <= y0 + rows) & ((nx < 0.78) | (ny > 0.45))
    # replace dark rim pixels on the top crown with the clean sleeve fill
    lum = out[..., :3].mean(axis=2)
    rim = crown & (lum < 32.0)
    w_blend = np.clip(ny * 1.4, 0.0, 1.0) * (1.0 - np.clip((nx - 0.65) / 0.35, 0.0, 1.0) * np.clip(1.0 - ny * 1.6, 0.0, 1.0))
    w_blend = np.where(crown, w_blend, 0.0)
    # blend darker outline pixels smoothly into sleeve fill
    out[..., :3] = out[..., :3] * (1.0 - w_blend[..., None] * 0.85) + target_fill[None, None, :] * (w_blend[..., None] * 0.85)
    # gently feather the very top 2px alpha edge of the crown so it melts into the upper sleeve
    edge_dist = ndi.distance_transform_edt(solid)
    top_edge = (yy <= y0 + 6) & (edge_dist <= 2.0) & (nx < 0.82)
    out[top_edge, 3] *= 0.85
    return out


def fix_far_hand_cuff(rgba):
    """Tones down the harsh neon-magenta wrist band on Hand_Far_Grip into deep wine-crimson matching Arm_Far_Fore."""
    out = rgba.copy()
    h, w = out.shape[:2]
    yy, _ = np.mgrid[0:h, 0:w]
    r, g, b, a = out[..., 0], out[..., 1], out[..., 2], out[..., 3]
    neon = (a > 0.1) & (yy >= 88) & (r > 120.0) & (b > 110.0) & (g < 85.0)
    if neon.any():
        # preserve shading luminance while shifting neon magenta into deep wine-crimson
        lum = np.clip((r * 0.3 + g * 0.5 + b * 0.2) / 140.0, 0.45, 1.25)
        wine = np.stack([105.0 * lum, 18.0 * lum, 54.0 * lum], axis=-1)
        blend = ndi.gaussian_filter(neon.astype(np.float32), sigma=0.8)
        blend = np.clip(blend * 1.3, 0.0, 1.0) * (a > 0.05)
        out[..., :3] = out[..., :3] * (1.0 - blend[..., None]) + np.clip(wine, 0.0, 255.0) * blend[..., None]
    return out


def harmonize_far_limb(rgba):
    """
    Deepens the raw far-side pieces from flat dusty-brown (~[85,38,52]) into rich velvety dusk-plum (~[42,15,29]) matching
    Hand_Far_Open and Torso_Full, adding subtle cylindrical shading while preserving gold/crimson trim in the far palette.
    """
    out = rgba.copy()
    h, w = out.shape[:2]
    solid = out[..., 3] > 0.05
    if not solid.any():
        return out
    r, g, b = out[..., 0], out[..., 1], out[..., 2]
    sat = out[..., :3].max(axis=2) - out[..., :3].min(axis=2)
    lum = out[..., :3].mean(axis=2)
    # detect the flat dusty-plum limb fill (exclude jet-black outlines and bright gold/magenta accents)
    is_trim = (r > 125.0) & (sat > 42.0)
    is_outline = lum < 24.0
    is_limb = solid & ~is_trim & ~is_outline

    # subtle horizontal cylindrical shading (lit slightly on the front/left edge in art space, deeper on the back/right)
    ys, xs = np.nonzero(solid)
    x0, x1 = float(xs.min()), float(xs.max())
    xx = np.broadcast_to(np.arange(w, dtype=np.float32)[None, :], (h, w))
    u = np.clip((xx - x0) / max(1.0, x1 - x0), 0.0, 1.0)
    shade_curve = 1.14 - 0.30 * u  # subtle 3D form from front highlight to back shadow

    # map dusty-plum ~[85,38,52] -> velvety deep dusk-plum ~[44,16,30]
    deep = np.stack([
        np.clip(r * 0.50 * shade_curve + 2.0, 0.0, 255.0),
        np.clip(g * 0.40 * shade_curve + 1.0, 0.0, 255.0),
        np.clip(b * 0.55 * shade_curve + 2.0, 0.0, 255.0),
    ], axis=-1)
    # soften trim slightly so far-side gold & cuffs sit naturally behind her torso
    trim_dim = np.stack([
        np.clip(r * 0.78 + 8.0, 0.0, 255.0),
        np.clip(g * 0.72 + 4.0, 0.0, 255.0),
        np.clip(b * 0.82 + 10.0, 0.0, 255.0),
    ], axis=-1)

    m_limb = ndi.gaussian_filter(is_limb.astype(np.float32), sigma=0.7) * solid
    m_trim = ndi.gaussian_filter(is_trim.astype(np.float32), sigma=0.7) * solid
    tot = np.maximum(1.0, m_limb + m_trim)
    m_limb /= tot
    m_trim /= tot
    keep = 1.0 - m_limb - m_trim
    out[..., :3] = out[..., :3] * keep[..., None] + deep * m_limb[..., None] + trim_dim * m_trim[..., None]
    return out


def trim_skirt_top_knot(rgba, top_rows=28):
    """Smoothly trims the protruding top bow petals on Dress_Skirt so only Torso_Full's sash & bow read cleanly at the waist."""
    out = rgba.copy()
    h = out.shape[0]
    # fade out alpha smoothly in the top band that pokes up behind Torso_Full's waist sash
    for y in range(min(top_rows, h)):
        t = np.clip((y - 10) / max(1.0, float(top_rows - 10)), 0.0, 1.0)
        out[y, :, 3] *= t
    return out


def harmonize_scarf(rgba):
    """Slightly deepens Scarf's hot-pink fill into wine-crimson so it reads as part of her coat/obi palette."""
    out = rgba.copy()
    m = out[..., 3] > 0.05
    out[m, 0] = np.clip(out[m, 0] * 0.80, 0.0, 255.0)
    out[m, 1] = np.clip(out[m, 1] * 0.75, 0.0, 255.0)
    out[m, 2] = np.clip(out[m, 2] * 0.82, 0.0, 255.0)
    return out


# the eye's box on the Head slice (slice pixels: x0, y0, x1, y1)
EYE_BOX = (28, 95, 55, 116)


def eye_glow(rgba):
    """The head slice's glowing eye alone (its white and magenta iris), soft-edged, on a transparent slice of the same size."""
    out = np.zeros_like(rgba)
    x0, y0, x1, y1 = EYE_BOX
    sub = rgba[y0:y1, x0:x1].astype(np.float32)
    r, g, b, a = sub[..., 0], sub[..., 1], sub[..., 2], sub[..., 3]
    lit = np.clip((np.minimum(r, b) - 105.0) / 60.0, 0.0, 1.0) * np.clip(((r + b) * .5 - g + 10.0) / 50.0, 0.0, 1.0)
    out[y0:y1, x0:x1, :3] = rgba[y0:y1, x0:x1, :3]
    out[y0:y1, x0:x1, 3] = np.round(lit * a).astype(rgba.dtype)
    return out


def tint_far(rgba, darken=.62, dusk=.40):
    """The far side's paint: greyed a quarter, dimmed and cooled toward dusk violet (as AkariArt.Far does for the old cut)."""
    rgb = rgba[..., :3]
    grey = rgb @ np.array([.299, .587, .114], np.float32)
    shade = (grey[..., None] * .25 + rgb * .75) * darken + DUSK * dusk
    out = rgba.copy()
    out[..., :3] = np.clip(shade, 0, 255)
    return out


def save(rgba, path):
    img = np.clip(np.round(rgba * np.array([1, 1, 1, 255], np.float32)), 0, 255).astype(np.uint8)
    Image.fromarray(img, "RGBA").save(path, optimize=True)


# rows are in each raw piece's own crop (measured on the raw slices, see --debug)
# (source piece, keep, squash, cap_outline)
CUTS = {
    "Arm_Far_Fore": ("Arm_Far_Fore", "below", .85, False),
    "Leg_Near_Lower": ("Leg_Near_Lower", "below", .85, False),
    "Boot_Near": ("Boot_Near", "below", .18, False),
    "Leg_Far_Upper": ("Leg_Far_Upper", "above", .85, True),
    "Leg_Far_Lower": ("Leg_Far_Lower", "below", .85, False),
}

RAW_FAR_LAYERS = ("Arm_Far_Upper", "Arm_Far_Fore", "Leg_Far_Upper", "Leg_Far_Lower", "Boot_Far")


def trim_hand_grip(rgba, cut_row=66):
    """
    Removes the extra wrist-stump and glowing diamond bracelet below the fist on Hand_Near_Grip so the closed fist
    emerges directly from Arm_Near_Fore's crimson-gold bracer cuff and cleanly grips the war fan.
    """
    # cut keeping the fist above `cut_row`, with a compact borderless rounded wrist cap that tucks inside the bracer
    piece = cut(rgba, "above", cut_row, squash=.35, cap_outline=False)
    # remove any translucent pink halo spill from the old bracelet around the cut edge / lower palm
    h, w = piece.shape[:2]
    yy, _ = np.mgrid[0:h, 0:w]
    r, g, b, a = piece[..., 0], piece[..., 1], piece[..., 2], piece[..., 3]
    halo = (yy >= 42) & (a < 0.88) & (r > 110.0) & (b > 100.0) & (g < 120.0)
    piece[halo, 3] = 0.0
    # also paint out any bright pink bracelet top tip remaining inside the lower palm (yy >= 54)
    inside_pink = (piece[..., 3] > 0.3) & (yy >= 54) & (r > 55.0) & ((r - g) > 35.0)
    if inside_pink.any():
        glove = np.array([22.0, 2.0, 6.0], np.float32)
        blend = np.clip(ndi.gaussian_filter(inside_pink.astype(np.float32), sigma=1.0) * 1.6, 0.0, 1.0) * (piece[..., 3] > 0.2)
        piece[..., :3] = piece[..., :3] * (1.0 - blend[..., None]) + glove[None, None, :] * blend[..., None]
    return piece


def make_far_grip_fist(near_grip_rgba):
    """Derives a clean closed far-side gripping fist from the trimmed Hand_Near_Grip."""
    return tint_far(near_grip_rgba, darken=.72, dusk=.36)


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--debug", help="write raw slices and a labelled contact sheet here")
    ap.add_argument("--cuts", help="json of {name: row} cut rows in raw-slice coordinates", default=os.path.join(HERE, "cuts.json"))
    args = ap.parse_args()
    rgb = load()
    top, bottom = components(rgb)
    raw = {}
    for name, mask in list(zip(TOP, top)) + list(zip(BOTTOM, bottom)):
        glow = (232, 52, 236) if name == "Hand_Near_Grip" else None
        raw[name] = extract(rgb, mask, glow)
    os.makedirs(OUT, exist_ok=True)
    if args.debug:
        os.makedirs(args.debug, exist_ok=True)
        for name, (img, _) in raw.items():
            save(bleed(img), os.path.join(args.debug, name + "_raw.png"))
    rows = {k: v for k, v in json.load(open(args.cuts)).items() if not k.startswith("_")} if os.path.exists(args.cuts) else {}
    layers = {}
    for name, (img, origin) in raw.items():
        layers[name] = (img, origin, None)
    for name, (src, keep, squash, cap_outline) in CUTS.items():
        if name not in rows:
            print(f"warning: no cut row for {name} in {args.cuts}; kept whole", file=sys.stderr)
            continue
        img, origin = raw[src]
        at = int(rows[name])
        piece = cut(img, keep, at, squash=squash, cap_outline=cap_outline)
        # the cut layer's origin on the sheet: its first kept row, less the cap added above it
        if keep == "below":
            extra = piece.shape[0] - (img.shape[0] - at)
            origin = (origin[0], origin[1] + at - extra)
        layers[name] = (piece, origin, {"keep": keep, "row": at})

    # seam cleanup and cohesive value/hue pass across parts
    def refine(name, fn):
        img, origin, note = layers[name]
        layers[name] = (fn(img), origin, note)

    refine("Torso_Full", clean_torso_armhole)
    refine("Arm_Far_Upper", clean_far_elbow_ring)
    refine("Arm_Near_Upper", clean_near_shoulder_socket)
    refine("Arm_Near_Fore", soften_top_cap_outline)
    refine("Hand_Near_Grip", trim_hand_grip)
    refine("Dress_Skirt", trim_skirt_top_knot)
    refine("Scarf", harmonize_scarf)
    for far_name in RAW_FAR_LAYERS:
        refine(far_name, harmonize_far_limb)

    # derive the far gripping fist from the trimmed Hand_Near_Grip so both hands cleanly grip their fans without a second wrist
    ng_img, ng_origin, _ = layers["Hand_Near_Grip"]
    layers["Hand_Far_Grip"] = (make_far_grip_fist(ng_img), ng_origin, {"derived": "Hand_Near_Grip"})

    # derived far pieces: darker and cooler copies of the near ones, on the near piece's sheet position
    for far, near in (("SleeveDrape_Far", "SleeveDrape_Near"), ("Hand_Far_Open", "Hand_Near_Open")):
        img, origin, _ = layers[near]
        layers[far] = (tint_far(img), origin, {"derived": near})
    # her glowing eye, lifted off the head as its own layer over it: the hit flash leaves the eye's glow alone
    img, origin, _ = layers["Head"]
    layers["Eye"] = (eye_glow(img), origin, {"derived": "Head"})
    manifest = {}
    for name, (img, origin, note) in layers.items():
        save(bleed(img), os.path.join(OUT, name + ".png"))
        manifest[name] = {"x": int(origin[0]), "y": int(origin[1]), "w": int(img.shape[1]), "h": int(img.shape[0])}
        if note:
            manifest[name].update(note)
    with open(os.path.join(OUT, "manifest.json"), "w") as f:
        json.dump({"sheet": os.path.basename(SHEET), "layers": manifest}, f, indent=1)
    print(f"{len(manifest)} layers -> {OUT}")


if __name__ == "__main__":
    main()
