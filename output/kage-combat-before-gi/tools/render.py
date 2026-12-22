"""Render one fighter's combat strips with Blender 5.2.

blender -b --factory-startup --python-exit-code 1 -P render.py -- [--character Kage] [--draft] [Clip ...]

No clip names renders all of them. --draft halves the resolution and
draws the exposures only, for pose checks.
KAGE_OUT overrides the output folder (default <project>/Temp/<out of the character>).
"""
import bpy
import json
import math
import os
import sys
from pathlib import Path
from mathutils import Matrix, Quaternion, Vector

here = Path(__file__).resolve().parent
sys.path.insert(0, str(here))
sys.dont_write_bytecode = True
import look
import characters

source = Path("D:/SETUP's/kage_2")
master = 'Standing Melee Attack Horizontal'  # Same mesh as Front Facing, in the bind pose dynamics.py measures
args = sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
who = characters.pick(args)
CLIPS = who['clips']
out = Path(os.environ.get('KAGE_OUT') or here.parents[1] / 'Temp' / who['out'])
out.mkdir(parents=True, exist_ok=True)
draft = '--draft' in args
wanted = [a for a in args if not a.startswith('--')] or list(CLIPS)
unknown = [k for k in wanted if k not in CLIPS]
assert not unknown, f'Unknown clips {unknown}'
SIZE = who['size']
scale = .172/SIZE   # metres across one cell, which is always 5.12 world units
CELL = 768     # pixels
WARMUP = 14    # source frames simulated before the first exposure
UNIT = 5.12/scale      # world units per metre
FAR = 40       # a longer jump in the source crosses other moves, so blend the two poses instead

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
sword, hilt, tip, costume = look.build(rig, body, who)
grip = sword.location.copy()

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


def grab(donor, frame):
    """World rotation of every bone and the hip position at a source frame."""
    whole = math.floor(frame)
    s.frame_set(whole, subframe=frame-whole)
    update()
    world = donor.matrix_world
    return ({p.name: (world @ donor.pose.bones[p.name].matrix).to_quaternion() for p in rig.pose.bones},
            world @ donor.pose.bones[hips].head)


def eased(spec, values, frame):
    """A clip field at a source frame. A list has one value per exposure, eased between them."""
    if not isinstance(values,list):
        return values
    keys = sorted(dict(zip(spec['frames'],values)).items())
    if frame<=keys[0][0]:
        return keys[0][1]
    for (a,u),(b,v) in zip(keys,keys[1:]):
        if frame<=b:
            return u+(v-u)*(frame-a)/(b-a)
    return keys[-1][1]


def shaped(spec, grabbed, frame):
    """Re-pose a grabbed pose: 'bend' turns limbs in the picture plane, 'stand' plants the feet closer.

    The source keeps driving the trunk, the arms and the breathing.
    """
    turns, root = dict(grabbed[0]), grabbed[1].copy()
    bone = lambda name: 'mixamorig:'+name
    for name, degrees in spec.get('bend',{}).items():
        q = Quaternion((1,0,0),math.radians(eased(spec,degrees,frame)))
        top = rig.data.bones[bone(name)]
        for b in [top,*top.children_recursive]:
            turns[b.name] = q @ turns[b.name]
    stand = spec.get('stand')
    if not stand:
        return turns, root
    unit = rig.matrix_world.to_scale().x
    offset = lambda parent, child: turns[parent] @ (rest[child].translation*unit)
    legs = []
    for side in ('Left','Right'):
        up, low, foot = (bone(side+n) for n in ('UpLeg','Leg','Foot'))
        socket, thigh, shin = offset(hips,up), offset(up,low), offset(low,foot)
        legs.append([up,low,socket,thigh,shin,root+socket+thigh+shin])
    legs.sort(key=lambda leg: leg[5].y)      # -Y is forward
    lift = []
    for leg, ahead in zip(legs,(stand['front'],-stand['back'])):
        # The ankle stays at its own height and depth, at a fixed place under the hips.
        ankle = leg[5]
        ankle.y = root.y-ahead/1000
        gap = ankle-(root+leg[2])
        reach = (leg[3].length+leg[4].length)*stand['reach']
        lift.append(ankle.z+math.sqrt(reach**2-gap.x**2-gap.y**2)-(root+leg[2]).z)
    sway = root.z-stand.setdefault('level',root.z)
    root.z += min(lift)+sway*.5
    for up, low, socket, thigh, shin, ankle in legs:
        hip = root+socket
        axis = ankle-hip
        a, b = thigh.length, shin.length
        d = min(axis.length,(a+b)*.9995)
        axis.normalize()
        fore = Vector((0,-1,0))
        fore = (fore-axis*fore.dot(axis)).normalized()
        along = (a*a+d*d-b*b)/(2*d)
        knee = axis*along+fore*math.sqrt(max(0,a*a-along*along))
        turns[up] = thigh.rotation_difference(knee) @ turns[up]
        turns[low] = shin.rotation_difference(axis*d-knee) @ turns[low]
    return turns, root


