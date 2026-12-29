"""Akari's standing aura as cel-ink sprite loops matching her painting (refs/AKARI_facing_right.png).

Plain Python (PIL + numpy, no Blender). Draws supersampled vector shapes with tapered calligraphic ink contours
and flat cel fills strictly from PAINT and PHASES in characters/akari.py — no glow, blur, gradient or bloom.

Usage:
  py characters/akari_aura.py <out folder> [--phase 1|2|3] [--draft] [--frames 0,6,12,18]
  py characters/akari_aura.py compose <out folder> [--akari <akari folder>] [--draft]
"""
import argparse
import math
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw

HERE = Path(__file__).resolve().parent
ROOT = HERE.parent
if str(ROOT) not in sys.path:
    sys.path.insert(0, str(ROOT))

from characters.akari import PAINT, PHASES

# ---- canvas & timing (exact match to Akari's fighter sprites) --------------------------------------------------------
CELL = 768
CANVAS = round(CELL * 1.7)          # 1306 px
FEET_X = CANVAS * 0.5               # 653.0 px
FEET_Y = CANVAS - CANVAS * 0.15     # 1110.1 px
FRAMES = 24
FPS = 12
INK_PX = 2.3                        # contour strength at 768 px a cell

MAUVE = (150, 132, 142)
DARK = (24, 18, 28)

# Exact sakura petal outline copied from characters/akari_kit.py: (share of radius, radians off midline).
PETAL = (
    (0.10, 0.00), (0.34, -0.40), (0.60, -0.56), (0.84, -0.45), (1.00, -0.19),
    (0.87, 0.00),
    (1.00, 0.19), (0.84, 0.45), (0.60, 0.56), (0.34, 0.40),
)

# Exact recurved spider-lily petal curve from characters/akari_fans.py (lily).
LILY_CURL = (
    (-0.22, 0.00), (-0.22, 0.84), (-0.11, 1.42), (0.13, 1.93), (0.51, 2.28),
    (0.96, 2.42), (0.63, 2.14), (0.38, 1.75), (0.23, 1.26), (0.18, 0.75), (0.24, 0.00),
)


def palette(phase):
    """Return the exact Akari colour table for phase 1, 2 or 3 (strictly PAINT + PHASES)."""
    return {**PAINT, **PHASES.get(phase, {})}


# ---- supersampled cel-ink canvas -------------------------------------------------------------------------------------
class CelCanvas:
    """RGBA supersampled vector canvas that downsamples with premultiplied box averaging for a fringe-free ink edge."""

    def __init__(self, size=CANVAS, ss=3):
        self.size = size
        self.ss = ss
        self.scale = (size / float(CANVAS)) * ss
        self.img = Image.new('RGBA', (size * ss, size * ss), (0, 0, 0, 0))
        self.draw = ImageDraw.Draw(self.img)

    def poly(self, pts, color):
        if len(pts) < 3:
            return
        s = self.scale
        scaled = [(x * s, y * s) for x, y in pts]
        self.draw.polygon(scaled, fill=(color[0], color[1], color[2], 255))

    def finish(self):
        arr = np.asarray(self.img, dtype=np.float32)
        h, w, ss = self.size, self.size, self.ss
        # All drawn pixels have alpha=255 and blank pixels are (0,0,0,0), so arr is already premultiplied.
        small = arr.reshape(h, ss, w, ss, 4).mean(axis=(1, 3))
        a = small[:, :, 3:4]
        out = np.zeros_like(small)
        mask = a[:, :, 0] > 0.5
        out[mask, :3] = np.clip(small[mask, :3] * (255.0 / a[mask]), 0.0, 255.0)
        out[mask, 3] = np.clip(small[mask, 3], 0.0, 255.0)
        return Image.fromarray(np.rint(out).astype(np.uint8), 'RGBA')


# ---- math & spline helpers -------------------------------------------------------------------------------------------
def smoothstep(a, b, x):
    if b == a:
        return 1.0 if x >= b else 0.0
    t = max(0.0, min(1.0, (x - a) / (b - a)))
    return t * t * (3.0 - 2.0 * t)


def bell_window(u, rise=0.14, fall=0.18):
    """Smoothly ramps 0 -> 1 -> 0 over u in [0, 1] so petals/embers enter and leave unseen without alpha fades."""
    return smoothstep(0.0, rise, u) * (1.0 - smoothstep(1.0 - fall, 1.0, u))


def lerp(a, b, t):
    return a + (b - a) * t


def catmull_chain(ctrl, steps=8):
    """Open Catmull-Rom spline through control points."""
    out = [ctrl[0]]
    n = len(ctrl)
    for i in range(n - 1):
        p0 = ctrl[max(0, i - 1)]
        p1 = ctrl[i]
        p2 = ctrl[i + 1]
        p3 = ctrl[min(n - 1, i + 2)]
        for k in range(1, steps + 1):
            t = k / steps
            t2, t3 = t * t, t * t * t
            x = 0.5 * ((2 * p1[0]) + (-p0[0] + p2[0]) * t
                       + (2 * p0[0] - 5 * p1[0] + 4 * p2[0] - p3[0]) * t2
                       + (-p0[0] + 3 * p1[0] - 3 * p2[0] + p3[0]) * t3)
            y = 0.5 * ((2 * p1[1]) + (-p0[1] + p2[1]) * t
                       + (2 * p0[1] - 5 * p1[1] + 4 * p2[1] - p3[1]) * t2
                       + (-p0[1] + 3 * p1[1] - 3 * p2[1] + p3[1]) * t3)
            out.append((x, y))
    return out


def spine_frames(pts):
    """Return arc-length fractions s in [0, 1], unit tangents T, and unit normals N=(-ty, tx)."""
    n = len(pts)
    lens = [0.0] * n
    for i in range(1, n):
        lens[i] = lens[i - 1] + math.hypot(pts[i][0] - pts[i - 1][0], pts[i][1] - pts[i - 1][1])
    total = max(lens[-1], 1e-6)
    ss = [l / total for l in lens]
    tangents, normals = [], []
    for i in range(n):
        p0 = pts[max(0, i - 1)]
        p1 = pts[min(n - 1, i + 1)]
        dx, dy = p1[0] - p0[0], p1[1] - p0[1]
        d = math.hypot(dx, dy)
        tx, ty = (dx / d, dy / d) if d > 1e-6 else (1.0, 0.0)
        tangents.append((tx, ty))
        normals.append((-ty, tx))
    return ss, tangents, normals


def offset_closed_poly(pts, inset_fn):
    """Inset (positive) or outset (negative) a closed polygon along smoothed inward normals."""
    n = len(pts)
    area = 0.0
    for i in range(n):
        x0, y0 = pts[i]
        x1, y1 = pts[(i + 1) % n]
        area += x0 * y1 - x1 * y0
    sign = 1.0 if area > 0 else -1.0
    out = []
    for i in range(n):
        pm, p, pp = pts[(i - 1) % n], pts[i], pts[(i + 1) % n]
        e1x, e1y = p[0] - pm[0], p[1] - pm[1]
        e2x, e2y = pp[0] - p[0], pp[1] - p[1]
        l1, l2 = max(math.hypot(e1x, e1y), 1e-6), max(math.hypot(e2x, e2y), 1e-6)
        e1x, e1y = e1x / l1, e1y / l1
        e2x, e2y = e2x / l2, e2y / l2
        n1x, n1y = -sign * e1y, sign * e1x
        n2x, n2y = -sign * e2y, sign * e2x
        nx, ny = n1x + n2x, n1y + n2y
        nl = math.hypot(nx, ny)
        if nl < 1e-6:
            nx, ny, miter = n1x, n1y, 1.0
        else:
            nx, ny = nx / nl, ny / nl
            miter = min(1.70, 1.0 / max(0.40, nx * n1x + ny * n1y))
        d = inset_fn(i, nx, ny) * miter
        out.append((p[0] + nx * d, p[1] + ny * d))
    return out


def ribbon_polygon(spine, w_left, w_right, tip_ext=(0.0, 0.0)):
    """Build a pointed closed polygon around a polyline spine with variable left/right half-widths."""
    ss, T, N = spine_frames(spine)
    n = len(spine)
    l_pts, r_pts = [], []
    for i in range(n):
        s = ss[i]
        wl = max(0.0, w_left(s))
        wr = max(0.0, w_right(s))
        px, py = spine[i]
        nx, ny = N[i]
        l_pts.append((px + nx * wl, py + ny * wl))
        r_pts.append((px - nx * wr, py - ny * wr))
    p0 = (spine[0][0] - T[0][0] * tip_ext[0], spine[0][1] - T[0][1] * tip_ext[0])
    p1 = (spine[-1][0] + T[-1][0] * tip_ext[1], spine[-1][1] + T[-1][1] * tip_ext[1])
    return [p0] + l_pts[1:-1] + [p1] + list(reversed(r_pts[1:-1]))


def draw_brush_stroke(
    cv, spine, w_left, w_right, ink_col,
    shade_col=None, lit_col=None,
    ink_left=2.3, ink_right=2.0,
    tip_extend=(5.0, 6.0),
    lit_split=0.0,
    lit_side=1,
    fill_taper=(0.05, 0.06),
):
    """Single calligraphic brush stroke with tapered needle tips and flat two-tone cel fill."""
    def wl_ink(s):
        env = smoothstep(0.0, 0.14, s) * (1.0 - smoothstep(0.86, 1.0, s))
        return max(0.0, w_left(s)) + ink_left * (0.18 + 0.82 * env)

    def wr_ink(s):
        env = smoothstep(0.0, 0.14, s) * (1.0 - smoothstep(0.86, 1.0, s))
        return max(0.0, w_right(s)) + ink_right * (0.18 + 0.82 * env)

    cv.poly(ribbon_polygon(spine, wl_ink, wr_ink, tip_extend), ink_col)
    if shade_col is None:
        return

    ss, _, N = spine_frames(spine)
    s0, s1 = fill_taper
    sh_l, sh_r, mid_pts = [], [], []
    for i, (px, py) in enumerate(spine):
        s = ss[i]
        if s < s0 or s > 1.0 - s1:
            continue
        env = smoothstep(s0, s0 + 0.07, s) * (1.0 - smoothstep(1.0 - s1 - 0.07, 1.0 - s1, s))
        wl = max(0.0, w_left(s)) * env
        wr = max(0.0, w_right(s)) * env
        nx, ny = N[i]
        sh_l.append((px + nx * wl, py + ny * wl))
        sh_r.append((px - nx * wr, py - ny * wr))
        sp = lit_split(s) if callable(lit_split) else lit_split
        off = lerp(-wr, wl, 0.5 + 0.5 * sp)
        mid_pts.append((px + nx * off, py + ny * off))
    if len(sh_l) >= 3:
        cv.poly(sh_l + list(reversed(sh_r)), shade_col)
        if lit_col is not None:
            cv.poly((sh_l + list(reversed(mid_pts))) if lit_side >= 0 else (mid_pts + list(reversed(sh_r))), lit_col)


