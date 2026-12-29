"""Render all nine player weapons from their real Blender models in Tools/kage_combat/.

Run headless with Blender 5.2:
    "C:/Program Files/Blender Foundation/Blender 5.2/blender.exe" -b --factory-startup --python-exit-code 1 -P Tools/weapon_art/render_weapons.py -- --out D:/kage_renders/ui/masters

Produces high-resolution, orthographic, cel-shaded, inked transparent PNGs in the output folder
(one master per weapon, plus tsubame_pair.png for the twin-blade Armory preview) along with
masters.json recording each weapon's bounding box and grip/guard pivot in pixels.
"""
import argparse
import json
import math
import sys
from pathlib import Path

import bmesh
import bpy
from mathutils import Euler, Matrix, Vector as V

REPO = Path(__file__).resolve().parents[2]
COMBAT = REPO / "Tools" / "kage_combat"
sys.path.insert(0, str(COMBAT))
sys.dont_write_bytecode = True

import look
from costume import X, Y, Z, grow, smooth, srgb
from parts import Solid
from characters import (
    kage_blades_parts,
    kage_iwakudaki_parts,
    kage_mizuchi_parts,
    kage_nichirin_parts,
    kage_onikiri_parts,
    kage_tsubame_parts,
    kage_yamigama_parts,
)
from characters.order_chainthrower_parts import bezier, walk


def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_EEVEE"
    scene.eevee.taa_render_samples = 32
    scene.render.film_transparent = True
    scene.render.image_settings.color_mode = "RGBA"
    scene.render.image_settings.file_format = "PNG"
    scene.view_settings.view_transform = "Standard"
    scene.view_settings.look = "None"
    # Match Tools/kage_combat/render.py cel-lighting direction relative to a -Y camera (+X right, +Z up)
    bpy.ops.object.light_add(type="SUN", location=(0.38, -0.45, 0.65))
    sun = bpy.context.object
    sun.rotation_euler = (-sun.location).to_track_quat("-Z", "Y").to_euler()
    sun.data.energy = 3.5
    sun.data.use_shadow = False
    return scene


def make_emission(name, color):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    nodes = m.node_tree.nodes
    e = nodes.new("ShaderNodeEmission")
    e.inputs[0].default_value = (*color, 1.0)
    m.node_tree.links.new(e.outputs[0], nodes["Material Output"].inputs[0])
    return m


def make_cel(name, rgb, unlit=False):
    c = srgb(rgb)
    m = make_emission(name, c)
    if not unlit:
        look.shade(m.node_tree, m.node_tree.nodes["Emission"], (*c, 1.0))
    return m


def make_ink_mat():
    m = make_emission("SumiInk", srgb((5, 4, 4)))
    m.use_backface_culling = True
    return m


def build_solid_object(name, solid, palette, unlit, ink_thickness, parent=None, loc=(0, 0, 0), rot=(0, 0, 0)):
    """Convert a parts.Solid to a Blender mesh with cel-shading and inverted-hull ink contour."""
    mat_map = {}
    materials = []
    for tone_name, rgb in palette.items():
        mat_map[tone_name] = len(materials)
        materials.append(make_cel(f"{name}_{tone_name}", rgb, unlit=tone_name in unlit))
    ink_idx = len(materials)
    materials.append(make_ink_mat())

    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata([tuple(v) for v in solid.vertices], [], solid.faces)
    for m in materials:
        mesh.materials.append(m)
    for poly, col_name in zip(mesh.polygons, solid.colors):
        poly.material_index = mat_map[col_name]

    bm = bmesh.new()
    bm.from_mesh(mesh)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(mesh)
    bm.free()

    ob = bpy.data.objects.new(name, mesh)
    bpy.context.scene.collection.objects.link(ob)
    if parent is not None:
        ob.parent = parent
    ob.location = loc
    ob.rotation_euler = rot

    if ink_thickness > 0:
        hull = ob.modifiers.new("InkContour", "SOLIDIFY")
        hull.use_flip_normals = True
        hull.use_rim = False
        hull.material_offset = 100  # clamps to last slot (ink)
        hull.thickness = -ink_thickness
    return ob