def blend(a, b, t):
    return {n: q.slerp(b[0][n],t) for n,q in a[0].items()}, a[1].lerp(b[1],t)


def copy_pose(pose, yaw):
    """Put a grabbed world pose on the master.

    The pack clips ship without a skin, so their rest pose differs from the
    master's. Posed bone axes are the same skeleton, which makes a world-space copy exact.
    """
    turns, root = pose
    space = rig.matrix_world.inverted() @ Matrix.Rotation(math.radians(yaw),4,'Z')
    spin = space.to_quaternion()
    posed = {}
    for p in rig.pose.bones:
        base = posed[p.parent.name] @ rest[p.name] if p.parent else None
        at = base.translation if p.parent else space @ root
        m = posed[p.name] = Matrix.LocRotScale(at, spin @ turns[p.name], Vector((1,1,1)))
        p.matrix_basis = (base if p.parent else rest[p.name]).inverted() @ m


def curve(values, wrap=None):
    """Smooth time curve through one value per exposure. It never overshoots, so holds stay still.

    wrap is the first value again, one loop later.
    """
    v = list(values)+([] if wrap is None else [wrap])
    d = [b-a for a,b in zip(v,v[1:])]
    m = [0 if a*b<=0 else 2*a*b/(a+b) for a,b in zip(d,d[1:])]
    if wrap is None:
        m = [d[0]]+m+[0]
    else:
        ends = 0 if d[-1]*d[0]<=0 else 2*d[-1]*d[0]/(d[-1]+d[0])
        m = [ends]+m+[ends]

    def at(u):
        k = min(int(u),len(d)-1)
        t = u-k
        if t>=1:
            return v[k+1]
        return (v[k]*(1+2*t)*(1-t)**2+m[k]*t*(1-t)**2+v[k+1]*t*t*(3-2*t)+m[k+1]*t*t*(t-1))
    return at


def turned(spec, frame):
    """Yaw in degrees at a source frame. A list has one value per exposure, eased between them."""
    return eased(spec,spec.get('yaw',0),frame)


def uv(v):
    return [round(.5-v.y/scale,6),round(.15+v.z/scale,6)]


def drawing_rate(key, spec):
    """Drawings per second of a clip, or None to draw each exposure once."""
    if draft or key not in who.get('smooth',CLIPS):
        return None
    return spec.get('rate',who['rate'])


def hips_forward(spec, donor, frame):
    """Where the hips are at a source frame, forward in world units."""
    root = shaped(spec,grab(donor,frame),frame)[1]
    return -(Matrix.Rotation(math.radians(turned(spec,frame)),3,'Z') @ root).y*UNIT


def limb_point(limb):
    """Contact point: one (bone, fraction) pair or the middle of several."""
    pairs = [limb] if isinstance(limb[0],str) else limb
    total = Vector()
    for name, fraction in pairs:
        b = rig.pose.bones['mixamorig:'+name]
        total += rig.matrix_world @ b.head.lerp(b.tail,fraction)
    return total/len(pairs)