# ---- enso loaded brush stroke built from 8 bristle strands (Directive 2) ---------------------------------------------
def enso_centerline(cx, cy, r_base, angle_rad, wobble_seed=0.0):
    """Organic hand-drawn enso radius at angle_rad (never a uniform compass circle)."""
    # Slight calligraphic eccentricity: fuller at upper-left, subtly pulled inward at lower-right
    ecc = (9.5 * math.sin(angle_rad * 2.0 + 0.85)
           - 6.0 * math.cos(angle_rad + 0.35)
           + 3.5 * math.sin(angle_rad * 3.0 + wobble_seed))
    return r_base + ecc


def build_enso_strands(cx, cy, r_base, a_start_deg, a_end_deg, max_w, t, pal, phase, n_strands=8):
    """Build 8 bristle strands side by side for ONE loaded sumi-e enso brushstroke.

    - Thickness runs from ~6 px at start through max_w (~32-36 px) at fullest belly to 0 at tail (asymmetric!).
    - Each strand has its own start, end, and gentle wobble so slits of transparent background open toward the tail.
    - Colour order: ~75-80% dark (lining, winedark, wine), only 2 outer-edge strands carry a thin lit crimson edge.
    Returns list of (ink_poly, fill_poly, color) plus helper samples (angles, r_mid, w_total).
    """
    a0, a1 = math.radians(a_start_deg), math.radians(a_end_deg)
    breath = math.sin(math.tau * t)

    # Strand specs across brush width u in [-1 (inner/head side) .. +1 (outer side)]:
    # (u_pos, s_start, s_end, freq, ph, wobble_amp, spread_tail, col_key)
    strand_defs = [
        (-0.92, 0.03, 0.76, 4.2, 0.2, 1.9, -15.5, 'lining'),
        (-0.66, 0.01, 0.86, 5.0, 1.4, 2.2, -9.8,  'winedark'),
        (-0.38, 0.00, 0.92, 3.8, 2.7, 1.8, -4.2,  'winedark'),
        (-0.10, 0.00, 0.95, 4.6, 3.9, 1.7,  1.2,  'winedark'),
        (0.18,  0.00, 0.91, 5.4, 5.0, 2.0,  6.5,  'wine'),
        (0.46,  0.01, 0.84, 4.0, 0.9, 2.3, 12.0,  'wine'),
        (0.72,  0.04, 0.74, 4.8, 2.1, 2.1, 17.5,  'crimson'),   # thin lit crimson edge on part of the stroke
        (0.95,  0.08, 0.58, 4.3, 3.4, 1.8, 21.0,  'crimson'),   # outermost lit crimson bristle on upper belly
    ][:n_strands]

    def total_width(s):
        """Asymmetric loaded-brush pressure profile: ~6 px start -> max_w fullest belly -> 0 dry tail."""
        belly = math.exp(-((s - 0.34) / 0.26) ** 2)
        second = 0.28 * math.exp(-((s - 0.72) / 0.17) ** 2)
        start_w = 6.0 * (1.0 - smoothstep(0.0, 0.14, s))
        tail_env = 1.0 - smoothstep(0.84, 1.0, s)
        return (start_w + max_w * (0.18 + 0.82 * belly + second) * smoothstep(0.0, 0.09, s)) * tail_env

    built = []
    for k, (u_pos, s_st, s_en, freq, ph, wamp, spread, col_key) in enumerate(strand_defs):
        if phase == 3 and col_key == 'wine' and k == 4:
            col_key = 'winedark'
        col = pal[col_key]
        steps = 72
        pts = []
        w_strand = []
        dry_arr = []
        for i in range(steps + 1):
            u = i / steps
            s = lerp(s_st, s_en, u)
            ang = lerp(a0, a1, s)
            rm = enso_centerline(cx, cy, r_base, ang)
            tw = total_width(s)

            # Toward the tail (s > 0.54), bristles fan out cleanly so crisp slits of background open between them!
            dry = smoothstep(0.54, 0.96, s)
            dry_arr.append(dry)
            r_off = (u_pos * tw * 0.50
                     + spread * (dry ** 1.30)
                     + math.sin(s * math.tau * freq + ph) * wamp * (0.35 + 0.90 * dry)
                     + 1.6 * breath * dry * u_pos)
            rr = rm + r_off
            pts.append((cx + math.cos(ang) * rr, cy + math.sin(ang) * rr))

            is_lit = (col_key == 'crimson')
            base_bw = (tw / float(n_strands)) * (0.64 if is_lit else 0.94)
            # Thin each strand cleanly in the dry zone so background slits stay crisp even after outer ink expansion
            slit_thin = 1.0 - 0.72 * (dry ** 1.05)
            end_env = smoothstep(0.0, 0.07, u) * (1.0 - smoothstep(0.84, 1.0, u))
            w_strand.append(max(0.30, base_bw * slit_thin) * end_env)

        def make_w(extra, ws_loc=w_strand, dr_loc=dry_arr):
            def fn(frac):
                idx = min(steps, max(0, int(frac * steps)))
                env = smoothstep(0.0, 0.08, frac) * (1.0 - smoothstep(0.88, 1.0, frac))
                # Leaner ink margin on dry bristles so open slits never clog closed!
                ink_mod = 1.0 - 0.42 * dr_loc[idx]
                return ws_loc[idx] + extra * env * ink_mod
            return fn

        ink_poly = ribbon_polygon(pts, make_w(2.30), make_w(2.10), tip_ext=(5.0, 14.0))
        fill_poly = ribbon_polygon(pts, make_w(0.0), make_w(0.0), tip_ext=(1.5, 5.0))
        built.append((ink_poly, fill_poly, col))

    # Return sample geometry along the enso for placing thorns, blossoms, lilies, and outer flames
    n_samp = 96
    angles = [lerp(a0, a1, i / n_samp) for i in range(n_samp + 1)]
    r_mids = [enso_centerline(cx, cy, r_base, a) for a in angles]
    widths = [total_width(i / n_samp) for i in range(n_samp + 1)]
    return built, angles, r_mids, widths


def draw_enso_passes(cv, strands, pal, extra_ink=(), extra_fill=()):
    """Render all ink silhouettes FIRST, then all flat colour bodies — ink appears ONLY on the outer silhouette!"""
    ink = pal['seam']
    for poly in extra_ink:
        cv.poly(poly, ink)
    for ink_poly, _, _ in strands:
        cv.poly(ink_poly, ink)
    for _, fill_poly, col in strands:
        cv.poly(fill_poly, col)
    for poly, col in extra_fill:
        cv.poly(poly, col)


# ---- flowing twisted silk ribbon (Directive 3: band with w(s)*cos(phi(s)), NO joints, NO crease lines!) --------------
def draw_twisted_silk(cv, ctrl_pts, w_max, turns, phi0, t, pal, phase, sway_amp=14.0, sway_ph=0.0):
    """Smooth flowing silk ribbon computed as a band of signed half-width w(s)*cos(phi(s)).

    - Centre line p(s): Catmull-Rom through 6-7 control points (loose S-curve swaying gently in the loop).
    - phi(s) turns by `turns` half-turns (1.5..2.5) along the length and drifts by ONE whole turn (2*pi) per loop,
      so the curl travels smoothly and seamlessly along the silk with zero joints and zero crease lines.
    - Positive cosine shows lit face (wine + thin crimson edge), negative shows dark back (winedark / lining).
    """
    # Gently sway the control points in a seamless 1-cycle loop (keep root anchor steady)
    anim = []
    m = len(ctrl_pts)
    for j, (x, y) in enumerate(ctrl_pts):
        f = smoothstep(0.0, 1.0, j / float(m - 1))
        dx = math.sin(math.tau * t + sway_ph + j * 0.85) * sway_amp * (0.18 + 0.82 * f)
        dy = math.cos(math.tau * t + sway_ph + j * 0.72) * (sway_amp * 0.42) * (0.18 + 0.82 * f)
        anim.append((x + dx, y + dy))

    spine = catmull_chain(anim, steps=12)
    ss, T, N = spine_frames(spine)

    def width_env(s):
        # Root tapers softly behind her hem; body holds ~13..18 px half-width; free end tapers smoothly to a sharp point
        return w_max * (0.35 + 0.65 * smoothstep(0.0, 0.14, s)) * ((1.0 - s) ** 0.72)

    def phi_fn(s):
        # Travelling twist: drifts by exactly 1 full turn (tau) over t in [0, 1) -> 100% seamless!
        return phi0 + (turns * math.pi) * s - math.tau * t

    # Build dense sample list inserting EXACT interpolated zero-crossings of cos(phi(s)) so pinches are razor-clean!
    samples = []  # (x, y, nx, ny, s, signed_w)
    for i in range(len(spine)):
        s = ss[i]
        sw = width_env(s) * math.cos(phi_fn(s))
        cur = (spine[i][0], spine[i][1], N[i][0], N[i][1], s, sw)
        if i > 0:
            prev = samples[-1]
            if (prev[5] > 0 and sw < 0) or (prev[5] < 0 and sw > 0):
                # Linear root interpolation for exact zero pinch
                alpha = abs(prev[5]) / (abs(prev[5]) + abs(sw) + 1e-9)
                zx = lerp(prev[0], cur[0], alpha)
                zy = lerp(prev[1], cur[1], alpha)
                znx = lerp(prev[2], cur[2], alpha)
                zny = lerp(prev[3], cur[3], alpha)
                zl = max(math.hypot(znx, zny), 1e-6)
                zs = lerp(prev[4], cur[4], alpha)
                samples.append((zx, zy, znx / zl, zny / zl, zs, 0.0))
        samples.append(cur)

    # Split into contiguous lobes between zero-crossings (alternating lit face vs dark back)
    lobes = []
    cur_lobe = [samples[0]]
    for pt in samples[1:]:
        cur_lobe.append(pt)
        if pt[5] == 0.0 and len(cur_lobe) >= 2:
            lobes.append(cur_lobe)
            cur_lobe = [pt]
    if len(cur_lobe) >= 2:
        lobes.append(cur_lobe)

    ink = pal['seam']
    # Colour order: dark body (`winedark`/`lining` on back, `wine` with thin `crimson` lit edge on front face)
    back_col = pal['lining'] if phase == 1 else pal['winedark']
    lit_body = pal['wine']
    lit_edge = pal['crimson'] if phase < 3 else pal['crimsonlit']

    # Pass 1: Continuous outer ink silhouette across all lobes (no internal crease lines!)
    ink_l, ink_r = [], []
    for x, y, nx, ny, s, sw in samples:
        tip = (1.0 - smoothstep(0.90, 1.0, s)) * smoothstep(0.0, 0.05, s)
        aw = abs(sw)
        iw = 2.2 * (0.28 + 0.72 * tip)
        ink_l.append((x + nx * (aw + iw), y + ny * (aw + iw)))
        ink_r.append((x - nx * (aw + iw), y - ny * (aw + iw)))
    tip_end = (spine[-1][0] + T[-1][0] * 10.0, spine[-1][1] + T[-1][1] * 10.0)
    cv.poly(ink_l[:-1] + [tip_end] + list(reversed(ink_r[:-1])), ink)

    # Pass 2: Flat lobe fills — back lobes in dark winedark/lining, lit lobes in wine with a thin crimson edge!
    for lobe in lobes:
        mid_sw = sum(p[5] for p in lobe)
        is_lit = (mid_sw >= 0.0)
        l_pts, r_pts, edge_pts = [], [], []
        for x, y, nx, ny, s, sw in lobe:
            aw = abs(sw)
            l_pts.append((x + nx * aw, y + ny * aw))
            r_pts.append((x - nx * aw, y - ny * aw))
            # Thin lit crimson edge (~28% of ribbon width on the lit side only!)
            edge_pts.append((x + nx * (aw * 0.44), y + ny * (aw * 0.44)))
        if len(l_pts) >= 2:
            poly = l_pts + list(reversed(r_pts))
            cv.poly(poly, lit_body if is_lit else back_col)
            if is_lit:
                cv.poly(l_pts + list(reversed(edge_pts)), lit_edge)


