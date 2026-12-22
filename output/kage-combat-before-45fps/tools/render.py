"""Render Kage's combat strips with Blender 5.2.

blender -b --factory-startup --python-exit-code 1 -P render.py -- [--draft] [Clip ...]

No clip names renders all of them. --draft halves the resolution for pose checks.
KAGE_OUT overrides the output folder (default <project>/Temp/kage-render).
"""
import bpy
import json
import math
import os
import sys
from pathlib import Path
from mathutils import Matrix, Vector

here = Path(__file__).resolve().parent
sys.path.insert(0, str(here))
sys.dont_write_bytecode = True
import look
from moves import CLIPS

source = Path("D:/SETUP's/kage_2")
master = 'Standing Melee Attack Horizontal'  # Same mesh as Front Facing, in the bind pose dynamics.py measures
out = Path(os.environ.get('KAGE_OUT') or here.parents[1] / 'Temp/kage-render')
out.mkdir(parents=True, exist_ok=True)
args = sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
draft = '--draft' in args
wanted = [a for a in args if not a.startswith('--')] or list(CLIPS)
unknown = [k for k in wanted if k not in CLIPS]
assert not unknown, f'Unknown clips {unknown}'
scale = .172   # metres across one cell
CELL = 768     # pixels
WARMUP = 14    # source frames simulated before the first exposure

bpy.ops.wm.read_factory_settings(use_empty=True)
s = bpy.context.scene
update = bpy.context.view_layer.update


def load(name):
    """Import an FBX. Returns its armature and every object it created."""
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=str(source / (name + '.fbx')), use_image_search=False)
    new = [o for o in bpy.data.objects if o not in before]
    return next(o for o in new if o.type == 'ARMATURE'), new


rig, parts = load(master)
rig.animation_data_clear()
body = next(o for o in parts if o.type == 'MESH')
hand = 'mixamorig:RightHand'
hips = 'mixamorig:Hips'
sword, hilt, tip, costume = look.build(rig, body)

bpy.ops.object.camera_add(location=(-.4,0,.35*scale),rotation=(math.pi/2,0,-math.pi/2))
cam = s.camera = bpy.context.object
cam.data.type = 'ORTHO'
cam.data.ortho_scale = scale
cam.data.clip_start = .001
bpy.ops.object.light_add(type='SUN', location=(-.3,-.4,.6))
sun = bpy.context.object
sun.rotation_euler = (-sun.location).to_track_quat('-Z','Y').to_euler()
sun.data.energy = 3.5
sun.data.use_shadow = False
s.render.engine = 'BLENDER_EEVEE'
s.eevee.taa_render_samples = 8 if draft else 20
s.render.resolution_x = s.render.resolution_y = CELL
s.render.resolution_percentage = 50 if draft else 100
s.render.film_transparent = True
s.render.image_settings.color_mode = 'RGBA'
s.view_settings.view_transform = 'Standard'

rest = {b.name: (b.parent.matrix_local.inverted() @ b.matrix_local if b.parent else b.matrix_local.copy())
        for b in rig.data.bones}


def copy_pose(donor, yaw):
    """Put the donor's world pose on the master.

    The pack clips ship without a skin, so their rest pose differs from the
    master's. Posed bone axes are the same skeleton, which makes a world-space copy exact.
    """
    space = rig.matrix_world.inverted() @ Matrix.Rotation(math.radians(yaw),4,'Z') @ donor.matrix_world
    posed = {}
    for p in rig.pose.bones:
        q = donor.pose.bones[p.name]
        rot = (space @ q.matrix).to_quaternion()
        base = posed[p.parent.name] @ rest[p.name] if p.parent else None
        at = base.translation if p.parent else space @ q.head
        m = posed[p.name] = Matrix.LocRotScale(at, rot, Vector((1,1,1)))
        p.matrix_basis = (base if p.parent else rest[p.name]).inverted() @ m


def turned(spec, frame):
    """Yaw in degrees at a source frame. A list has one value per exposure, eased between them."""
    yaw = spec.get('yaw',0)
    if not isinstance(yaw,list):
        return yaw
    keys = sorted(dict(zip(spec['frames'],yaw)).items())
    if frame<=keys[0][0]:
        return keys[0][1]
    for (a,u),(b,v) in zip(keys,keys[1:]):
        if frame<=b:
            return u+(v-u)*(frame-a)/(b-a)
    return keys[-1][1]


def uv(v):
    return [round(.5-v.y/scale,6),round(.15+v.z/scale,6)]


def limb_point(limb):
    """Contact point: one (bone, fraction) pair or the middle of several."""
    pairs = [limb] if isinstance(limb[0],str) else limb
    total = Vector()
    for name, fraction in pairs:
        b = rig.pose.bones['mixamorig:'+name]
        total += rig.matrix_world @ b.head.lerp(b.tail,fraction)
    return total/len(pairs)


