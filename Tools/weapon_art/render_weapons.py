"""Render player weapons from their real Blender models in Tools/kage_combat/.

Run headless with Blender 5.2:
    "C:/Program Files/Blender Foundation/Blender 5.2/blender.exe" -b --factory-startup --python-exit-code 1 -P Tools/weapon_art/render_weapons.py -- --out D:/kage_renders/ui/masters --weapons kannuki hibari

Produces high-resolution, orthographic, cel-shaded, inked transparent PNGs in the output folder
along with masters.json recording each weapon's bounding box and grip/guard pivot in pixels.
Weapon specs live in Tools/weapon_art/catalog.py (one line per new weapon).
"""
import argparse
import importlib
import json
import math
import sys
from pathlib import Path

import bmesh
import bpy
from mathutils import Vector as V

HERE = Path(__file__).resolve().parent
REPO = HERE.parents[1]
COMBAT = REPO / "Tools" / "kage_combat"
sys.path.insert(0, str(HERE))
sys.path.insert(0, str(COMBAT))
sys.dont_write_bytecode = True

import look
from catalog import CATALOG, PHASE1_WEAPONS
from costume import X, Y, Z, smooth, srgb
from parts import Solid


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
    materials.append(make_ink_mat())

    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata([tuple(v) for v in solid.vertices], [], solid.faces)
    for m in materials:
        mesh.materials.append(m)
    for poly, col_name in zip(mesh.polygons, solid.colors):
        poly.material_index = mat_map[col_name]

    bm = bmesh.new()
    bm.from_mesh(mesh)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=0.004)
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
        hull.thickness_clamp = 1.5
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
        vecs = [V((p[0], 0.0, p[1])) for p in pts]
        sm = smooth(smooth(vecs))
        line = [(p.x, p.z) for p in sm]
        widths = [0.055 + 0.035 * (i / (len(line) - 1)) if i < len(line) - 1 else 0.02 for i in range(len(line))]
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
    kage_mizuchi_parts = importlib.import_module("characters.kage_mizuchi_parts")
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
    kage_yamigama_parts = importlib.import_module("characters.kage_yamigama_parts")
    from characters.order_chainthrower_parts import bezier, walk

    butt = V((-9.2, 0.0, 0.0))
    mid_dip = V((-2.5, 0.0, -21.0))
    end = V((10.5, 0.0, -16.8))
    pts = bezier(butt, mid_dip, end, 44)
    links = walk(pts, kage_yamigama_parts.PITCH)

    chain = Solid()
    for i, (c, along) in enumerate(links):
        along = along.normalized()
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


def build_hibari_tassel():
    """Build Hibari's golden knot and flared pleated tassel hanging from the butt eye (docs/reference/final-act-weapons/02-hibari.png).

    Angled ~29 deg back from -Z in the horizontal master so that when ui_w/icon_w rotates 31 deg CCW,
    the tassel hangs straight down (matching Kagetsu/Shizuka and the owner's picture).
    """
    kage_hibari_parts = importlib.import_module("characters.kage_hibari_parts")
    eye = V((kage_hibari_parts.BUTT - 0.55, 0.0, -0.35))
    ang = math.radians(29.0)
    down = V((-math.sin(ang), 0.0, -math.cos(ang)))
    side = V((math.cos(ang), 0.0, -math.sin(ang)))
    top = eye + down * 0.42

    t = Solid()
    # Two compact knotted golden loops right under the brass butt eye
    for s in (-1.0, 1.0):
        lc = top + down * 0.52 + side * (0.48 * s)
        loop_pts = [
            lc + side * (0.38 * s * math.cos(math.tau * k / 12)) + down * (0.44 * math.sin(math.tau * k / 12))
            for k in range(12)
        ]
        t.cord(loop_pts, 0.22, "tasselgold", n=8, loop=True)
    # Center knot bridge and wrapped neck collar
    t.profile(top + down * 0.52, side, Y, [(-0.22, 0.42, 0.40), (0.22, 0.42, 0.40)], ["tasselgold"], n=12)
    t.profile(
        top + down * 1.18, side, Y,
        [(-0.28, 0.68, 0.60), (-0.14, 0.78, 0.68), (0.14, 0.78, 0.68), (0.28, 0.64, 0.56)],
        ["brasslit", "tasselgold", "tasseldark"], n=12,
    )

    # Flared pleated tassel skirt: 5 clean fluted strands radiating smoothly from the collar
    n_strands = 5
    neck_start = top + down * 1.38
    skirt_len = 3.55
    for idx in range(n_strands):
        u = (idx / (n_strands - 1)) * 2.0 - 1.0  # -1..+1
        s0 = u * 0.42
        s1 = u * 1.24
        l_end = skirt_len * (1.0 - 0.08 * (u * u))
        y_off = -0.12 if idx % 2 == 0 else 0.05
        path = [
            neck_start + side * (s0 + (s1 - s0) * (f ** 1.15)) + down * (l_end * f) + Y * y_off
            for f in (0.0, 0.35, 0.72, 1.0)
        ]
        radii = [0.26, 0.31, 0.35, 0.30]
        tone = "tasselgold" if idx % 2 == 0 else "tasseldark"
        t.cord(path, radii, tone, n=8)
    return t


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
    height += height % 2

    bpy.ops.object.camera_add(location=(cx, -500.0, cz), rotation=(math.pi / 2.0, 0.0, 0.0))
    cam = scene.camera = bpy.context.object
    cam.data.type = "ORTHO"
    cam.data.sensor_fit = "HORIZONTAL"
    cam.data.ortho_scale = span_x_p
    cam.data.clip_start = 0.1
    cam.data.clip_end = 2000.0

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