# ---- exact akari_kit.py sakura blossom, bud & tumbling petals (Directives 5 & 7) -------------------------------------
def _polar_petal_pts(cx, cy, r_scale, angle, broad=1.0, cup=0.0):
    """Exact polar PETAL coordinates copied from akari_kit.py: narrow claw, broad sakura lobes, V-notch tip."""
    ca, sa = math.cos(angle), math.sin(angle)

    def pt(r, d):
        lx = r * math.cos(d) * r_scale
        ly = r * math.sin(d) * r_scale * broad + cup * math.sin(math.pi * r) * r_scale
        return (cx + lx * ca - ly * sa, cy + lx * sa + ly * ca)

    l_chain = catmull_chain([pt(r, d) for r, d in PETAL[:5]], steps=4)
    r_chain = catmull_chain([pt(r, d) for r, d in PETAL[6:]], steps=4)
    n_pt = pt(*PETAL[5])
    return l_chain + [n_pt] + r_chain


def draw_akari_blossom(cv, cx, cy, diameter, turn_rad, pal, ink_w=2.4):
    """Whole five-petal sakura blossom drawn EXACTLY as characters/akari_kit.py draws Akari's blossoms:
    - fused dark ink outer silhouette (akari_kit.outline),
    - five notched PETAL petals in `sakura` (with a crisp subtle `sakuralit` lit shoulder on 2 petals),
    - five-point heart star in `sakuradeep`,
    - gold `pollen` eye disc.
    """
    radius = diameter * 0.5
    if radius < 8.0:
        return

    petals_pts = []
    for k in range(5):
        a = turn_rad + math.tau * k / 5.0
        petals_pts.append(_polar_petal_pts(cx, cy, radius, a, broad=1.0))

    # Pass 1: Fused outer ink silhouette (ink ONLY outside the whole blossom!)
    for pts in petals_pts:
        out_ink = offset_closed_poly(pts, lambda i, nx, ny: -ink_w * (1.12 if ny < 0 else 0.92))
        cv.poly(out_ink, pal['seam'])

    # Thin dark lining glimpse between petal claws (matches akari_fans.cherry!)
    core_disc = [(cx + math.cos(math.tau * i / 16) * radius * 0.30,
                  cy + math.sin(math.tau * i / 16) * radius * 0.30) for i in range(16)]
    cv.poly(core_disc, pal['lining'])

    # Pass 2: Five notched sakura petals in `sakura`
    for k, pts in enumerate(petals_pts):
        cv.poly(pts, pal['sakura'])
        # Subtle crisp `sakuralit` highlight crescent on the upper-left lit edge of each petal (flat two-tone!)
        a = turn_rad + math.tau * k / 5.0
        ca, sa = math.cos(a), math.sin(a)
        lit_seg = []
        for r, d in PETAL[2:5]:
            lx, ly = r * math.cos(d) * radius * 0.96, r * math.sin(d) * radius * 0.96
            lit_seg.append((cx + lx * ca - ly * sa, cy + lx * sa + ly * ca))
        for r, d in reversed(PETAL[2:5]):
            lx, ly = r * math.cos(d * 0.52) * radius * 0.86, r * math.sin(d * 0.52) * radius * 0.86
            lit_seg.append((cx + lx * ca - ly * sa, cy + lx * sa + ly * ca))
        cv.poly(lit_seg, pal['sakuralit'])

    # Pass 3: Exact 5-point heart star from akari_kit.blossom in `sakuradeep`
    star_shape = ((0.08, -0.60), (0.30, -0.22), (0.52, 0.00), (0.30, 0.22), (0.08, 0.60))
    for k in range(5):
        a = turn_rad + math.tau * k / 5.0
        star_pts = [(cx + math.cos(a + d) * radius * q, cy + math.sin(a + d) * radius * q) for q, d in star_shape]
        cv.poly(star_pts, pal['sakuradeep'])

    # Pass 4: Gold pollen eye disc (exact akari_kit radius 0.17)
    eye_r = radius * 0.17
    eye_pts = [(cx + math.cos(math.tau * i / 14) * eye_r, cy + math.sin(math.tau * i / 14) * eye_r) for i in range(14)]
    cv.poly(eye_pts, pal['pollen'])


def draw_sakura_bud(cv, cx, cy, size, angle, pal, ink_w=2.1):
    """Small closed sakura blossom bud sitting along the Phase II enso between full blossoms."""
    if size < 6.0:
        return
    ca, sa = math.cos(angle), math.sin(angle)

    def to_w(lx, ly):
        return (cx + lx * ca - ly * sa, cy + lx * sa + ly * ca)

    # Pointed plump bud silhouette with tiny dark sepal calyx at base
    bud = [
        to_w(-0.35 * size, 0.0),
        to_w(-0.08 * size, -0.34 * size),
        to_w(0.32 * size, -0.26 * size),
        to_w(0.65 * size, 0.0),
        to_w(0.32 * size, 0.26 * size),
        to_w(-0.08 * size, 0.34 * size),
    ]
    bud_smooth = catmull_chain(bud + [bud[0]], steps=3)[:-1]
    cv.poly(offset_closed_poly(bud_smooth, lambda i, nx, ny: -ink_w), pal['seam'])
    cv.poly(bud_smooth, pal['sakuradeep'])
    lit_bud = [to_w(-0.18 * size, -0.05 * size), to_w(-0.04 * size, -0.30 * size),
               to_w(0.30 * size, -0.22 * size), to_w(0.58 * size, -0.02 * size), to_w(0.18 * size, 0.02 * size)]
    cv.poly(lit_bud, pal['sakura'])
    # Dark calyx cup hugging the base
    calyx = [to_w(-0.42 * size, 0.0), to_w(-0.14 * size, -0.30 * size), to_w(0.02 * size, -0.14 * size),
             to_w(-0.10 * size, 0.0), to_w(0.02 * size, 0.14 * size), to_w(-0.14 * size, 0.30 * size)]
    cv.poly(calyx, pal['winedark'])


def draw_sakura_petal(cv, cx, cy, length, angle, tilt, pal, phase, torn=False, ink_w=2.0, flat_y=1.0):
    """Small, delicate notched sakura petal (exact akari_kit.PETAL) seen at varied 3D turns including edge-on slivers."""
    if length < 5.0:
        return
    ct = math.cos(tilt)
    abs_ct = abs(ct)
    flip_lit = ct >= 0
    ca, sa = math.cos(angle), math.sin(angle)

    def to_world(lx, ly):
        return (cx + lx * ca - ly * sa, cy + (lx * sa + ly * ca) * flat_y)

    # Edge-on petal sliver (sleek cupped curved petal blade!)
    if abs_ct < 0.35 and flat_y > 0.7:
        cup_sign = 1.0 if math.sin(tilt) >= 0 else -1.0
        spine = [to_world((i / 10 - 0.50) * length, cup_sign * math.sin(math.pi * i / 10) * length * 0.18) for i in range(11)]
        c_sh = pal['sakuradeep'] if phase < 3 else pal['crimson']
        c_lt = pal['sakuralit'] if phase < 3 else pal['sakura']
        draw_brush_stroke(
            cv, spine,
            lambda s: length * 0.085 * math.sin(math.pi * (s ** 0.80)),
            lambda s: length * 0.042 * math.sin(math.pi * s),
            ink_col=pal['seam'], shade_col=c_sh, lit_col=c_lt,
            ink_left=min(ink_w, length * 0.075), ink_right=min(ink_w * 0.85, length * 0.065),
            tip_extend=(3.0, 4.0), lit_split=-0.05, lit_side=1 if flip_lit else -1, fill_taper=(0.08, 0.10),
        )
        return

    w_scale = max(0.32, abs_ct * 0.84)
    cup = (0.05 + (1.0 - abs_ct) * 0.10) * (1.0 if math.sin(tilt) >= 0 else -1.0)

    def polar_xy(r, d):
        return ((r * math.cos(d) - 0.50) * length, (r * math.sin(d)) * length * w_scale + cup * math.sin(math.pi * r) * length)

    l_chain = catmull_chain([polar_xy(r, d) for r, d in PETAL[:5]], steps=3)
    r_chain = catmull_chain([polar_xy(r, d) for r, d in PETAL[6:]], steps=3)
    n_pt = polar_xy(*PETAL[5])

    if torn:
        r_chain = [
            r_chain[0], (0.08 * length, 0.22 * length * w_scale),
            (-0.08 * length, 0.05 * length * w_scale), (0.18 * length, 0.11 * length * w_scale),
            r_chain[-3], r_chain[-2], r_chain[-1],
        ]

    outer_pts = [to_world(x, y) for x, y in (l_chain + [n_pt] + r_chain)]
    ink_eff = min(ink_w, length * 0.095)
    cv.poly(outer_pts, pal['seam'])
    fill_pts = offset_closed_poly(outer_pts, lambda i, nx, ny: ink_eff * (1.14 if ny > 0 else 0.88))

    if phase == 3 and torn:
        c_lit = pal['sakura'] if flip_lit else pal['crimsonlit']
        c_sh = pal['crimson'] if flip_lit else pal['wine']
    else:
        c_lit = pal['sakuralit'] if flip_lit else pal['sakura']
        c_sh = pal['sakura'] if flip_lit else pal['sakuradeep']

    cv.poly(fill_pts, c_sh)
    lit_local = [(-0.34 * length, cup * 0.2 * length)]
    for x, y in (l_chain[1:] if flip_lit else list(reversed(r_chain[:-1]))):
        lit_local.append((x * 0.88, y * 0.86))
    lit_local.append((n_pt[0] * 0.90, n_pt[1] * 0.90))
    lit_local.append((0.06 * length, (cup * 0.9 + (-0.03 if flip_lit else 0.03)) * length * w_scale))
    cv.poly([to_world(x, y) for x, y in lit_local], c_lit)