def pose(spec, donor, frame, offset, tick, ground, angle, draw):
    rig.location = (0,0,0)
    s.frame_set(frame)
    update()
    copy_pose(donor, turned(spec,frame))
    update()
    root = rig.matrix_world @ rig.pose.bones[hips].head
    travel = Vector((root.x,root.y,0))
    rig.location = -travel
    costume.orient_head(spec.get('head','level')=='level', spec.get('lifts',()))
    update()
    boot, floor, cuffs = costume.measure()
    # foot: lowest boot on the deck. body: lowest skin point on the deck. natural: source height.
    drop = {'foot':boot,'body':floor,'natural':0}[ground]
    rig.location.z = -drop
    for cuff in cuffs:
        cuff.z -= drop*1000
    update()
    costume.step(tick,(travel+offset)*1000,cuffs,draw)
    if not draw:
        return
    # The hand socket stays fixed. Animate wrist aim in bone space for each exposure.
    parent = (rig.matrix_world @ rig.pose.bones[hand].matrix).to_quaternion()
    aim = Matrix.Rotation(-math.pi/2,3,'Z') @ Matrix.Rotation(-math.radians(angle),3,'Y')
    sword.rotation_quaternion = parent.inverted() @ aim.to_quaternion()
    update()
    end = uv(tip.matrix_world.translation)
    return dict(sourceFrame=frame,eye=uv(costume.eye),pivot=uv(rig.matrix_world @ rig.pose.bones[hips].head),
                grounded=ground=='foot',Blade_Hilt=uv(hilt.matrix_world.translation),Blade_Tip=end,
                contact=uv(limb_point(spec['limb'])) if spec.get('limb') else end)


for key in wanted:
    spec = CLIPS[key]
    frames = spec['frames']
    count = len(frames)
    blade = spec.get('blade')
    ground = spec.get('ground','foot')
    ground = [ground]*count if isinstance(ground,str) else ground
    loop = spec.get('loop',False)
    strikes = spec.get('strikes',[])
    assert not blade or len(blade)==count, (key,'one blade angle per exposure')
    assert len(ground)==count and all(0<=k<count for k in strikes), key
    donor, extra = load(spec['source'])
    s.render.fps = 30
    for o in extra:
        o.hide_render = True
    for ob in sword.children:
        ob.hide_render = not blade
    # With empty hands the katana rides in its scabbard.
    costume.sheathed = not blade
    first, last = min(frames), max(frames)
    span = list(range(first,last+1))
    # Loops run one unseen cycle first so the cloth meets itself at the seam.
    if loop:
        ends = []
        for f in (first,last):
            s.frame_set(f)
            ends.append(donor.matrix_world @ donor.pose.bones[hips].head)
        stride = Matrix.Rotation(math.radians(turned(spec,first)),3,'Z') @ (ends[1]-ends[0])
        stride.z = 0
        stride *= len(span)/max(1,len(span)-1)
        steps = [(f,Vector(),False) for f in span]+[(f,stride,True) for f in span]
    else:
        steps = [(f,Vector(),True) for f in range(max(0,first-WARMUP),last+1)]
    # The cloth clock reads as the source frame on every drawn exposure.
    clock = first-len(span) if loop else steps[0][0]
    costume.reset()
    samples = {}
    for tick,(f,offset,live) in enumerate(steps):
        draw = live and f in frames
        # Between exposures, keep the ground rule of the one before.
        nearest = max((i for i,g in enumerate(frames) if g<=f), key=lambda i:(frames[i],-i), default=0)
        k = frames.index(f) if f in frames else nearest
        data = pose(spec,donor,f,offset,tick+clock,ground[k],blade[k] if blade else 0,draw)
        if not draw:
            continue
        saya = bpy.data.objects.get('Saya')
        if saya:
            saya.hide_render = bool(blade)
        samples[f] = data
        s.render.filepath = str(out / f'{key}_{f}.png')
        bpy.ops.render.render(write_still=True)
        print('SHOT',key,f,flush=True)
        if key == 'Idle' and f == first and not draft:
            # Native close-up for inspecting the ink bevels.
            cam.data.ortho_scale = .038
            cam.location.y = .003
            cam.location.z = costume.eye.z + .002
            s.render.filepath = str(out/'portrait.png')
            bpy.ops.render.render(write_still=True)
            cam.location = (-.4,0,.35*scale)
            cam.data.ortho_scale = scale
    entry = dict(id=key,fileName=key+'.png',source=spec['source'],cellWidth=CELL,cellHeight=CELL,frameCount=count,
                 fps=spec.get('fps',15),loop=loop,pivotNormalized=[.5,.15],attackType=spec.get('kind','none'),
                 weapon='drawn' if blade else 'sheathed',strikes=strikes,
                 activeStartFrame=strikes[0] if strikes else -1,
                 activeEndFrame=min(count-1,strikes[-1]+1) if strikes else -1,
                 cancelFrame=spec.get('cancel',count),frames=[samples[f] for f in frames])
    # One manifest per clip lets several Blender processes share an export.
    (out/f'{key}.json').write_text(json.dumps(entry,indent=2))
    for o in extra:
        bpy.data.objects.remove(o)