def pose(spec, body_pose, yaw, frame, offset, tick, ground, angle=None):
    """Pose and dress the fighter. ground is (rule, next rule, fraction). An angle draws the costume."""
    rig.location = (0,0,0)
    update()
    copy_pose(body_pose, yaw)
    update()
    root = rig.matrix_world @ rig.pose.bones[hips].head
    travel = Vector((root.x,root.y,0))
    rig.location = -travel
    costume.orient_head(spec.get('head','level')=='level', spec.get('lifts',()))
    update()
    boot, floor, cuffs = costume.measure()
    # foot: lowest boot on the deck. body: lowest skin point on the deck. natural: source height.
    heights = {'foot':boot,'body':floor,'natural':0}
    drop = heights[ground[0]]+(heights[ground[1]]-heights[ground[0]])*ground[2]
    rig.location.z = -drop
    for cuff in cuffs:
        cuff.z -= drop*1000
    update()
    draw = angle is not None
    costume.aim, costume.clip = angle or 0, spec
    costume.step(tick,(travel+offset)*1000,cuffs,draw)
    if not draw:
        return
    # The hand socket stays fixed. Animate wrist aim in bone space for each drawing.
    parent = (rig.matrix_world @ rig.pose.bones[hand].matrix).to_quaternion()
    # Armour may have tipped it up to clear the deck.
    aim = Matrix.Rotation(-math.pi/2,3,'Z') @ Matrix.Rotation(-math.radians(costume.aim),3,'Y')
    sword.rotation_quaternion = parent.inverted() @ aim.to_quaternion()
    # Armour stacks its layers toward the camera, and the weapon joins the hand that holds it.
    sword.location = grip + parent.inverted() @ Vector((costume.weapon_shift/1000/rig.matrix_world.to_scale().x,0,0))
    update()
    end = uv(tip.matrix_world.translation)
    return dict(sourceFrame=round(frame,2),eye=uv(costume.eye),pivot=uv(rig.matrix_world @ rig.pose.bones[hips].head),
                grounded=ground[0]==ground[1]=='foot',Blade_Hilt=uv(hilt.matrix_world.translation),Blade_Tip=end,
                contact=uv(limb_point(spec['limb'])) if spec.get('limb') else end, root=-travel.y*UNIT)


def simulate(spec, donor, steps, clock, frames, ground):
    """Run the cloth over every source frame. Returns the state after each."""
    costume.reset()
    states = {}
    for tick,(f,offset) in enumerate(steps):
        # Between exposures, keep the ground rule of the one before.
        nearest = max((i for i,g in enumerate(frames) if g<=f), key=lambda i:(frames[i],-i), default=0)
        k = frames.index(f) if f in frames else nearest
        pose(spec,shaped(spec,grab(donor,f),f),turned(spec,f),f,offset,tick+clock,(ground[k],ground[k],0))
        states[f] = costume.snapshot()
    return states


def resting():
    """The first Idle pose and its cloth, which finished moves settle toward."""
    spec = CLIPS['Idle']
    donor, extra = load(spec['source'])
    s.render.fps = 30
    first = spec['frames'][0]
    states = simulate(spec,donor,[(first,Vector())]*40,0,spec['frames'],['foot']*len(spec['frames']))
    found = shaped(spec,grab(donor,first),first), states[first], spec['blade'][0]
    for o in extra:
        bpy.data.objects.remove(o)
    return found