# ---- Phase I small thorns, Phase III spider lilies, flames & flame horns (Directives 4 & 6) --------------------------
def draw_small_thorn(cv, base, tangent, outward, length, half_w, curve, pal, ink_w=2.0):
    """Small curved thorn along the Phase I crescent (dark wine body + crisp crimson lit edge)."""
    tx, ty = tangent
    ox, oy = outward
    bx, by = base
    p_l = (bx - tx * half_w, by - ty * half_w)
    p_r = (bx + tx * half_w, by + ty * half_w)
    tip = (bx + ox * length + tx * curve, by + oy * length + ty * curve)
    mid_l = (bx - tx * half_w * 0.42 + ox * length * 0.48 + tx * curve * 0.25,
             by - ty * half_w * 0.42 + oy * length * 0.48 + ty * curve * 0.25)
    mid_r = (bx + tx * half_w * 0.34 + ox * length * 0.52 + tx * curve * 0.38,
             by + ty * half_w * 0.34 + oy * length * 0.52 + ty * curve * 0.38)
    cv.poly([p_l, mid_l, tip, mid_r, p_r], pal['seam'])

    f_l = (bx - tx * max(0.5, half_w - ink_w), by - ty * max(0.5, half_w - ink_w))
    f_r = (bx + tx * max(0.5, half_w - ink_w), by + ty * max(0.5, half_w - ink_w))
    f_tip = (bx + ox * max(1.0, length - ink_w * 2.1) + tx * curve * 0.84,
             by + oy * max(1.0, length - ink_w * 2.1) + ty * curve * 0.84)
    f_mid = (bx + ox * length * 0.46 + tx * curve * 0.28, by + oy * length * 0.46 + ty * curve * 0.28)
    cv.poly([f_l, f_tip, f_r], pal['winedark'])
    cv.poly([f_l, f_tip, f_mid, base], pal['crimson'])


def draw_spider_lily(cv, cx, cy, span, aim_angle, t, pal, seed=0.0):
    """Higanbana (spider lily) matching akari_fans.py `lily` and refs/AKARI_facing_right.png:
    - 110 to 150 px across,
    - 10 thin recurved petals (LILY_CURL geometry, 5 per side) in dark red (`winedark`/`wine`) with bright tips (`crimsonlit`),
    - 6 long curling stamens arching gracefully past the petals with bright hooked tips.
    Fused outer ink silhouette (ink ONLY outside, not around overlapping bases).
    """
    # Scale so 2 * 2.42 * sc ≈ span * 0.86 (leaving stamens to extend cleanly to full span!)
    sc = span / 5.4
    ca_aim, sa_aim = math.cos(aim_angle), math.sin(aim_angle)

    def to_w(lx, ly):
        return (cx + lx * ca_aim - ly * sa_aim, cy + lx * sa_aim + ly * ca_aim)

    sway = math.sin(math.tau * t + seed)
    # 10 thin recurved petals (exact fan spray angles from akari_fans.py: -50, -24, 1, 28, 49 on both sides!)
    petal_defs = (
        (-52.0, 0.78), (-25.0, 0.98), (2.0, 1.08), (29.0, 1.00), (50.0, 0.84),
    )

    petal_ink_polys = []
    petal_dark_polys = []
    petal_tip_polys = []

    for side in (-1, 1):
        for idx, (ang_d, reach) in enumerate(petal_defs):
            a = math.radians(ang_d + 2.8 * math.sin(math.tau * t + seed + idx * 0.7 + side))
            co, si = math.cos(a), math.sin(a)
            # Transform LILY_CURL into fan spray coordinates (x along aim, y sideways)
            pts = []
            for px, pz in LILY_CURL:
                # LILY_CURL has z rising 0..2.42, x curving -0.22..+0.96
                rx = reach * (px * co + pz * si) * sc
                ry = side * reach * (pz * co - px * si) * sc
                pts.append(to_w(rx, ry))
            smooth_p = catmull_chain(pts, steps=2)
            petal_ink_polys.append(offset_closed_poly(smooth_p, lambda i, nx, ny: -2.0))
            petal_dark_polys.append(smooth_p)
            # Bright red tip slice: outer ~42% of each recurved petal near its curled tip (reads crisply on dark ground too!)
            tip_raw = pts[2:9]
            if len(tip_raw) >= 3:
                petal_tip_polys.append(catmull_chain(tip_raw, steps=2))

    # Long curling stamens arching out from the heart past the recurved petals (6 graceful whip-curls)
    stamen_ink_polys = []
    stamen_fill_polys = []
    stamen_tips = []
    stamen_specs = (
        (-0.56, 1.02, -1), (-0.30, 1.18, -1), (-0.08, 1.26, -1),
        (0.10,  1.24,  1), (0.34,  1.15,  1), (0.58,  0.98,  1),
    )
    for idx, (ang_off, len_f, cdir) in enumerate(stamen_specs):
        a = aim_angle + ang_off + 0.045 * math.sin(math.tau * t + seed + idx * 1.1)
        ca, sa = math.cos(a), math.sin(a)
        tx, ty = -sa, ca
        slen = span * 0.56 * len_f
        pts = []
        for i in range(18):
            s = i / 17
            arch = cdir * (0.28 * (s ** 1.9) * slen) + sway * math.sin(s * math.pi) * 6.0
            along = slen * s
            pts.append((cx + ca * along + tx * arch, cy + sa * along + ty * arch))
        # Tight graceful curl at stamen tip
        ex, ey = pts[-1]
        e_ang = math.atan2(pts[-1][1] - pts[-2][1], pts[-1][0] - pts[-2][0])
        cr0 = max(7.5, span * 0.075)
        c_ang = e_ang + cdir * math.pi * 0.5
        ccx, ccy = ex + math.cos(c_ang) * cr0, ey + math.sin(c_ang) * cr0
        phi0 = math.atan2(ey - ccy, ex - ccx)
        for j in range(1, 12):
            u = j / 11
            phi = phi0 + cdir * u * (math.pi * 1.35)
            r = cr0 * (1.0 - 0.55 * u)
            pts.append((ccx + math.cos(phi) * r, ccy + math.sin(phi) * r))

        stamen_ink_polys.append(ribbon_polygon(
            pts,
            lambda s: 2.5 * ((1.0 - s) ** 1.1) + 1.4,
            lambda s: 2.1 * ((1.0 - s) ** 1.1) + 1.2,
            tip_ext=(1.0, 3.0),
        ))
        stamen_fill_polys.append(ribbon_polygon(
            pts,
            lambda s: 1.5 * ((1.0 - s) ** 1.2) + 0.3,
            lambda s: 1.2 * ((1.0 - s) ** 1.2) + 0.2,
            tip_ext=(0.5, 1.0),
        ))
        # Tiny bright tip anther dot/sliver at curled end
        tip_x, tip_y = pts[-1]
        ta = math.atan2(pts[-1][1] - pts[-2][1], pts[-1][0] - pts[-2][0]) + math.pi * 0.5
        stamen_tips.append((tip_x, tip_y, ta))

    # Calyx heart cup
    calyx = [to_w(-0.35 * sc, 0.0), to_w(0.18 * sc, -0.58 * sc), to_w(0.55 * sc, 0.0), to_w(0.18 * sc, 0.58 * sc)]

    # Pass 1: Fused dark ink silhouette (stamens + petals + calyx)
    ink = pal['seam']
    for p in stamen_ink_polys:
        cv.poly(p, ink)
    for p in petal_ink_polys:
        cv.poly(p, ink)
    cv.poly(offset_closed_poly(calyx, lambda i, nx, ny: -2.2), ink)

    # Pass 2: Dark red petal bodies (`winedark` / `wine`) + bright red tips (`crimson` / `crimsonlit`) ONLY at tips!
    for idx, p in enumerate(petal_dark_polys):
        cv.poly(p, pal['wine'] if idx % 2 == 0 else pal['winedark'])
    for p in petal_tip_polys:
        cv.poly(p, pal['crimsonlit'])
    for p in stamen_fill_polys:
        cv.poly(p, pal['crimson'])
    cv.poly(calyx, pal['lining'])

    # Bright crimsonlit tips on the curled stamens
    for tx, ty, ta in stamen_tips:
        cta, sta = math.cos(ta), math.sin(ta)
        al, aw = 5.0, 2.2
        cv.poly([
            (tx + cta * (al + 1.5), ty + sta * (al + 1.5)),
            (tx - sta * (aw + 1.3), ty + cta * (aw + 1.3)),
            (tx - cta * (al + 1.5), ty - sta * (al + 1.5)),
            (tx + sta * (aw + 1.3), ty - cta * (aw + 1.3)),
        ], ink)
        cv.poly([
            (tx + cta * al, ty + sta * al),
            (tx - sta * aw, ty + cta * aw),
            (tx - cta * al, ty - sta * al),
            (tx + sta * aw, ty - cta * aw),
        ], pal['crimsonlit'])


def build_outer_flame_polys(base, radial_ang, length, base_w, hook_dir, wave_phase, pal):
    """Build (ink_poly, dark_body_poly, bright_tip_poly) for one flame licking OUTWARD off the Phase III enso,
    bent the way it turns, with a hooked tip. Bright red (`crimsonlit`) appears ONLY at the hooked tip!
    """
    # Launch cleanly OUTWARD from the enso rim, leaning slightly in the turn direction so it never dives back inside!
    dir_ang = radial_ang + hook_dir * 0.24
    ca, sa = math.cos(dir_ang), math.sin(dir_ang)
    tx, ty = -sa, ca
    bx, by = base
    n = 20
    spine = []
    for i in range(n + 1):
        s = i / n
        wave = math.sin(s * 4.0 - wave_phase) * (0.14 * base_w * s)
        # First half shoots cleanly outward; outer half sweeps tangentially and hooks sharply!
        bend = hook_dir * (0.36 * (s ** 2.1) * length)
        u_hook = max(0.0, (s - 0.68) / 0.32)
        along = length * (s - 0.14 * (u_hook ** 2.1))
        lat = wave + bend + hook_dir * (0.28 * length * (u_hook ** 1.9))
        spine.append((bx + ca * along + tx * lat, by + sa * along + ty * lat))

    def wl(s):
        return base_w * (0.58 if hook_dir >= 0 else 0.44) * ((1.0 - s) ** 0.75) * (1.0 + 0.16 * math.sin(math.pi * s))

    def wr(s):
        return base_w * (0.44 if hook_dir >= 0 else 0.58) * ((1.0 - s) ** 0.86)

    ink_p = ribbon_polygon(
        spine,
        lambda s: wl(s) + 2.3 * (1.0 - smoothstep(0.84, 1.0, s)),
        lambda s: wr(s) + 2.1 * (1.0 - smoothstep(0.84, 1.0, s)),
        tip_ext=(0.0, 10.0 if length > 45.0 else 5.5),
    )
    body_p = ribbon_polygon(spine, wl, wr, tip_ext=(0.0, 2.0))

    # Bright red (`crimsonlit`) ONLY on the outer hooked tip (~last 44% of the flame tongue!)
    tip_start = max(2, int(n * 0.50))
    tip_spine = spine[tip_start:]
    tip_p = ribbon_polygon(
        tip_spine,
        lambda u: wl(lerp(0.50, 1.0, u)) * (0.90 * smoothstep(0.0, 0.22, u)),
        lambda u: wr(lerp(0.50, 1.0, u)) * (0.90 * smoothstep(0.0, 0.22, u)),
        tip_ext=(0.0, 4.0),
    )
    return ink_p, body_p, tip_p