def _deg_to_rad(rot_deg):
    return tuple(math.radians(a) for a in rot_deg)


def render_weapon_key(key, out_dir):
    """Render one master key (either '<wid>' or '<wid>_pair')."""
    is_pair_key = key.endswith("_pair")
    wid = key[:-5] if is_pair_key else key
    if wid not in CATALOG:
        raise ValueError(f"Unknown weapon id: {wid}")
    spec = CATALOG[wid]

    scene = clear_scene()
    root = bpy.data.objects.new(f"Root_{key}", None)
    scene.collection.objects.link(root)
    objs = []
    pivot_x, pivot_z = spec.pivot

    if spec.extra == "mumei":
        look.drawn_katana(root, make_emission)
        objs = list(root.children)

    elif spec.extra == "kagetsu":
        kb = importlib.import_module("characters.kage_blades_parts")
        pen = kb.Pen(root, make_emission)
        kb.Kagetsu.blade(kb.Kagetsu, pen)
        add_flat_tassels(pen, -1.6, 0.032 * (-1.6 - 0.36) ** 2, ((216, 70, 47), (150, 36, 28)))
        objs = list(root.children)
        pivot_x, pivot_z = kb.GUARD, 0.0

    elif spec.extra == "shizuka":
        kb = importlib.import_module("characters.kage_blades_parts")
        pen = kb.Pen(root, make_emission)
        kb.Shizuka.blade(kb.Shizuka, pen)
        add_flat_tassels(pen, -1.85, 0.032 * (-1.72 - 0.36) ** 2, ((156, 120, 216), (104, 74, 164)))
        objs = list(root.children)
        pivot_x, pivot_z = kb.GUARD, 0.0

    else:
        mod = importlib.import_module(f"characters.{spec.module}")
        builder = getattr(mod, spec.fn)
        costume_cls = getattr(mod, spec.costume)
        palette = costume_cls.METAL
        unlit = getattr(costume_cls, "UNLIT", ())

        use_pair = (is_pair_key or spec.pair_ui) and spec.pair is not None
        if use_pair:
            floc, frot, bloc, brot, bdim = spec.pair
            ink = spec.ink + (0.02 if is_pair_key else 0.0)
            ob_front = build_solid_object(
                f"{wid}_Front", builder(), palette, unlit, ink,
                root, loc=floc, rot=_deg_to_rad(frot),
            )
            rear_pal = {k: tuple(max(0, int(c * bdim)) for c in v) for k, v in palette.items()}
            ob_back = build_solid_object(
                f"{wid}_Back", (getattr(mod, spec.fn_back) if spec.fn_back else builder)(), rear_pal, unlit, ink,
                root, loc=bloc, rot=_deg_to_rad(brot),
            )
            objs = [ob_front, ob_back]
            if is_pair_key and spec.pair_pivot is not None:
                pivot_x, pivot_z = spec.pair_pivot
        else:
            ob = build_solid_object(
                wid.capitalize(), builder(), palette, unlit, spec.ink,
                root, rot=_deg_to_rad(spec.rot_deg),
            )
            objs = [ob]

        if spec.extra == "mizuchi_silk":
            silk = build_mizuchi_silk()
            objs.append(build_solid_object("MizuchiSilk", silk, palette, unlit, 0.45, root, loc=(0.0, 1.4, 0.0)))
        elif spec.extra == "yamigama_chain":
            chain, wt = build_yamigama_chain_and_weight()
            objs.append(build_solid_object("YamigamaChain", chain, palette, unlit, 0.36, root))
            objs.append(build_solid_object("YamigamaWeight", wt, palette, unlit, 0.52, root))
        elif spec.extra == "hibari_tassel":
            tassel = build_hibari_tassel()
            objs.append(build_solid_object("HibariTassel", tassel, palette, unlit, 0.25, root, rot=_deg_to_rad(spec.rot_deg)))

    return render_current_scene(out_dir / f"{key}.png", objs, pivot_x=pivot_x, pivot_z=pivot_z)


def expand_render_keys(weapons):
    """Expand weapon IDs into master keys (adding '<wid>_pair' when pair is set with pair_ui=False)."""
    keys = []
    for wid in weapons:
        if wid.endswith("_pair"):
            keys.append(wid)
            continue
        spec = CATALOG[wid]
        keys.append(wid)
        if spec.pair is not None and not spec.pair_ui:
            keys.append(f"{wid}_pair")
    return keys


def main():
    argv = sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
    ap = argparse.ArgumentParser()
    ap.add_argument("--out", default=str(Path("D:/kage_renders/ui/masters")))
    ap.add_argument("--weapons", nargs="*", default=list(PHASE1_WEAPONS))
    ns = ap.parse_args(argv)
    out_dir = Path(ns.out)
    out_dir.mkdir(parents=True, exist_ok=True)

    meta_path = out_dir / "masters.json"
    meta = json.loads(meta_path.read_text(encoding="utf8")) if meta_path.exists() else {}
    for key in expand_render_keys(ns.weapons):
        print(f"[weapon_art] Rendering {key}...")
        meta[key] = render_weapon_key(key, out_dir)
    meta_path.write_text(json.dumps(meta, indent=2), encoding="utf8")
    print(f"[weapon_art] Done -> {out_dir}")


if __name__ == "__main__":
    main()
