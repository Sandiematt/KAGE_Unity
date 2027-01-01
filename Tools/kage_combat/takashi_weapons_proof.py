"""Takashi's three swords at the size of their design sheets and in a 384 px cell.

    py takashi_weapons_proof.py [work folder] [out.png]
"""
import sys
import tempfile
from pathlib import Path

HERE = Path(__file__).resolve().parent
OUT = HERE.parents[1]/'Screenshots/review/act3-sprites/takashi-weapons.png'
W, H = 2140, 2180


def inside(path):
    import bmesh
    import bpy
    from math import radians
    from mathutils import Vector as V
    sys.path.insert(0,str(HERE))
    from costume import srgb
    from characters.raikon_parts import OUTER, RaikonCostume
    from characters.shizune_parts import INNER, ShizuneCostume
    from characters.takashi import BODY, BUTT, PAINT, SHEET, TONES, UNLIT
    from characters.takashi_weapons import sword, saya, burning, flames, wave_blade, ribbons, ribbons_burning

    bpy.ops.wm.read_factory_settings(use_empty=True)
    s = bpy.context.scene
    bpy.ops.object.camera_add(location=(0,-.25,0),rotation=(radians(90),0,0))
    s.camera = cam = bpy.context.object
    cam.data.type, cam.data.ortho_scale, cam.data.clip_start = 'ORTHO',max(W,H)*SHEET*.001,.001
    bpy.ops.object.light_add(type='SUN',location=(.4,-.3,.6))
    sun = bpy.context.object
    sun.rotation_euler = (-sun.location).to_track_quat('-Z','Y').to_euler()
    sun.data.energy, sun.data.use_shadow = 3.5, False
    s.render.engine = 'BLENDER_EEVEE'
    s.eevee.taa_render_samples = 20
    s.render.resolution_x, s.render.resolution_y, s.render.resolution_percentage = W,H,100
    s.render.film_transparent = True
    s.render.image_settings.color_mode = 'RGBA'
    s.view_settings.view_transform = 'Standard'

    def material(name):
        mat = bpy.data.materials.new(name)
        mat.use_nodes = True
        tree = mat.node_tree
        shader = tree.nodes.new('ShaderNodeEmission')
        shader.inputs[0].default_value = (*srgb(PAINT[name]),1)
        tree.links.new(shader.outputs[0],tree.nodes['Material Output'].inputs[0])
        if name in TONES and name not in UNLIT:
            ShizuneCostume.cel(mat,PAINT[name],*TONES[name])
        return mat

    ink = material('seam')
    ink.use_backface_culling = True
    paints = {}
    for make,y in ((sword,317),(ribbons,317),(saya,696),(burning,1233),(ribbons_burning,1233),(flames,1233),(wave_blade,1845)):
        model = make()
        data = bpy.data.meshes.new(make.__name__)
        data.from_pydata(model.vertices,[],model.faces)
        names = sorted(set(model.colors))
        for name in names:
            if name not in paints:
                paints[name] = material(name)
            data.materials.append(paints[name])
        data.materials.append(ink)
        data.polygons.foreach_set('material_index',[names.index(c) for c in model.colors])
        mesh = bmesh.new()
        mesh.from_mesh(data)
        bmesh.ops.recalc_face_normals(mesh,faces=mesh.faces[:])
        mesh.to_mesh(data)
        mesh.free()
        data.polygons.foreach_set('use_smooth',[True]*len(data.polygons))
        data.update()
        data.set_sharp_from_angle(angle=radians(30 if make==sword else 38))
        start = min(v.x for v in model.vertices) if make==wave_blade else BUTT
        for line in ((0,) if make==flames else (INNER,OUTER)):
            ob = bpy.data.objects.new(make.__name__,data)
            s.collection.objects.link(ob)
            ob.scale = (.001,)*3
            away = 90 if line==OUTER else .6 if make==flames else 0
            ob.location = V((-972.5*SHEET-start,away,(H/2-y)*SHEET))*.001
            if line:
                hull = ob.modifiers.new('Ink contour','SOLIDIFY')
                hull.use_flip_normals, hull.use_rim, hull.material_offset = True,False,100
                hull.thickness = -line*.8/BODY
                RaikonCostume.share(ob,model.ink)
            RaikonCostume.wash(ob,model.tones)
    s.render.filepath = str(path)
    bpy.ops.render.render(write_still=True)


def sheet(path, out):
    from PIL import Image, ImageDraw, ImageFont
    from characters.takashi import MM, SHEET
    large = Image.open(path).convert('RGBA')
    sky = Image.linear_gradient('L').resize((W,H+200))
    im = Image.composite(Image.new('RGBA',sky.size,'#F6EAB8'),Image.new('RGBA',sky.size,'#D2AE4F'),sky)
    im.alpha_composite(large)
    pen = ImageDraw.Draw(im)
    def label(x,y,value,size=29):
        pen.text((x,y),value,font=ImageFont.truetype('seguisb.ttf',size),fill='#472330',anchor='lm')
    for y,title in [(75,'Ring-guard sword'),(975,'Awakened sword'),(1600,'Susanoo wave blade')]:
        label(96,y,title,37)
    label(96,681,'Scabbard')
    label(96,2272,'Game size')
    for y in (901,1538,2176):
        pen.line((96,y,W-96,y),fill='#ae8543',width=2)
    for x,a,b in [(461,0,913),(1050,913,1530),(1639,1530,H)]:
        small = large.crop((0,a,W,b))
        small = small.crop(small.getbbox())
        small = small.resize(tuple(round(d*SHEET/MM) for d in small.size),Image.Resampling.LANCZOS)
        im.alpha_composite(small,(x,2272-small.height//2))
    out.parent.mkdir(exist_ok=True,parents=True)
    im.convert('RGB').save(out)
    print(out)


if __name__=='__main__':
    if 'bpy' in sys.modules:
        inside(sys.argv[-1])
    else:
        from takashi_proof import blender
        work = Path(sys.argv[1]).resolve() if len(sys.argv)>1 else Path(tempfile.gettempdir())/'kage_takashi/weapons'
        work.mkdir(exist_ok=True,parents=True)
        log, path = work/'weapons.log',work/'weapons.png'
        if blender(__file__,[str(path)],{},log):
            raise SystemExit(log.read_text(encoding='utf-8',errors='replace')[-2200:])
        sheet(path,Path(sys.argv[2]) if len(sys.argv)>2 else OUT)