def build_enso_flame_horn(cx, cy, r_base, root_ang_deg, side, length, breath, t, pal):
    """Build ONE horn-like long flame tongue growing seamlessly OUT of the Phase III enso in the SAME bristle brushwork!

    Returns (ink_polys, fill_polys_with_color) to merge directly into draw_enso_passes so there is zero seam!
    """
    a0 = math.radians(root_ang_deg)
    rm = enso_centerline(cx, cy, r_base, a0)
    bx = cx + math.cos(a0) * (rm - 2.0)
    by = cy + math.sin(a0) * (rm - 2.0)

    # Sweeping horn-like flame curve: erupts tangentially-upward from the enso, flares outward, hooks inward at the tip
    ctrl = [
        (bx, by),
        (bx + side * 46.0, by - 36.0),
        (bx + side * 78.0, by - (98.0 + 6.0 * breath)),
        (bx + side * 56.0, by - (168.0 + 10.0 * breath)),
        (bx + side * 22.0, by - (length + 12.0 * breath)),
    ]
    base_spine = catmull_chain(ctrl, steps=8)
    ss, T, N = spine_frames(base_spine)

    # 4 bristle strands in the exact same sumi-e hand as the enso: dark winedark/lining core + thin crimson outer lick + bright tip!
    strand_specs = [
        # (offset_frac, s_end, col_key, w_mult)
        (-0.55, 0.96, 'lining',   0.52),
        (-0.12, 1.00, 'winedark', 0.62),
        (0.32,  0.88, 'wine',     0.48),
        (0.68,  0.74, 'crimson',  0.32),
    ]
    ink_polys = []
    fill_items = []
    for idx, (u_off, s_en, col_key, wm) in enumerate(strand_specs):
        pts = []
        ws = []
        n_pts = len(base_spine)
        for i in range(n_pts):
            s = ss[i]
            if s > s_en:
                break
            u = s / s_en
            # Tapered horn-tongue width: broad where it grows out of the enso (~24 px), tapering to a sharp brush flick!
            tot_w = 26.0 * ((1.0 - s) ** 0.78) * (1.0 + 0.18 * math.sin(math.pi * s))
            dry = smoothstep(0.55, 0.98, u)
            nx, ny = N[i]
            # Spine rises (dy < 0) => N points RIGHT (+x); mirror u_off by side so lit edge sits on inner horn curve
            off = (-side * u_off) * tot_w * 0.48 + (-side * u_off) * 4.5 * dry + math.sin(s * 9.0 - math.tau * t + idx) * 2.2 * s
            pts.append((base_spine[i][0] + nx * off, base_spine[i][1] + ny * off))
            ws.append(max(0.4, tot_w * wm * 0.45 * (1.0 - 0.45 * dry)))
        if len(pts) < 4:
            continue

        def mk_w(extra, ws_loc=ws):
            m = len(ws_loc) - 1
            def fn(frac):
                j = min(m, max(0, int(frac * m)))
                env = 1.0 - smoothstep(0.84, 1.0, frac)
                return ws_loc[j] + extra * env
            return fn

        ink_polys.append(ribbon_polygon(pts, mk_w(2.4), mk_w(2.2), tip_ext=(0.0, 12.0)))
        fill_items.append((ribbon_polygon(pts, mk_w(0.0), mk_w(0.0), tip_ext=(0.0, 3.0)), pal[col_key]))

    # Bright red (`crimsonlit`) flame tip ONLY on the top ~32% of the main horn tongue!
    tip_idx = int(len(base_spine) * 0.64)
    tip_spine = base_spine[tip_idx:]
    tip_poly = ribbon_polygon(
        tip_spine,
        lambda u: 5.2 * ((1.0 - u) ** 0.85) * smoothstep(0.0, 0.25, u),
        lambda u: 4.0 * ((1.0 - u) ** 0.85) * smoothstep(0.0, 0.25, u),
        tip_ext=(0.0, 5.0),
    )
    fill_items.append((tip_poly, pal['crimsonlit']))
    return ink_polys, fill_items


def draw_rhomb_ember(cv, cx, cy, size, angle, pal, hot_pink=False):
    """Small flat rhomb ember in dark/bright red and hot pink with crisp dark ink contour (a dozen at most)."""
    if size < 3.5:
        return
    ca, sa = math.cos(angle), math.sin(angle)
    al, aw = size * 1.12, size * 0.50
    ink = min(2.0, size * 0.22)
    outer = [
        (cx + ca * (al + ink), cy + sa * (al + ink)),
        (cx - sa * (aw + ink * 0.85), cy + ca * (aw + ink * 0.85)),
        (cx - ca * (al + ink), cy - sa * (al + ink)),
        (cx + sa * (aw + ink * 0.85), cy - ca * (aw + ink * 0.85)),
    ]
    inner = [
        (cx + ca * al, cy + sa * al),
        (cx - sa * aw, cy + ca * aw),
        (cx - ca * al, cy - sa * al),
        (cx + sa * aw, cy - ca * aw),
    ]
    cv.poly(outer, pal['seam'])
    cv.poly(inner, pal['crimson'] if not hot_pink else pal['pink'])
    cv.poly([inner[0], inner[1], inner[2]], pal['crimsonlit'] if not hot_pink else pal['sakura'])


# ---- ground: filled flat pool of dark brushed ink (winedark & seam) + resting whole petals (kept!) -------------------
def draw_ground_pool(cv, t, phase, pal, layer):
    """Filled flat pool of dark brushed ink (winedark and seam) with ragged brush ends, and whole sakura petals resting on it."""
    cx, cy = FEET_X + 18.0, FEET_Y + 5.0
    rx = {1: 232.0, 2: 266.0, 3: 296.0}[phase]
    ry = {1: 26.0, 2: 31.0, 3: 35.0}[phase]
    wob = math.sin(math.tau * t)

    def ell_pt(a, r_scale=1.0):
        return (cx + math.cos(a) * rx * r_scale, cy + math.sin(a) * ry * r_scale)

    if layer == 'back':
        pool_pts = []
        n_top = 36
        for i in range(n_top + 1):
            a = lerp(-0.18, -math.pi + 0.18, i / n_top)
            rr = 1.0 + 0.045 * math.sin(a * 5.0 + 0.6) + 0.025 * math.cos(a * 9.0)
            pool_pts.append((cx + math.cos(a) * rx * rr, cy + math.sin(a) * ry * rr))

        for bx_f, by_f in ((-1.22, -0.52), (-0.98, -0.32), (-1.32, -0.14), (-1.02, 0.04), (-1.26, 0.24), (-0.96, 0.42), (-1.14, 0.58)):
            pool_pts.append((cx + bx_f * rx, cy + by_f * ry))

        for i in range(n_top + 1):
            a = lerp(math.pi - 0.18, 0.18, i / n_top)
            rr = 1.0 + 0.045 * math.sin(a * 5.0 - 0.4) + 0.025 * math.cos(a * 8.0)
            pool_pts.append((cx + math.cos(a) * rx * rr, cy + math.sin(a) * ry * rr))

        for bx_f, by_f in ((1.16, 0.54), (0.98, 0.36), (1.30, 0.16), (1.02, -0.02), (1.24, -0.22), (0.98, -0.38), (1.12, -0.52)):
            pool_pts.append((cx + bx_f * rx, cy + by_f * ry))

        cv.poly(pool_pts, pal['seam'])

        inner_pts = []
        rx_i, ry_i = rx * 0.88, ry * 0.76
        for i in range(32):
            a = lerp(-0.14, -math.pi + 0.14, i / 31)
            rr = 1.0 + 0.05 * math.sin(a * 6.0)
            inner_pts.append((cx + math.cos(a) * rx_i * rr, cy + math.sin(a) * ry_i * rr))
        inner_pts.extend([
            (cx - rx_i * 1.16, cy - ry_i * 0.22),
            (cx - rx_i * 0.96, cy + ry_i * 0.02),
            (cx - rx_i * 1.12, cy + ry_i * 0.28),
        ])
        for i in range(32):
            a = lerp(math.pi - 0.14, 0.14, i / 31)
            rr = 1.0 + 0.05 * math.sin(a * 6.0 + 1.0)
            inner_pts.append((cx + math.cos(a) * rx_i * rr, cy + math.sin(a) * ry_i * rr))
        inner_pts.extend([
            (cx + rx_i * 1.14, cy + ry_i * 0.22),
            (cx + rx_i * 0.96, cy - ry_i * 0.04),
            (cx + rx_i * 1.10, cy - ry_i * 0.26),
        ])
        cv.poly(inner_pts, pal['winedark'])

        flicks = [
            (cx - rx * 1.34, cy - ry * 0.28, -32.0, -3.0),
            (cx - rx * 1.28, cy + ry * 0.34, -26.0, 2.5),
            (cx + rx * 1.32, cy + ry * 0.24, 30.0, 2.0),
            (cx + rx * 1.24, cy - ry * 0.36, 24.0, -2.5),
        ]
        for fx, fy, fdx, fdy in flicks:
            ang = math.atan2(fdy, fdx) + 0.02 * wob
            flen = math.hypot(fdx, fdy)
            cv.poly([
                (fx, fy),
                (fx + math.cos(ang) * flen * 0.45 - math.sin(ang) * 3.2, fy + math.sin(ang) * flen * 0.45 + math.cos(ang) * 3.2),
                (fx + math.cos(ang) * flen, fy + math.sin(ang) * flen),
                (fx + math.cos(ang) * flen * 0.45 + math.sin(ang) * 2.4, fy + math.sin(ang) * flen * 0.45 - math.cos(ang) * 2.4),
            ], pal['seam'])

        rear_petals = [(-2.52, 0.72, 34.0, 0.30), (-0.58, 0.70, 32.0, 2.45)]
        if phase >= 2:
            rear_petals.extend([(-1.82, 0.78, 35.0, -0.45), (-0.18, 0.85, 30.0, 1.15)])
        if phase == 3:
            rear_petals.extend([(-2.82, 0.84, 34.0, 0.75), (-1.10, 0.68, 31.0, 2.75)])
        for idx, (ang, rs, plen, rot) in enumerate(rear_petals):
            px, py = ell_pt(ang, rs)
            shiver = 0.04 * math.sin(math.tau * t + idx * 1.9)
            draw_sakura_petal(cv, px, py, plen, rot + shiver, 0.15, pal, phase, torn=False, ink_w=1.9, flat_y=0.52)

    else:
        front_petals = [(2.22, 0.74, 36.0, -0.28), (0.74, 0.76, 33.0, 2.60)]
        if phase >= 2:
            front_petals.append((1.48, 0.80, 35.0, 0.38))
        if phase == 3:
            front_petals.append((2.68, 0.86, 33.0, 1.25))
        for idx, (ang, rs, plen, rot) in enumerate(front_petals):
            px, py = ell_pt(ang, rs)
            shiver = 0.03 * math.sin(math.tau * t + idx * 2.3 + 0.7)
            draw_sakura_petal(cv, px, py, plen, rot + shiver, 0.12, pal, phase, torn=False, ink_w=1.9, flat_y=0.52)