def add_flat_tassels(pen, origin_x, origin_z, colors):
    """Draw the two hanging pommel cords on Kagetsu and Shizuka in the blade's flat plane."""
    c_main, c_dark = colors
    paths = [
        [(origin_x - 0.04, origin_z - 0.04), (origin_x - 0.24, origin_z - 0.22),
         (origin_x - 0.34, origin_z - 0.50), (origin_x - 0.46, origin_z - 0.78)],
        [(origin_x - 0.02, origin_z - 0.06), (origin_x - 0.14, origin_z - 0.28),
         (origin_x - 0.18, origin_z - 0.56), (origin_x - 0.26, origin_z - 0.84)],
    ]
    for idx, (pts, col) in enumerate(zip(paths, (c_main, c_dark))):
        # Catmull-Rom smooth in 2D
        vecs = [V((p[0], 0.0, p[1])) for p in pts]
        sm = smooth(smooth(vecs))
        line = [(p.x, p.z) for p in sm]
        widths = [0.055 + 0.035 * (i / (len(line) - 1)) if i < len(line) - 1 else 0.02 for i in range(len(line))]
        # Build outline + fill
        up, down = [], []
        for i, (pt, w) in enumerate(zip(line, widths)):
            a, b = line[max(0, i - 1)], line[min(len(line) - 1, i + 1)]
            dx, dz = b[0] - a[0], b[1] - a[1]
            d = math.hypot(dx, dz) or 1.0
            up.append((pt[0] - dz / d * w * 0.5, pt[1] + dx / d * w * 0.5))
            down.append((pt[0] + dz / d * w * 0.5, pt[1] - dx / d * w * 0.5))
        poly = up + down[::-1]
        pen.inked(col, poly, 0.018 - idx * 0.006, line=0.028)


def build_mizuchi_silk():
    """Build Mizuchi's flowing blue silk streamer tied under the dragon head (NECK - 4.2)."""
    neck = kage_mizuchi_parts.NECK
    root = V((neck - 4.2, 0.0, -0.7))
    ctrl = [
        root,
        root + V((-4.8, 0.1, -2.6)),
        root + V((-10.5, 0.0, -3.4)),
        root + V((-16.5, -0.1, -5.8)),
        root + V((-22.5, 0.0, -7.2)),
        root + V((-28.5, 0.1, -6.4)),
    ]
    path = smooth(smooth(ctrl))
    n = len(path) - 1
    rings = []
    for i, p in enumerate(path):
        along = (path[min(n, i + 1)] - path[max(0, i - 1)]).normalized()
        across = Y.cross(along)
        across = across.normalized() if across.length > 0.2 else Z
        thick = along.cross(across).normalized()
        t = i / n
        # Swell gracefully from the knot, then taper cleanly to a forked silk tail
        half = (0.45 + 1.45 * math.sin(min(1.0, t * 1.35) * math.pi * 0.5)) * (1.0 - 0.85 * (t ** 2.4))
        tilt = 0.32 * math.sin(-5.2 * t)
        face = across * math.cos(tilt) + thick * math.sin(tilt)
        edge = thick * math.cos(tilt) - across * math.sin(tilt)
        rings.append([p + face * (s * half) + edge * h for s, h in ((-1, -0.16), (0, -0.22), (1, -0.16), (1, 0.16), (0, 0.22), (-1, 0.16))])
    ribbon = Solid()
    ribbon.loft(rings, lambda i, j: "tidesilk" if j in (0, 1, 4) else "tidesilkdark")
    return ribbon


def build_yamigama_chain_and_weight():
    """Build Yamigama's iron-and-violet chain draping cleanly below the handle, clear of the broken moon crest."""
    # Sickle is rotated 180 deg around X so crescent curves UP (+Z) and broken moon sits at x=16.5..33.4, z=-3.4..-9.8
    butt = V((-9.2, 0.0, 0.0))
    mid_dip = V((-2.5, 0.0, -21.0))
    end = V((10.5, 0.0, -16.8))
    pts = bezier(butt, mid_dip, end, 44)
    links = walk(pts, kage_yamigama_parts.PITCH)

    chain = Solid()
    for i, (c, along) in enumerate(links):
        along = along.normalized()
        # Even links show broad face toward -Y camera, odd links show edge
        side = along.cross(Y).normalized() if i % 2 == 0 else Y
        tone = "reapviolet" if i % 7 == 3 else ("reapiron" if i % 2 else "reapironlit")
        ring_pts = [
            c + along * math.cos(math.pi * k / 6.0) * (kage_yamigama_parts.LONG * 0.5)
            + side * math.sin(math.pi * k / 6.0) * (kage_yamigama_parts.WIDE * 0.5)
            for k in range(12)
        ]
        chain.cord(ring_pts, kage_yamigama_parts.WIRE, tone, n=6, loop=True)

    wt = kage_yamigama_parts.weight()
    along_end = (pts[-1] - pts[-4]).normalized()
    q = X.rotation_difference(along_end)
    wt.vertices = [end + q @ p for p in wt.vertices]
    return chain, wt