rested = None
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
    fps = spec.get('fps',15)
    rate = drawing_rate(key,spec) or fps
    # A foe's blow snaps: nothing is drawn between the end of its windup and the exposure after the strike.
    snaps = {k for s in strikes for k in (s-1,s)} if who.get('snap') else ()
    # Loops run one unseen cycle first so the cloth meets itself at the seam.
    if loop:
        ends = []
        for f in (first,last):
            s.frame_set(f)
            ends.append(donor.matrix_world @ donor.pose.bones[hips].head)
        stride = Matrix.Rotation(math.radians(turned(spec,first)),3,'Z') @ (ends[1]-ends[0])
        stride.z = 0
        stride *= len(span)/max(1,len(span)-1)
        steps = [(f,Vector()) for f in span]+[(f,stride) for f in span]
    else:
        steps = [(f,Vector()) for f in range(max(0,first-WARMUP),last+1)]
    # The cloth clock reads as the source frame on every drawn exposure.
    clock = first-len(span) if loop else steps[0][0]
    # Moves that end on their feet ease into the Idle stance over their last exposure.
    settle = spec.get('settle', spec.get('kind','none')!='none')
    if settle and not rested:
        rested = resting()
    # Simulate every source frame first. Loops keep the second cycle.
    states = simulate(spec,donor,steps,clock,frames,ground)
    # Then draw at the character's rate between the exposures. A held pose is drawn once.
    clip_time = curve(frames, frames[0]+len(span) if loop else None)
    aims = curve(blade, blade[0] if loop else None) if blade else lambda u: 0
    total = math.ceil(count*rate/fps)
    drawings, images, seen = [], [], {}
    carried = []
    for n in range(total):
        u = n*count/total
        k = int(u+1e-6)
        t = 0 if k in snaps else max(0,u-k)
        to = (k+1)%count if loop else min(k+1,count-1)
        a, b = frames[k], frames[to]
        f = clip_time(k+t)
        rest_of = [m for m in range(total) if int(m*count/total+1e-6)==count-1]
        if settle and k==count-1:
            t = (rest_of.index(n)+1)/(len(rest_of)+1)
            t = t*t*(3-2*t)
            mark, f = (a,'settle',round(t,3)), a
        elif t<1e-6 or a==b:
            mark, f, t = (a,), a, 0
        elif b<a or b-a>FAR or k in spec.get('blend',()):
            end = b+len(span) if loop and to==0 else b
            t = (f-a)/(end-a)
            mark = (a,b,round(t,3))
        else:
            mark = (round(f,3),)
        if mark not in seen:
            seen[mark] = len(images)
            low_rule, high_rule = ground[k], ground[to]
            aim = aims(k+t) if blade else 0
            if 'settle' in mark:
                yaw = turned(spec,a)*(1-t)
                body_pose = blend(shaped(spec,grab(donor,a),a),rested[0],t)
                costume.tween = states[a],rested[1],t
                high_rule = 'foot'
                aim = blade[k]+(rested[2]-blade[k])*t if blade else 0
            elif len(mark)==3:
                yaw = turned(spec,a)
                yaw += (turned(spec,b)-yaw)*t
                body_pose = blend(shaped(spec,grab(donor,a),a),shaped(spec,grab(donor,b),b),t)
                costume.tween = states[a],states[b],t
            else:
                yaw = turned(spec,f)
                body_pose = shaped(spec,grab(donor,f),f)
                low = math.floor(f)
                costume.tween = states[low],states[min(last,low+1)],f-low
            data = pose(spec,body_pose,yaw,f,Vector(),f,(low_rule,high_rule,t),aim)
            saya = bpy.data.objects.get('Saya')
            if saya:
                saya.hide_render = bool(blade)
            s.render.filepath = str(out / f'{key}_{len(images):02d}.png')
            bpy.ops.render.render(write_still=True)
            print('SHOT',key,n,mark,flush=True)
            images.append(data)
            if key == 'Idle' and n == 0 and not draft:
                # Native close-up for inspecting the ink bevels.
                cam.data.ortho_scale, cam.location.y, rise = who['portrait']
                cam.location.z = costume.eye.z + rise
                s.render.filepath = str(out/'portrait.png')
                bpy.ops.render.render(write_still=True)
                cam.location = (-.4,0,.35*scale)
                cam.data.ortho_scale = scale
        drawings.append(seen[mark])
        # How far the source carried the hips by this drawing. The strip stays centred on them, so the game
        # moves the fighter by it to keep the planted foot still.
        root = images[seen[mark]]['root']
        if 'settle' in mark:
            root = hips_forward(spec,donor,a)
        elif loop and to==0 and len(mark)==3:
            # Across the seam he walks on into the next cycle, not back to the start of this one.
            root = hips_forward(spec,donor,a)
            root += (hips_forward(spec,donor,first)-stride.y*UNIT-root)*t
        carried.append(root)
    exposures = [images[drawings[min(total-1,math.ceil(k*total/count-1e-6))]] for k in range(count)]
    for data in images:
        data.pop('root',None)
    entry = dict(id=key,fileName=key+'.png',source=spec['source'],cellWidth=CELL,cellHeight=CELL,frameCount=count,
                 fps=fps,loop=loop,pivotNormalized=[.5,.15],attackType=spec.get('kind','none'),
                 weapon='drawn' if blade else 'sheathed',strikes=strikes,
                 activeStartFrame=strikes[0] if strikes else -1,
                 activeEndFrame=min(count-1,strikes[-1]+1) if strikes else -1,
                 cancelFrame=spec.get('cancel',count),drawings=drawings,images=images,
                 travel=[round(r-carried[0],4) for r in carried],moves=list(spec.get('moves',())),stride=round(-stride.y*UNIT,4) if loop else 0,
                 frames=exposures)
    # One manifest per clip lets several Blender processes share an export.
    (out/f'{key}.json').write_text(json.dumps(entry,indent=2))
    for o in extra:
        bpy.data.objects.remove(o)