# ---- Phase I: The Silent Assassin (Quiet) ----------------------------------------------------------------------------
def draw_phase1(cv_back, cv_front, t, pal):
    """Quiet: dark enso crescent (~2/5 of circle behind shoulders/head) with 4 small thorns, 2 flowing twisted silk
    ribbons behind her, 7 small notched sakura petals drifting up-left (some edge-on), dark ground ink pool."""
    draw_ground_pool(cv_back, t, 1, pal, 'back')
    draw_ground_pool(cv_front, t, 1, pal, 'front')

    breath = math.sin(math.tau * t)
    cx, cy = 602.0, 638.0 + 3.5 * breath
    r_enso = 236.0

    # 1. Crescent (~2/5 of the enso = ~150 deg, sweeping from above her brow around behind her ponytail & left shoulder)
    strands, angles, r_mids, widths = build_enso_strands(
        cx, cy, r_enso,
        a_start_deg=-68.0 + 1.8 * breath,
        a_end_deg=-222.0 + 1.8 * breath,
        max_w=32.0, t=t, pal=pal, phase=1, n_strands=8,
    )
    draw_enso_passes(cv_back, strands, pal)

    # 4 small curved thorns along the outer edge of the crescent
    n_arc = len(angles) - 1
    for idx, (st, tlen, tw, tcurv) in enumerate(((0.18, 19.0, 6.2, 4.5), (0.34, 24.0, 7.6, 6.0),
                                                 (0.50, 22.0, 7.0, 5.5), (0.66, 17.0, 5.6, 4.0))):
        k = int(st * n_arc)
        a = angles[k]
        ca, sa = math.cos(a), math.sin(a)
        tx, ty = sa, -ca  # CCW tangent
        r_out = r_mids[k] + widths[k] * 0.44
        pulse = 1.0 + 0.05 * math.sin(math.tau * t - idx * 0.9)
        draw_small_thorn(cv_back, (cx + ca * r_out, cy + sa * r_out), (tx, ty), (ca, sa), tlen * pulse, tw, tcurv, pal)

    # 2. Two flowing twisted silk ribbons behind her (loose S-curves, travelling curl, NO hard joints/creases!)
    # Left ribbon: rises from behind her rear hem, flows loosely out and up under her ponytail
    draw_twisted_silk(
        cv_back,
        [(565.0, 1068.0), (495.0, 1012.0), (420.0, 938.0), (438.0, 845.0), (378.0, 765.0), (328.0, 695.0)],
        w_max=14.0, turns=2.0, phi0=0.4, t=t, pal=pal, phase=1, sway_amp=12.0, sway_ph=0.0,
    )
    # Right ribbon: rises quietly behind her front hem and curls below her front fan
    draw_twisted_silk(
        cv_back,
        [(728.0, 1065.0), (792.0, 1015.0), (856.0, 948.0), (838.0, 868.0), (882.0, 796.0), (858.0, 738.0)],
        w_max=13.5, turns=1.8, phi0=2.3, t=t, pal=pal, phase=1, sway_amp=11.0, sway_ph=2.8,
    )

    # 3. Seven small notched sakura petals drifting up-left at varied 3D turns & edge-on (5 back, 2 low front)
    petals = [
        (780.0, 985.0, -400.0, -520.0, 32.0, 0.08, 26.0, 0.55, 1, False),
        (515.0, 940.0, -295.0, -445.0, 30.0, 0.24, 24.0, 1.48, 1, False),
        (865.0, 885.0, -270.0, -430.0, 28.0, 0.42, 22.0, 0.90, -1, False),
        (615.0, 790.0, -345.0, -455.0, 32.0, 0.60, 28.0, 1.50, 1, False),
        (735.0, 695.0, -325.0, -405.0, 29.0, 0.80, 24.0, 0.92, -1, False),
        # Low front petals (strictly y >= 960)
        (820.0, 1095.0, -365.0, -118.0, 32.0, 0.30, 13.0, 0.88, 1, True),
        (725.0, 1072.0, -325.0, -105.0, 30.0, 0.76, 12.0, 1.46, -1, True),
    ]
    for idx, (x0, y0, dx, dy, sz, off, amp, t0, t_turns, is_front) in enumerate(petals):
        u = (t + off) % 1.0
        vis = bell_window(u, 0.14, 0.18)
        if vis <= 0.03:
            continue
        px = x0 + dx * u + math.sin(math.tau * u + idx * 1.4) * amp
        py = y0 + dy * u + math.cos(math.tau * u * 2.0 + idx) * (amp * 0.24)
        ang = math.atan2(dy, dx) + 0.55 * math.sin(math.tau * u + idx)
        tilt = t0 + math.tau * u * t_turns
        draw_sakura_petal(
            cv_front if is_front else cv_back,
            px, py, sz * (0.32 + 0.68 * vis), ang, tilt, pal, phase=1, ink_w=1.9,
        )


# ---- Phase II: The Crimson Petal (The Enso BLOOMS!) ------------------------------------------------------------------
def draw_phase2(cv_back, cv_front, t, pal):
    """Blooming: dark nearly-closed 8-bristle enso behind her shoulders/head (her ponytail & open fans break out over it!),
    4-5 whole akari_kit sakura blossoms (60-110 px, two overlapping!) + buds & single petals riding smoothly along the ring,
    petals streaming up-left off them, and 3 flowing twisted silk ribbons (2 back, 1 low front before her boots)."""
    draw_ground_pool(cv_back, t, 2, pal, 'back')
    draw_ground_pool(cv_front, t, 2, pal, 'front')

    breath = math.sin(math.tau * t)
    cx, cy = 602.0, 640.0 + 3.5 * breath
    r_enso = 242.0

    # 1. Nearly closed dark 8-bristle enso (~318 deg, thickest ~35 px at upper-left crest, dry-brush slits into open gap!)
    strands, _, _, _ = build_enso_strands(
        cx, cy, r_enso,
        a_start_deg=-18.0 + 1.6 * breath,
        a_end_deg=-336.0 + 1.6 * breath,
        max_w=35.0, t=t, pal=pal, phase=2, n_strands=8,
    )
    draw_enso_passes(cv_back, strands, pal)

    # 2. Three flowing twisted silk ribbons (2 behind her, 1 passing low before her boots — NO joints, NO crease lines!)
    draw_twisted_silk(
        cv_back,
        [(545.0, 1072.0), (435.0, 1020.0), (318.0, 945.0), (262.0, 825.0), (312.0, 705.0), (255.0, 585.0), (305.0, 488.0)],
        w_max=16.5, turns=2.2, phi0=0.2, t=t, pal=pal, phase=2, sway_amp=16.0, sway_ph=0.0,
    )
    draw_twisted_silk(
        cv_back,
        [(745.0, 1068.0), (855.0, 1018.0), (962.0, 932.0), (995.0, 808.0), (945.0, 685.0), (1002.0, 565.0), (955.0, 468.0)],
        w_max=15.5, turns=2.1, phi0=2.1, t=t, pal=pal, phase=2, sway_amp=15.0, sway_ph=2.5,
    )
    # 3rd ribbon passes low before her boots (`front` layer, strictly below y=960!)
    draw_twisted_silk(
        cv_front,
        [(878.0, 1076.0), (775.0, 1032.0), (660.0, 1054.0), (545.0, 1022.0), (438.0, 1050.0), (355.0, 1024.0)],
        w_max=13.5, turns=1.8, phi0=1.2, t=t, pal=pal, phase=2, sway_amp=10.0, sway_ph=4.2,
    )

    # 3. Whole sakura blossoms (akari_kit.blossom, 60-110 px, two overlapping!), buds & single petals riding along the enso!
    # 4 primary blossom slots spaced 90 deg apart: shifting by +1 slot (90 deg) over t in [0, 1) -> 100% seamless loop!
    # Size & overlapping companion blossom depend ONLY on ring angle -> zero pop when slot k becomes slot k+1!
    n_slots = 4
    step_a = math.tau / n_slots
    base_a = math.radians(-148.0)

    def ring_pt(ang, r_off=0.0):
        rr = enso_centerline(cx, cy, r_enso, ang) + r_off
        return (cx + math.cos(ang) * rr, cy + math.sin(ang) * rr)

    def on_stroke(ang):
        """0 where the stroke is open or down to its last hairs, 1 where it carries a flower. Flowers close as they come to the gap, and open again past it."""
        return smoothstep(0.62, 1.02, abs(((ang - math.radians(28.0) + math.pi) % math.tau) - math.pi))

    # Small closed sakura buds and single petals riding between the main blossoms along the enso
    for k in range(n_slots):
        a_bud = base_a + (k + t + 0.36) * step_a
        gap_vis = on_stroke(a_bud)
        if gap_vis > 0.08:
            bx, by = ring_pt(a_bud, 15.0)
            draw_sakura_bud(cv_back, bx, by, 32.0 * gap_vis, a_bud + 0.55, pal, ink_w=2.0)

        a_sp = base_a + (k + t + 0.66) * step_a
        g2_vis = on_stroke(a_sp)
        if g2_vis > 0.08:
            px, py = ring_pt(a_sp, -10.0)
            draw_sakura_petal(cv_back, px, py, 32.0 * g2_vis, a_sp + 1.2, 0.5 + a_sp * 2.0, pal, phase=2, ink_w=1.9)

    # Main 4 blossoms + 1 overlapping companion bloom swelling smoothly at the upper-left crest (~ -140 deg)!
    blossom_list = []
    for k in range(n_slots):
        a = base_a + (k + t) * step_a
        # Smooth size variation around the ring: 108 px at upper-left crest, 84 px at top/bottom, 64 px near right gap!
        da_crest = ((a + math.radians(135.0) + math.pi) % math.tau) - math.pi
        crest_boost = math.exp(-(da_crest / 0.95) ** 2)
        diam = (68.0 + 42.0 * crest_boost) * on_stroke(a)   # up to 110 px across
        if diam < 9.0:
            continue
        bx, by = ring_pt(a, 6.0 * math.sin(a * 2.0))
        turn = a * 1.0 + 0.35 * math.sin(a * 2.0)
        blossom_list.append((diam, bx, by, turn))

        # Companion overlapping blossom tucked right beside any main blossom crossing the upper-left / top crest!
        pair_env = math.exp(-(((a + math.radians(122.0) + math.pi) % math.tau) - math.pi) ** 2 / (0.62 ** 2))
        if pair_env > 0.12:
            a2 = a + 0.24
            p_diam = 74.0 * smoothstep(0.12, 0.72, pair_env)
            px2, py2 = ring_pt(a2, 22.0)
            blossom_list.append((p_diam, px2, py2, -a2 * 1.0 + 0.8))

    # Draw smaller blossoms behind larger ones so the overlapping pair layers cleanly like real sakura clusters!
    blossom_list.sort(key=lambda item: item[0])
    for diam, bx, by, turn in blossom_list:
        draw_akari_blossom(cv_back, bx, by, diam, turn, pal, ink_w=2.2)

    # 4. Twelve loose sakura petals streaming off the blossoms up and to the left (9 back, 3 low front)
    stream_petals = [
        # (start_ang_deg, dx, dy, sz, off, amp, t0, t_turns, is_front)
        (-145.0, -295.0, -230.0, 32.0, 0.04, 24.0, 0.45, 1, False),
        (-112.0, -320.0, -245.0, 30.0, 0.15, 22.0, 1.48, 1, False),   # edge-on
        (-78.0,  -345.0, -235.0, 31.0, 0.27, 26.0, 0.82, -1, False),
        (-182.0, -265.0, -240.0, 29.0, 0.39, 22.0, 1.52, 1, False),   # edge-on
        (-38.0,  -310.0, -260.0, 28.0, 0.51, 24.0, 0.50, 1, False),
        (145.0,  -285.0, -290.0, 31.0, 0.63, 26.0, 1.15, -1, False),
        (102.0,  -330.0, -310.0, 30.0, 0.75, 24.0, 1.46, 1, False),   # edge-on
        (48.0,   -315.0, -270.0, 28.0, 0.87, 22.0, 0.68, -1, False),
        (-155.0, -260.0, -170.0, 27.0, 0.94, 20.0, 0.30, 1, False),
        # Low front petals streaming up-left across lower skirt/boots (strictly y >= 955)
        (850.0,  -385.0, -110.0, 33.0, 0.18, 13.0, 0.55, 1, True),
        (745.0,  -355.0, -98.0,  30.0, 0.52, 12.0, 1.47, -1, True),   # edge-on front
        (910.0,  -410.0, -115.0, 31.0, 0.84, 14.0, 0.80, 1, True),
    ]
    for idx, (src, dx, dy, sz, off, amp, t0, t_turns, is_front) in enumerate(stream_petals):
        u = (t + off) % 1.0
        vis = bell_window(u, 0.14, 0.18)
        if vis <= 0.03:
            continue
        if is_front:
            x0, y0 = src, 1086.0 - (idx % 3) * 14.0
        else:
            x0, y0 = ring_pt(math.radians(src), 12.0)
        px = x0 + dx * u + math.sin(math.tau * u * 2.0 + idx * 1.3) * amp
        py = y0 + dy * u + math.cos(math.tau * u + idx) * (amp * 0.25)
        ang = math.atan2(dy, dx) + 0.55 * math.sin(math.tau * u + idx)
        tilt = t0 + math.tau * u * t_turns
        draw_sakura_petal(
            cv_front if is_front else cv_back,
            px, py, sz * (0.32 + 0.68 * vis), ang, tilt, pal, phase=2, ink_w=1.9,
        )