def scene_bounds_xz(objects):
    """World-space X and Z extents of all mesh objects."""
    deps = bpy.context.evaluated_depsgraph_get()
    xs, zs = [], []
    for ob in objects:
        if ob.type != "MESH":
            continue
        ev = ob.evaluated_get(deps)
        mesh = ev.to_mesh()
        m = ev.matrix_world
        for v in mesh.vertices:
            p = m @ v.co
            xs.append(p.x)
            zs.append(p.z)
        ev.to_mesh_clear()
    return min(xs), max(xs), min(zs), max(zs)


def render_current_scene(out_path, objects, pivot_x=0.0, pivot_z=0.0, width=2400, margin=0.06, min_height=700):
    """Frame all mesh objects orthographically from -Y and render a crisp transparent PNG."""
    scene = bpy.context.scene
    bpy.context.view_layer.update()
    x0, x1, z0, z1 = scene_bounds_xz(objects)
    span_x = max(0.01, x1 - x0)
    span_z = max(0.01, z1 - z0)
    pad = max(span_x, span_z) * margin
    span_x_p = span_x + 2 * pad
    span_z_p = span_z + 2 * pad
    cx = 0.5 * (x0 + x1)
    cz = 0.5 * (z0 + z1)

    height = max(min_height, int(round(width * (span_z_p / span_x_p))))
    # Keep even dimensions
    height += height % 2

    bpy.ops.object.camera_add(location=(cx, -500.0, cz), rotation=(math.pi / 2.0, 0.0, 0.0))
    cam = scene.camera = bpy.context.object
    cam.data.type = "ORTHO"
    cam.data.sensor_fit = "HORIZONTAL"
    cam.data.ortho_scale = span_x_p
    cam.data.clip_start = 0.1
    cam.data.clip_end = 2000.0

    # If min_height expanded the vertical FOV, keep ortho_scale matching horizontal span
    aspect = width / height
    visible_z = span_x_p / aspect
    if visible_z < span_z_p:
        cam.data.ortho_scale = span_z_p * aspect
        visible_x = cam.data.ortho_scale
        visible_z = span_z_p
    else:
        visible_x = span_x_p

    scene.render.resolution_x = width
    scene.render.resolution_y = height
    scene.render.resolution_percentage = 100
    scene.render.filepath = str(out_path)
    bpy.ops.render.render(write_still=True)

    # Pixel coordinates (x right, y down) of pivot and weapon bounds
    px_per_unit = width / visible_x
    piv_px_x = (pivot_x - (cx - visible_x * 0.5)) * px_per_unit
    piv_px_y = ((cz + visible_z * 0.5) - pivot_z) * px_per_unit
    return {
        "file": out_path.name,
        "width": width,
        "height": height,
        "pivot_px": [round(piv_px_x, 2), round(piv_px_y, 2)],
        "bounds_world": [round(x0, 4), round(x1, 4), round(z0, 4), round(z1, 4)],
    }