# ---- Phase III: The Demon of Petals (Burning Enso + 3 Spider Lilies + Brushwork Flame Horns) -------------------------
def draw_phase3(cv_back, cv_front, t, pal):
    """Demon of Petals: dark burning 8-bristle enso with varied outer hooked flames (20-90 px, bright red ONLY at tips),
    two flame-tongue horns growing directly out of the enso in the SAME brushwork, 3 spider lilies (110-150 px, 10 recurved
    petals + curling stamens, dark red with bright tips), 3 flowing twisted silk ribbons, torn petals & <= 12 rhomb embers."""
    draw_ground_pool(cv_back, t, 3, pal, 'back')
    draw_ground_pool(cv_front, t, 3, pal, 'front')

    breath = math.sin(math.tau * t)
    cx, cy = 602.0, 640.0 + 3.5 * breath
    r_enso = 248.0

    # 1. Build the dark burning 8-bristle enso (~316 deg, thickest ~36 px, open dry-brush tail!)
    strands, angles, r_mids, widths = build_enso_strands(
        cx, cy, r_enso,
        a_start_deg=-18.0 + 1.6 * breath,
        a_end_deg=-334.0 + 1.6 * breath,
        max_w=36.0, t=t, pal=pal, phase=3, n_strands=8,
    )

    # 2. Build the two horn-like flame tongues growing directly OUT of the enso behind her head in the SAME brushwork!
    h_ink_l, h_fill_l = build_enso_flame_horn(cx, cy, r_enso, -118.0, side=-1, length=215.0, breath=breath, t=t, pal=pal)
    h_ink_r, h_fill_r = build_enso_flame_horn(cx, cy, r_enso, -64.0,  side=1,  length=210.0, breath=breath, t=t, pal=pal)

    # 3. Build flat flames of VERY DIFFERENT lengths (20 to 90 px) along the outer edge of the ring, bent the way it turns!
    # Colour order: dark red body (`winedark`/`wine`) fused into enso, bright red (`crimsonlit`) ONLY at the hooked tips!
    flame_specs = (
        # (s_frac along enso, base_len, base_w, wave_off) — dramatically varied 20..90 px!
        (0.07, 36.0, 15.0, 0.2),
        (0.13, 82.0, 25.0, 1.1),
        (0.19, 24.0, 12.0, 2.4),
        (0.26, 56.0, 19.0, 3.2),
        (0.32, 90.0, 27.0, 0.8),
        (0.38, 22.0, 12.0, 4.1),
        (0.45, 72.0, 23.0, 1.9),
        (0.51, 32.0, 14.0, 5.0),
        (0.57, 86.0, 25.0, 2.8),
        (0.64, 26.0, 13.0, 0.5),
        (0.70, 62.0, 21.0, 3.7),
        (0.76, 42.0, 16.0, 4.6),
        (0.82, 24.0, 12.0, 1.5),
    )
    n_arc = len(angles) - 1
    extra_ink = list(h_ink_l) + list(h_ink_r)
    extra_fill = []
    flame_tips = []

    for idx, (sf, flen, fw, woff) in enumerate(flame_specs):
        k = min(n_arc, max(1, int(sf * n_arc)))
        a = angles[k]
        ca, sa = math.cos(a), math.sin(a)
        # Keep the crown gap right between the two flame horns (-92 deg) low so the horns dominate!
        da_top = ((a + math.radians(92.0) + math.pi) % math.tau) - math.pi
        if abs(da_top) < 0.22:
            flen *= 0.42
            fw *= 0.65
        wph = math.tau * t * 2.0 + woff
        pulse = 0.86 + 0.22 * math.sin(wph)
        # Anchor right on the outer edge of the enso so flames erupt clearly OUTWARD and bend CCW the way the ring turns!
        r_root = r_mids[k] + widths[k] * 0.36
        base = (cx + ca * r_root, cy + sa * r_root)
        ink_p, body_p, tip_p = build_outer_flame_polys(base, a, flen * pulse, fw, hook_dir=-1, wave_phase=wph, pal=pal)
        extra_ink.append(ink_p)
        extra_fill.append((body_p, pal['winedark'] if idx % 2 == 0 else pal['wine']))
        flame_tips.append((tip_p, pal['crimsonlit']))

    extra_fill.extend(h_fill_l)
    extra_fill.extend(h_fill_r)
    extra_fill.extend(flame_tips)

    # Render enso + flame tongues + brushwork flame horns in ONE unified 2-pass ink/fill draw (zero seam!)
    draw_enso_passes(cv_back, strands, pal, extra_ink=extra_ink, extra_fill=extra_fill)

    # 4. Three flowing twisted silk ribbons (2 behind her, 1 passing low before her boots — dark winedark/wine + thin crimson edge!)
    draw_twisted_silk(
        cv_back,
        [(540.0, 1074.0), (425.0, 1022.0), (302.0, 945.0), (242.0, 820.0), (296.0, 695.0), (235.0, 575.0), (288.0, 472.0)],
        w_max=17.5, turns=2.3, phi0=0.3, t=t, pal=pal, phase=3, sway_amp=17.0, sway_ph=0.0,
    )
    draw_twisted_silk(
        cv_back,
        [(752.0, 1070.0), (868.0, 1020.0), (976.0, 930.0), (1012.0, 804.0), (958.0, 680.0), (1018.0, 558.0), (972.0, 456.0)],
        w_max=16.5, turns=2.2, phi0=2.4, t=t, pal=pal, phase=3, sway_amp=16.0, sway_ph=2.7,
    )
    draw_twisted_silk(
        cv_front,
        [(895.0, 1078.0), (785.0, 1032.0), (662.0, 1056.0), (542.0, 1022.0), (428.0, 1052.0), (342.0, 1026.0)],
        w_max=14.0, turns=1.9, phi0=1.4, t=t, pal=pal, phase=3, sway_amp=11.0, sway_ph=4.4,
    )

    # 5. THREE spider lilies (Higanbana, 110 to 150 px across!) blooming on the burning enso:
    # 10 recurved petals + 6 long curling stamens, dark red (`winedark`/`wine`) with bright tips (`crimsonlit`)!
    # Placed in a clean asymmetric triangle clear of both open fans so every spider lily reads cleanly!
    lily_placements = (
        # (enso_angle_deg, span_px, aim_offset_rad, seed)
        (-146.0, 148.0, -0.15, 0.0),   # upper-left crown above ponytail
        (-42.0,  118.0,  0.14, 2.1),   # upper-right crown cleanly above front fan
        (46.0,   130.0,  0.22, 4.2),   # lower-right flank cleanly below front fan & right of skirt
    )
    for ang_d, span, aim_off, sd in lily_placements:
        a = math.radians(ang_d) + 0.02 * math.sin(math.tau * t + sd)
        rr = enso_centerline(cx, cy, r_enso, a) + 12.0
        lx, ly = cx + math.cos(a) * rr, cy + math.sin(a) * rr
        draw_spider_lily(cv_back, lx, ly, span, a + aim_off, t, pal, seed=sd)

    # 6. Seven loose torn & tumbling sakura petals drifting up-left (5 back, 2 low front)
    petals = [
        (460.0, 965.0, -240.0, -490.0, 32.0, 0.08, 28.0, 0.60, 1, True, False),
        (845.0, 945.0, -210.0, -470.0, 30.0, 0.26, 26.0, 1.48, 1, True, False),
        (375.0, 815.0, -195.0, -445.0, 31.0, 0.46, 24.0, 0.90, -1, False, False),
        (785.0, 725.0, -265.0, -420.0, 29.0, 0.66, 26.0, 1.50, 1, True, False),
        (520.0, 610.0, -230.0, -340.0, 30.0, 0.84, 24.0, 0.55, -1, True, False),
        # Low front torn petals (strictly y >= 960)
        (855.0, 1094.0, -390.0, -108.0, 32.0, 0.18, 13.0, 0.58, 1, True, True),
        (755.0, 1072.0, -335.0, -96.0,  30.0, 0.68, 12.0, 1.46, -1, False, True),
    ]
    for idx, (x0, y0, dx, dy, sz, off, amp, t0, t_turns, is_torn, is_front) in enumerate(petals):
        u = (t + off) % 1.0
        vis = bell_window(u, 0.14, 0.18)
        if vis <= 0.03:
            continue
        px = x0 + dx * u + math.sin(math.tau * u * 2.0 + idx * 1.3) * amp
        py = y0 + dy * u + math.cos(math.tau * u + idx) * (amp * 0.24)
        ang = math.atan2(dy, dx) + 0.65 * math.sin(math.tau * u * 2.0 + idx)
        tilt = t0 + math.tau * u * t_turns
        draw_sakura_petal(
            cv_front if is_front else cv_back,
            px, py, sz * (0.32 + 0.68 * vis), ang, tilt, pal, phase=3, torn=is_torn, ink_w=1.9,
        )

    # 7. Ten small flat rhomb embers (a dozen at most, in red and hot pink — zero gold stars!)
    embers = [
        (365.0, 935.0, -110.0, -455.0, 11.5, 0.05, 20.0, False, False),
        (885.0, 925.0, 85.0,   -440.0, 11.0, 0.18, 18.0, True,  False),
        (315.0, 720.0, -85.0,  -385.0, 10.5, 0.31, 16.0, True,  False),
        (920.0, 705.0, 75.0,   -375.0, 12.0, 0.44, 18.0, False, False),
        (455.0, 440.0, -95.0,  -265.0, 11.0, 0.58, 16.0, True,  False),
        (785.0, 435.0, 90.0,   -260.0, 10.5, 0.72, 16.0, False, False),
        (602.0, 325.0, -24.0,  -170.0, 12.0, 0.86, 13.0, True,  False),
        (625.0, 335.0, 32.0,   -175.0, 10.0, 0.39, 13.0, False, False),
        # Two low foreground rhomb embers beside her boots
        (445.0, 1104.0, -62.0, -105.0, 10.5, 0.24, 9.0, False, True),
        (885.0, 1104.0, 62.0,  -108.0, 10.0, 0.68, 9.0, True,  True),
    ]
    for idx, (x0, y0, dx, dy, sz, off, amp, is_pink, is_front) in enumerate(embers):
        u = (t + off) % 1.0
        vis = bell_window(u, 0.15, 0.20)
        if vis <= 0.04:
            continue
        px = x0 + dx * u + math.sin(math.tau * u * 2.0 + idx * 1.9) * amp
        py = y0 + dy * u
        ang = math.atan2(dy, dx) + 0.35 * math.cos(math.tau * u * 2.0 + idx)
        draw_rhomb_ember(cv_front if is_front else cv_back, px, py, sz * vis, ang, pal, hot_pink=is_pink)


DRAWERS = {1: draw_phase1, 2: draw_phase2, 3: draw_phase3}


# ---- rendering & composition -----------------------------------------------------------------------------------------
def render_frame(phase, frame_idx, size=CANVAS, ss=3):
    t = (frame_idx % FRAMES) / float(FRAMES)
    pal = palette(phase)
    cv_back = CelCanvas(size=size, ss=ss)
    cv_front = CelCanvas(size=size, ss=ss)
    DRAWERS[phase](cv_back, cv_front, t, pal)
    return cv_back.finish(), cv_front.finish()


def render_loops(out_dir, phases=(1, 2, 3), draft=False, ss=3, frames=None):
    out_dir = Path(out_dir)
    out_dir.mkdir(parents=True, exist_ok=True)
    size = round((CELL // 2) * 1.7) if draft else CANVAS
    frame_list = list(range(FRAMES)) if frames is None else frames
    for p in phases:
        for i in frame_list:
            back, front = render_frame(p, i, size=size, ss=ss)
            back.save(out_dir / f'phase{p}_back_{i:02d}.png')
            front.save(out_dir / f'phase{p}_front_{i:02d}.png')
        print(f'phase {p}: wrote {len(frame_list)} back+front frames ({size}x{size}) -> {out_dir}')


def compose_one(back_im, akari_im, front_im, ground):
    """Composite back + Akari + front over an opaque RGB ground colour."""
    w, h = back_im.size
    if akari_im.size != (w, h):
        akari_im = akari_im.resize((w, h), Image.Resampling.LANCZOS)
    if front_im.size != (w, h):
        front_im = front_im.resize((w, h), Image.Resampling.LANCZOS)
    base = Image.new('RGBA', (w, h), (*ground, 255))
    base.alpha_composite(back_im)
    base.alpha_composite(akari_im)
    base.alpha_composite(front_im)
    return base.convert('RGB')


def akari_for_phase(akari_dir, phase):
    names = {1: 'Look_00.png', 2: 'Look@crimson_00.png', 3: 'Look@demon_00.png'}
    p = Path(akari_dir) / names[phase]
    if not p.exists():
        raise FileNotFoundError(f'Missing Akari render {p}. Run akari_proof.py look first.')
    return Image.open(p).convert('RGBA')


def build_composites(out_dir, akari_dir=None, phases=(1, 2, 3), frame_idx=0, make_gifs=True, gif_size=653):
    """Build aura_sheet.png (3 phases x 2 grounds), aura_sheet_half.png (384 px/cell view), and phase GIFs."""
    out_dir = Path(out_dir)
    akari_dir = Path(akari_dir) if akari_dir else (out_dir / 'akari')

    rows_full = []
    for ground in (MAUVE, DARK):
        cols = []
        for p in phases:
            b = Image.open(out_dir / f'phase{p}_back_{frame_idx:02d}.png').convert('RGBA')
            f = Image.open(out_dir / f'phase{p}_front_{frame_idx:02d}.png').convert('RGBA')
            ak = akari_for_phase(akari_dir, p)
            cols.append(compose_one(b, ak, f, ground))
        rows_full.append(cols)

    cell_w, cell_h = rows_full[0][0].size
    sheet = Image.new('RGB', (cell_w * len(phases), cell_h * 2), MAUVE)
    for r, row in enumerate(rows_full):
        for c, im in enumerate(row):
            sheet.paste(im, (c * cell_w, r * cell_h))
    sheet_path = out_dir / 'aura_sheet.png'
    sheet.save(sheet_path)
    print(f'wrote {sheet_path} ({sheet.width}x{sheet.height})')

    half_path = out_dir / 'aura_sheet_half.png'
    sheet.resize((sheet.width // 2, sheet.height // 2), Image.Resampling.LANCZOS).save(half_path)
    print(f'wrote {half_path} ({sheet.width // 2}x{sheet.height // 2})')

    if make_gifs:
        for p in phases:
            ak = akari_for_phase(akari_dir, p)
            gif_frames = []
            for i in range(FRAMES):
                bp = out_dir / f'phase{p}_back_{i:02d}.png'
                fp = out_dir / f'phase{p}_front_{i:02d}.png'
                if not bp.exists() or not fp.exists():
                    break
                b = Image.open(bp).convert('RGBA')
                f = Image.open(fp).convert('RGBA')
                comp = compose_one(b, ak, f, MAUVE)
                if gif_size and comp.width != gif_size:
                    comp = comp.resize((gif_size, gif_size), Image.Resampling.LANCZOS)
                gif_frames.append(comp.quantize(colors=256, method=Image.Quantize.MEDIANCUT, dither=Image.Dither.NONE))
            if len(gif_frames) == FRAMES:
                gp = out_dir / f'aura_phase{p}.gif'
                gif_frames[0].save(
                    gp, save_all=True, append_images=gif_frames[1:],
                    duration=round(1000 / FPS), loop=0, optimize=True,
                )
                print(f'wrote {gp} ({len(gif_frames)} frames @ {FPS} fps, {gif_size}x{gif_size})')


# ---- CLI -------------------------------------------------------------------------------------------------------------
def main(argv=None):
    argv = list(sys.argv[1:] if argv is None else argv)
    if argv and argv[0] == 'compose':
        ap = argparse.ArgumentParser(description='Compose Akari aura sheets and GIFs on mauve and dark grounds.')
        ap.add_argument('out', help='Folder containing phase*_back/front_*.png')
        ap.add_argument('--akari', default=None, help='Folder containing Look_00.png, Look@crimson_00.png, Look@demon_00.png')
        ap.add_argument('--phase', type=int, choices=(1, 2, 3), default=None)
        ap.add_argument('--frame', type=int, default=0)
        ap.add_argument('--no-gif', action='store_true')
        ap.add_argument('--gif-size', type=int, default=653)
        ns = ap.parse_args(argv[1:])
        phases = (ns.phase,) if ns.phase else (1, 2, 3)
        build_composites(ns.out, akari_dir=ns.akari, phases=phases, frame_idx=ns.frame, make_gifs=not ns.no_gif, gif_size=ns.gif_size)
        return

    ap = argparse.ArgumentParser(description="Draw Akari's cel-ink standing aura loops (transparent RGBA PNGs).")
    ap.add_argument('out', help='Output folder')
    ap.add_argument('--phase', type=int, choices=(1, 2, 3), default=None, help='Render only this phase (default: all 1, 2, 3)')
    ap.add_argument('--draft', action='store_true', help='Half size (384 px a cell -> 653x653)')
    ap.add_argument('--ss', type=int, default=3, choices=(2, 3, 4), help='Supersampling factor (default: 3)')
    ap.add_argument('--frames', default=None, help='Comma-separated frame indices to render (default: all 24)')
    ap.add_argument('--compose', nargs='?', const='', default=None, help='Also build aura_sheet.png and GIFs (optional akari dir)')
    ns = ap.parse_args(argv)

    phases = (ns.phase,) if ns.phase else (1, 2, 3)
    frames = [int(x) for x in ns.frames.split(',')] if ns.frames else None
    render_loops(ns.out, phases=phases, draft=ns.draft, ss=ns.ss, frames=frames)
    if ns.compose is not None:
        ak_dir = ns.compose or None
        build_composites(ns.out, akari_dir=ak_dir, phases=phases, frame_idx=(frames[0] if frames else 0), make_gifs=(frames is None))


if __name__ == '__main__':
    main()