def render_weapon(wid, out_dir):
    scene = clear_scene()
    root = bpy.data.objects.new(f"Root_{wid}", None)
    scene.collection.objects.link(root)
    objs = []
    pivot_x, pivot_z = 0.0, 0.0

    if wid == "mumei":
        look.drawn_katana(root, make_emission)
        objs = list(root.children)
        pivot_x, pivot_z = 0.36, 0.0

    elif wid == "kagetsu":
        pen = kage_blades_parts.Pen(root, make_emission)
        kage_blades_parts.Kagetsu.blade(kage_blades_parts.Kagetsu, pen)
        add_flat_tassels(pen, -1.6, 0.032 * (-1.6 - 0.36) ** 2, ((216, 70, 47), (150, 36, 28)))
        objs = list(root.children)
        pivot_x, pivot_z = kage_blades_parts.GUARD, 0.0

    elif wid == "shizuka":
        pen = kage_blades_parts.Pen(root, make_emission)
        kage_blades_parts.Shizuka.blade(kage_blades_parts.Shizuka, pen)
        add_flat_tassels(pen, -1.85, 0.032 * (-1.72 - 0.36) ** 2, ((156, 120, 216), (104, 74, 164)))
        objs = list(root.children)
        pivot_x, pivot_z = kage_blades_parts.GUARD, 0.0

    elif wid == "tsubame":
        solid = kage_tsubame_parts.tsubame()
        ob = build_solid_object("Tsubame", solid, kage_tsubame_parts.Tsubame.METAL, kage_tsubame_parts.Tsubame.UNLIT, 0.36, root)
        objs = [ob]
        pivot_x, pivot_z = 3.2, 0.0

    elif wid == "tsubame_pair":
        # Paired twin blades for big_w_tsubame: crossed like the original twin-blade art so both hilts and blades read cleanly
        s1 = kage_tsubame_parts.tsubame()
        s2 = kage_tsubame_parts.tsubame()
        ob_front = build_solid_object(
            "TsubameFront", s1, kage_tsubame_parts.Tsubame.METAL, kage_tsubame_parts.Tsubame.UNLIT, 0.38,
            root, loc=(0.0, -3.0, -1.8), rot=(0.0, math.radians(-5.0), 0.0)
        )
        # Slightly deeper tones on the rear blade so the two blades separate cleanly where they cross
        rear_pal = {k: tuple(max(0, int(c * 0.86)) for c in v) for k, v in kage_tsubame_parts.Tsubame.METAL.items()}
        ob_back = build_solid_object(
            "TsubameBack", s2, rear_pal, kage_tsubame_parts.Tsubame.UNLIT, 0.38,
            root, loc=(1.0, 3.0, 3.4), rot=(0.0, math.radians(10.0), 0.0)
        )
        objs = [ob_front, ob_back]
        pivot_x, pivot_z = 3.2, 0.8

    elif wid == "onikiri":
        solid = kage_onikiri_parts.onikiri()
        ob = build_solid_object("Onikiri", solid, kage_onikiri_parts.Onikiri.METAL, kage_onikiri_parts.Onikiri.UNLIT, 0.58, root)
        objs = [ob]
        pivot_x, pivot_z = 4.2, -1.0

    elif wid == "mizuchi":
        solid = kage_mizuchi_parts.tide_spear()
        silk = build_mizuchi_silk()
        ob1 = build_solid_object("Mizuchi", solid, kage_mizuchi_parts.Mizuchi.METAL, kage_mizuchi_parts.Mizuchi.UNLIT, 0.58, root)
        ob2 = build_solid_object("MizuchiSilk", silk, kage_mizuchi_parts.Mizuchi.METAL, kage_mizuchi_parts.Mizuchi.UNLIT, 0.45, root, loc=(0.0, 1.4, 0.0))
        objs = [ob1, ob2]
        pivot_x, pivot_z = 0.0, 0.0

    elif wid == "yamigama":
        sickle = kage_yamigama_parts.reaper_sickle()
        # Flip around X so the crescent hooks UP (matching the UI orientation), chain drapes cleanly below
        ob_s = build_solid_object(
            "YamigamaSickle", sickle, kage_yamigama_parts.Yamigama.METAL, kage_yamigama_parts.Yamigama.UNLIT, 0.55,
            root, rot=(math.pi, 0.0, 0.0)
        )
        chain, wt = build_yamigama_chain_and_weight()
        ob_c = build_solid_object("YamigamaChain", chain, kage_yamigama_parts.Yamigama.METAL, kage_yamigama_parts.Yamigama.UNLIT, 0.36, root)
        ob_w = build_solid_object("YamigamaWeight", wt, kage_yamigama_parts.Yamigama.METAL, kage_yamigama_parts.Yamigama.UNLIT, 0.52, root)
        objs = [ob_s, ob_c, ob_w]
        pivot_x, pivot_z = 6.0, 0.0

    elif wid == "nichirin":
        solid = kage_nichirin_parts.sun_glaive()
        ob = build_solid_object("Nichirin", solid, kage_nichirin_parts.Nichirin.METAL, kage_nichirin_parts.Nichirin.UNLIT, 0.60, root)
        objs = [ob]
        pivot_x, pivot_z = 0.0, 0.0

    elif wid == "iwakudaki":
        solid = kage_iwakudaki_parts.iwakudaki()
        ob = build_solid_object("Iwakudaki", solid, kage_iwakudaki_parts.Iwakudaki.METAL, kage_iwakudaki_parts.Iwakudaki.UNLIT, 0.62, root)
        objs = [ob]
        pivot_x, pivot_z = 0.0, 0.0

    else:
        raise ValueError(f"Unknown weapon id: {wid}")

    return render_current_scene(out_dir / f"{wid}.png", objs, pivot_x=pivot_x, pivot_z=pivot_z)


def main():
    argv = sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
    ap = argparse.ArgumentParser()
    ap.add_argument("--out", default=str(Path("D:/kage_renders/ui/masters")))
    ap.add_argument("--weapons", nargs="*", default=[
        "mumei", "kagetsu", "tsubame", "tsubame_pair", "shizuka",
        "onikiri", "mizuchi", "yamigama", "nichirin", "iwakudaki",
    ])
    ns = ap.parse_args(argv)
    out_dir = Path(ns.out)
    out_dir.mkdir(parents=True, exist_ok=True)

    meta = {}
    for wid in ns.weapons:
        print(f"[weapon_art] Rendering {wid}...")
        meta[wid] = render_weapon(wid, out_dir)
    (out_dir / "masters.json").write_text(json.dumps(meta, indent=2), encoding="utf8")
    print(f"[weapon_art] Done -> {out_dir}")


if __name__ == "__main__":
    main()
