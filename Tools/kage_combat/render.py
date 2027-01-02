"""Render one fighter's combat strips with Blender 5.2.

blender -b --factory-startup --python-exit-code 1 -P render.py -- [--character Kage] [--draft | --tween | --measure | --pose-only | --depth-only] [--depth] [--approved] [--rest] [Clip ...]

No clip names renders all of them. --draft halves the resolution and
draws the exposures only, for pose checks. --tween halves it too, with every drawing between them. --measure draws nothing: it prints how far the hips, chest and
head turn toward the camera, in the source and in the finished pose.
A set with layers (contract.layered: Kage's own but for his tachi and the yari) is drawn without hair. Its full-size pictures come with a depth picture
each, <Clip>_00_depth.png, and the clip's JSON holds the pose of his joints and the points for effects (layers.py). --draft and --tween leave the depth out
unless --depth asks for it. --approved spreads a clip's drawings as the
manifest in the project has them, and not as played_kage.json would today, so that they fit the places of the sheet that is there (pack.py --relayer).
--depth-only draws the depth pictures again and leaves the
colour pictures that are there. --rest draws only the pictures that pack.py --like could not make
(like_rest.json in the output folder). --pose-only draws nothing and writes <Clip>_pose.json: the same entry, every drawing's joints and points in it.
KAGE_OUT overrides the output folder (default <project>/Temp/<out of the character>).
"""
import bpy
import json
import math
import os
import sys
from itertools import accumulate
from pathlib import Path
from mathutils import Matrix, Quaternion, Vector

here = Path(__file__).resolve().parent
sys.path.insert(0, str(here))
sys.dont_write_bytecode = True
import look
import characters
import contract
import layers
import master as master_body
import played
import stance

# The packs. The old folder came with the master body and was lost in December 2026. The Combat Library is the same packs downloaded again onto another
# model, so its takes are turned and fitted as Raikon's are (ROLLS), and the master is built from master.json (master.py). KAGE_TAKES names another folder.
OLD, LIBRARY = Path("D:/SETUP's/kage_2"), Path('D:/GAME DEV/Combat Library')
source = Path(os.environ.get('KAGE_TAKES') or (OLD if OLD.exists() else LIBRARY))
AGAIN = 'raikon'    # whose bone turns the takes of the Combat Library need: they were exported with the same model
# More folders of takes. 'raikon:Great Sword Slash(1)' is the file of that name in any subfolder of his.
FOLDERS = {'raikon': Path('E:/PROJECTS/KAGE MATERIALS/RAIKON/raikon combat moves'), 'akari': LIBRARY/'Akari'}
# Raikon's own folder is gone (December 2026). The Combat Library has all 29 takes his clips use, these nine under other numbers. Found and checked by posing
# all 70 clips again and comparing hands, feet, knees and elbows with the approved manifest: the right take is within a centimetre, a wrong one 20 to 40 off.
TWINS = {'Great Sword Slash': 'great sword slash (2)', 'Great Sword Slash(1)': 'great sword slash (3)', 'Great Sword Slash(2)': 'great sword slash (4)',
         'Great Sword Slash(3)': 'great sword slash', 'Great Sword Slash(4)': 'great sword slash (5)', 'Great Sword Kick(1)': 'great sword kick (2)',
         'Punching(1)': 'Punching', 'Kicking': 'Kicking(2)', 'Kicking(1)': 'Kicking(3)'}
# How each bone of a folder's skeleton is turned about itself against the master's: a source turn times this is the master's. Bones not named are the
# same. Measured from takes that are in both folders ('Great Sword Power Up' and others), where it is constant to a tenth of a degree. Without it
# Raikon's chest would sit back to front and his sword hand turned over.
ROLLS = {'raikon': {
    **dict.fromkeys(('Spine','Spine1','Spine2'),(0,0,-.9953,-.0971)),
    'LeftShoulder': (.9829,.1341,-.1252,-.016), 'LeftArm': (.9938,0,-.1112,0), 'LeftForeArm': (.9936,0,-.1133,0), 'LeftHand': (.9936,0,-.1133,0),
    'RightShoulder': (.9832,.1346,.1226,.0114), 'RightArm': (-.1222,0,.9925,0), 'RightForeArm': (.1238,0,-.9923,0), 'RightHand': (.1238,0,-.9923,0),
    'LeftLeg': (.9994,0,.0356,0), 'LeftFoot': (-.9858,.0486,.1297,-.0949),
    **dict.fromkeys(('LeftToeBase','LeftToe_End'),(-.9881,-.1109,-.0737,-.0768)),
    'RightLeg': (.955,0,-.2967,0), 'RightFoot': (.9499,.0077,.2957,-.1007),
    **dict.fromkeys(('RightToeBase','RightToe_End'),(.8879,.3072,.3149,-.1345)),
}, 'akari': {   # the female skeleton of Combat Library/Akari. Worked out from the two rest poses: the same sum gives Raikon's table to within 1.1 degrees
    'Hips': (0.7071,-0.7071,0,0), 'Neck': (0.7071,-0.7071,-0,0), 'Head': (0.7071,-0.7071,0,0),
    'Spine': (0.9999,-0.0172,0,0), 'Spine1': (0.9999,-0.0171,0,0), 'Spine2': (0.9999,-0.0171,0,0),
    'LeftShoulder': (0.9653,-0.2526,-0.0579,0.0311), 'LeftArm': (0.9974,0,-0.0719,-0), 'LeftForeArm': (0.9965,-0,-0.0833,0), 'LeftHand': (0.9965,-0,-0.0833,0),
    'RightShoulder': (0.9659,-0.2482,0.0466,-0.0562), 'RightArm': (0.9989,-0,0.046,0), 'RightForeArm': (0.9983,-0,0.0577,-0), 'RightHand': (0.9983,0,0.0577,-0),
    'LeftUpLeg': (1,0,0.0013,-0), 'LeftLeg': (0.9842,0,-0.1771,0), 'LeftFoot': (0.9822,0.1036,-0.0227,-0.1549), 'LeftToeBase': (0.9846,0.1139,0.1108,0.0725), 'LeftToe_End': (0.952,0.038,0.0701,-0.2955),
    'RightUpLeg': (1,0,0.0015,-0), 'RightLeg': (0.9982,-0,-0.0598,-0), 'RightFoot': (0.9803,0.0722,-0.0777,0.1665), 'RightToeBase': (0.9349,0.3356,-0.1141,0.0177), 'RightToe_End': (0.9677,0.0307,-0.0295,0.2484),
}, 'takashi': {   # Combat Library/Takashi, a third skeleton: nearly Akari's. From the rest poses of 'great sword slash' and 'Withdrawing Sword' by the same sum, and Raikon's table on top of it
    'Hips': (.7071,-.7071,0,0), 'Neck': (.7071,-.7071,0,0), 'Head': (.7071,-.7071,0,0), 'HeadTop_End': (.7071,-.7071,0,0), **dict.fromkeys(('Spine','Spine1','Spine2'),(.9981,-.062,0,0)),
    'LeftShoulder': (.9937,.0666,-.0889,-.0135), 'LeftArm': (.9964,0,-.0848,0), 'LeftForeArm': (.9963,0,-.0855,0), 'LeftHand': (.9963,0,-.0855,0),
    'RightShoulder': (.9942,.0677,.0831,.0056), 'RightArm': (.9969,0,.0791,0), 'RightForeArm': (.9968,0,.0799,0), 'RightHand': (.9968,0,.0799,0),
    'LeftLeg': (.9996,0,.0282,0), 'LeftFoot': (.9969,-.0554,-.0489,.0283), **dict.fromkeys(('LeftToeBase','LeftToe_End'),(.9992,-.0146,.0265,.0261)),
    'RightLeg': (.9984,0,-.0562,0), 'RightFoot': (.9966,-.0582,.0539,-.0219), **dict.fromkeys(('RightToeBase','RightToe_End'),(.9991,-.0258,-.0257,-.0228)),
}}
FPS = 30       # what a source frame counts in every clip table: frame 1 is the start of a take, frame 31 a second later
master = 'Standing Melee Attack Horizontal'  # Same mesh as Front Facing, in the bind pose dynamics.py measures
args = sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
who = characters.pick(args)
CLIPS = {key: stance.fields(who,key,move) for key,move in who['clips'].items()}

out = Path(os.environ.get('KAGE_OUT') or here.parents[1] / 'Temp' / who['out'])
out.mkdir(parents=True, exist_ok=True)
measure = '--measure' in args
pose_only = '--pose-only' in args
layered = contract.layered(who)
assert layered or not pose_only, who['id']+' has no layers: there are no poses to write'
draft = '--draft' in args or measure
half = draft or '--tween' in args
only_depth = '--depth-only' in args
deep = layered and not measure and not pose_only and (not half or '--depth' in args or only_depth)
wanted = [a for a in args if not a.startswith('--')] or list(CLIPS)
unknown = [k for k in wanted if k not in CLIPS]
assert not unknown, f'Unknown clips {unknown}'
# The sub-bosses' moves, and how long the game shows each exposure of Kage's clips. Two files, as two tests write them.
PLAYED = {}
for name in ('played.json','played_kage.json'):
    if (here/name).exists():
        PLAYED.update(json.loads((here/name).read_text()))
# A fighter the exporter does not know may bring his moves with him, in the same form.
if who.get('played'):
    PLAYED.setdefault(who['id'],who['played'])
# The clips as the project's manifest has them, for --approved.
APPROVED = {}
if '--approved' in args:
    APPROVED = {c['id']:c for c in json.loads((here.parents[1]/'Assets/Kage/Art/Sprites'/who['dest']/who['manifest']).read_text())['clips']}
REST = json.loads((out/layers.REST).read_text()) if '--rest' in args else {}
CREEP = who.get('creep')
SIZE = who['size']
scale = .172/SIZE   # metres across one cell, which is always 5.12 world units
CELL = 768     # pixels
# A big fighter or a long weapon gets a wider canvas at the same pixels per unit. Points still count in cells,
# so they may lie outside 0 to 1.
CANVAS = who.get('canvas',1)
WARMUP = 14    # source frames simulated before the first exposure
UNIT = 5.12/scale      # world units per metre
# The clips whose manifest says where his neck is: from the hips to it is the lean of his body, which a fall may only turn one way.
# Impaled is no fall, but his weapon comes to rest on the deck in it too, and the game puts Kage's through his head: its manifest says where that is.
FALLS = ('Death','Launched','GetUp','KnockOutLoser','Impaled')
FAR = 40       # a longer jump in the source crosses other moves, so blend the two poses instead

bpy.ops.wm.read_factory_settings(use_empty=True)
s = bpy.context.scene
update = bpy.context.view_layer.update


def leg(armature):
    """World length of the left leg, hip socket to ankle, in the rest pose."""
    bones, world = armature.data.bones, armature.matrix_world
    return (world @ bones['mixamorig:LeftUpLeg'].head_local - world @ bones['mixamorig:LeftFoot'].head_local).length


# How much each source's hip positions are scaled to the master's skeleton. The Mixamo packs share its size; the Rokoko takes
# (Finishers/) are built 23 times larger, so their hips would travel 23 times too far. Raikon's takes are 8 times larger. Only a size that differs
# by more than a quarter is corrected, so every pack source renders exactly as before.
GROW = {}
FIT = {}       # the bone turns of ROLLS, by armature, for a take whose skeleton is not the master's


def take(name):
    """The FBX of a source: a path under the folder of the packs, or 'raikon:' and a file name.

    The Combat Library sorts a few singles into other folders, so a take that is not where the old packs had it is looked for by its name.
    """
    folder, _, file = name.rpartition(':')
    if not folder:
        path = source / (name + '.fbx')
        if path.exists():
            return path
        found = sorted(p for p in source.rglob('*.fbx') if p.stem.lower()==Path(name).name.lower())
        assert found, f'No take is called {name} in {source}'
        assert len({p.stat().st_size for p in found})==1, (name,'could be any of',found)
        return found[0]
    assert folder in FOLDERS, f'No folder of takes is called {folder}: {name}'
    if folder=='raikon' and not FOLDERS[folder].exists():
        return take(TWINS.get(file,file))
    found = [p for p in FOLDERS[folder].rglob('*.fbx') if p.stem==file]
    assert len(found)==1, (name, 'is in no subfolder' if not found else 'is in more than one subfolder', FOLDERS[folder])
    return found[0]


def slow_down(armature, per=1):
    """Count a take in frames of FPS, whatever rate it was recorded at. The importer has set the scene to that rate and put the first key on frame 1.

    per: how many frames of the clip tables a thirtieth of a second is. The old Finishers/ takes were recorded at 60 a second and the tables count them so.
    """
    k = FPS*s.render.fps_base/s.render.fps*per
    if abs(k-1)<1e-6:
        return
    for layer in armature.animation_data.action.layers:
        for strip in layer.strips:
            for bag in strip.channelbags:
                for line in bag.fcurves:
                    for field in ('co','handle_left','handle_right'):
                        points = [0.]*2*len(line.keyframe_points)
                        line.keyframe_points.foreach_get(field,points)
                        points[::2] = [1+(t-1)*k for t in points[::2]]
                        line.keyframe_points.foreach_set(field,points)
                    line.update()


def load(name):
    """Import an FBX. Returns its armature and every object it created."""
    before = set(bpy.data.objects)
    pictures = set(bpy.data.images)
    bpy.ops.import_scene.fbx(filepath=str(take(name)), use_image_search=False)
    new = [o for o in bpy.data.objects if o not in before]
    armature = next(o for o in new if o.type == 'ARMATURE')
    FIT.pop(armature.name,None)     # Blender gives the name of a take that is gone to the next one
    whose = name.split(':')[0] if ':' in name else 'takashi' if name.startswith('Takashi/') else AGAIN if source!=OLD else None
    if whose:
        # These come with a skinned model, which only costs time and memory: the take is all that is wanted.
        for o in new:
            if o.type=='MESH':
                bpy.data.meshes.remove(o.data)
        new = [armature]
        for image in set(bpy.data.images)-pictures:
            bpy.data.images.remove(image)
        slow_down(armature,2 if name.startswith('Finishers/') else 1)
        FIT[armature.name] = {'mixamorig:'+bone: Quaternion(q).normalized() for bone,q in ROLLS[whose].items()}
    if GROW:
        k = GROW['master']/leg(armature)
        GROW[armature.name] = k if abs(k-1) > .25 else 1
    return armature, new


rig, parts = load(master) if source==OLD else master_body.build(bpy)
GROW['master'] = leg(rig)
rig.animation_data_clear()
body = next(o for o in parts if o.type == 'MESH')
hips = 'mixamorig:Hips'
sword, hilt, tip, costume = look.build(rig, body, who)
if layered:
    costume.layers = True
if deep:
    layers.add_switch(bpy)
# A costume may draw longer thighs than the rig's (legs), and longer shins (shins). The knee or ankle and everything below it move down the bone.
LEGS, SHINS = getattr(costume, 'legs', 1.), getattr(costume, 'shins', 1.)
# Its trunk may be longer as well (torso): the chest, the neck and all that hangs from them move up the spine.
TORSO = getattr(costume, 'torso', 1.)
TORSO = 1. if callable(TORSO) else TORSO       # Kage's costume has a method of that name, which draws his gi
TRUNK = ('mixamorig:Spine1','mixamorig:Spine2','mixamorig:Neck') if TORSO!=1 else ()
KNEES = ('mixamorig:LeftLeg','mixamorig:RightLeg')
ANKLES = ('mixamorig:LeftFoot','mixamorig:RightFoot') if SHINS!=1 else ()
if LEGS!=1 or SHINS!=1 or TORSO!=1 or any(c.get(k) is not None for c in CLIPS.values() for k in ('stance_yaw','chest_yaw')):
    # A connected bone ignores where the pose puts it, so free the knees from their thighs.
    bpy.context.view_layer.objects.active = rig
    bpy.ops.object.mode_set(mode='EDIT')
    for name in KNEES+ANKLES+TRUNK+('mixamorig:LeftUpLeg','mixamorig:RightUpLeg'):
        rig.data.edit_bones[name].use_connect = False
    bpy.ops.object.mode_set(mode='OBJECT')

bpy.ops.object.camera_add(location=(-.4,0,.35*scale*CANVAS),rotation=(math.pi/2,0,-math.pi/2))
cam = s.camera = bpy.context.object
cam.data.type = 'ORTHO'
cam.data.ortho_scale = scale*CANVAS
cam.data.clip_start = .001
bpy.ops.object.light_add(type='SUN', location=(-.3,-.4,.6))
sun = bpy.context.object
sun.rotation_euler = (-sun.location).to_track_quat('-Z','Y').to_euler()
sun.data.energy = 3.5
sun.data.use_shadow = False
s.render.engine = 'BLENDER_EEVEE'
s.eevee.taa_render_samples = 8 if half else int(os.environ.get('KAGE_SAMPLES') or 20)      # 8 do for a set that is packed at half scale
s.render.resolution_x = s.render.resolution_y = round(CELL*CANVAS)
s.render.resolution_percentage = 50 if half else 100
s.render.film_transparent = True
s.render.image_settings.color_mode = 'RGBA'
s.view_settings.view_transform = 'Standard'

rest = {b.name: (b.parent.matrix_local.inverted() @ b.matrix_local if b.parent else b.matrix_local.copy())
        for b in rig.data.bones}


class Splice:
    """A clip cut together from several sources, for moves the packs don't have.

    source is a list of (time, source, source frame), the sources from any folder of takes, and the clip's frames are times on it, 30 a second. Between two
    keys of one source it plays that source, forwards or backwards. Otherwise it blends the two poses. The hips
    don't jump along the ground where the source changes.
    """
    def __init__(self, keys):
        self.keys, self.extra, self.rigs = keys, [], {}
        for _,path,_ in keys:
            if path not in self.rigs:
                self.rigs[path], new = load(path)
                self.extra += new
        s.render.fps = 30
        self.at, spot = [], Vector()
        for i,(_,path,frame) in enumerate(keys):
            root = grab(self.rigs[path],frame)[1]
            if i and not self.plays(i-1):
                old = grab(self.rigs[keys[i-1][1]],keys[i-1][2])[1]
                spot = spot+old-root
                spot.z = 0
            self.at.append(spot)

    def plays(self, i):
        (_,a,f),(_,b,g) = self.keys[i],self.keys[i+1]
        return a==b and abs(g-f)<=FAR

    def grab(self, time):
        i = max((i for i,k in enumerate(self.keys) if k[0]<=time), default=0)
        now, path, frame = self.keys[i]
        if i==len(self.keys)-1 and time>now:
            # past its end it plays on in its last source
            turns, root = grab(self.rigs[path],frame+time-now)
            return turns, root+self.at[i]
        t = 0 if time<=now or i==len(self.keys)-1 else (time-now)/(self.keys[i+1][0]-now)
        if t==0 or self.plays(i):
            to = self.keys[i+1][2] if t else frame
            turns, root = grab(self.rigs[path],frame+(to-frame)*t)
            return turns, root+self.at[i]
        _, other, there = self.keys[i+1]
        a, b = grab(self.rigs[path],frame), grab(self.rigs[other],there)
        return {n:q.slerp(b[0][n],t) for n,q in a[0].items()}, (a[1]+self.at[i]).lerp(b[1]+self.at[i+1],t)


def open_source(spec):
    """The donor of a clip and the objects to delete after it."""
    if isinstance(spec['source'],list):
        donor = Splice(spec['source'])
        return donor, donor.extra
    donor, extra = load(spec['source'])
    s.render.fps = 30
    return donor, extra


def fit_legs(donor, turns):
    """Aim the legs of a take with other proportions so that each ankle is where it is in the take, seen from its hip socket.

    Raikon's thigh is 10 times the master's and his shin 5 times. With his own angles on the master's bones the feet would come down elsewhere.
    """
    unit, world = rig.matrix_world.to_scale().x, donor.matrix_world
    for side in ('Left','Right'):
        up, low, foot = ('mixamorig:'+side+n for n in ('UpLeg','Leg','Foot'))
        socket, knee, ankle = (world @ donor.pose.bones[n].head for n in (up,low,foot))
        thigh, shin = turns[up] @ (rest[low].translation*unit), turns[low] @ (rest[foot].translation*unit)
        a, b = thigh.length, shin.length
        axis = (ankle-socket)*GROW[donor.name]
        d = max(abs(a-b)*1.001,min(axis.length,(a+b)*.9995))
        axis.normalize()
        fore = knee-socket
        fore = (fore-axis*fore.dot(axis)).normalized()
        along = (a*a+d*d-b*b)/(2*d)
        bent_at = axis*along+fore*math.sqrt(max(0,a*a-along*along))
        turns[up] = thigh.rotation_difference(bent_at) @ turns[up]
        turns[low] = shin.rotation_difference(axis*d-bent_at) @ turns[low]


def grab(donor, frame):
    """World rotation of every bone and the hip position at a source frame."""
    if isinstance(donor,Splice):
        return donor.grab(frame)
    whole = math.floor(frame)
    s.frame_set(whole, subframe=frame-whole)
    update()
    world = donor.matrix_world
    turns = {}

    def turn(p):
        # The Rokoko sources have no end bones (HeadTop_End, the toe ends): such a bone keeps its rest turn on its parent.
        if p.name not in turns:
            own = donor.pose.bones.get(p.name)
            turns[p.name] = ((world @ own.matrix).to_quaternion() if own else
                             turn(p.parent) @ rest[p.name].to_quaternion())
        return turns[p.name]
    for p in rig.pose.bones:
        turn(p)
    if donor.name in FIT:
        for name, roll in FIT[donor.name].items():
            turns[name] = turns[name] @ roll
        fit_legs(donor,turns)
    root = world @ donor.pose.bones[hips].head
    k = GROW.get(donor.name, 1)
    return turns, root if k == 1 else root*k


def taken(spec, donor, frame):
    """A source pose. A clip with calm keeps only that part of the source's sway about its first pose."""
    grabbed = grab(donor,frame)
    if spec.get('centre'):
        # A take recorded far from the origin: yaw would swing the hips round it, so measure them from his first stand instead.
        # 'still' keeps the hips over one spot all through: a spin on the spot, whose cloth would whip out with the take's own lunge.
        if spec['centre']=='still':
            origin = Vector((grabbed[1].x,grabbed[1].y,0))
        else:
            if 'origin' not in spec:
                first = grab(donor,min(spec['frames']))[1]
                spec['origin'] = Vector((first.x,first.y,0))
            origin = spec['origin']
        grabbed = grabbed[0], grabbed[1]-origin
    calm = spec.get('calm')
    if calm is None:
        return grabbed
    if 'still' not in spec:
        spec['still'] = grab(donor,min(spec['frames']))
    turns, root = spec['still']
    return {n: turns[n].slerp(q,calm) for n,q in grabbed[0].items()}, root.lerp(grabbed[1],calm)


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


def bind_turn(name):
    """From the upright character coordinates into a bone's rest orientation."""
    rest = rig.data.bones['mixamorig:'+name].matrix_local.to_quaternion()
    return costume.upright @ rig.matrix_world.to_quaternion() @ rest


def rotate_chain(turns, bone, q):
    top = rig.data.bones['mixamorig:'+bone]
    for child in [top,*top.children_recursive]:
        turns[child.name] = q @ turns[child.name]


def heading(turns, name):
    """Degrees a bone has turned from profile toward the camera."""
    turn = turns['mixamorig:'+name] @ bind_turn(name).inverted()
    if name=='Head':
        ahead = turn @ Vector((0,-1,0))
        return math.degrees(math.atan2(-ahead.x,-ahead.y))
    across = turn @ Vector((1,0,0))
    return -math.degrees(math.atan2(across.y,across.x))


def headings(turns):
    return [heading(turns,name) for name in ('Hips','Spine2','Head')]


def prepare(spec, donor):
    """Note how far a loop's source stands open on average, so its swing can be kept."""
    if spec.get('swing') and 'mean' not in spec:
        found = [headings(bent(spec,taken(spec,donor,f)[0],f)) for f in spec['frames']]
        spec['mean'] = [stance.average(a) for a in zip(*found)]


def bent(spec, turns, frame):
    """Turn limbs in the picture plane by the clip's bend."""
    for name, degrees in spec.get('bend',{}).items():
        rotate_chain(turns,name,Quaternion((1,0,0),math.radians(eased(spec,degrees,frame))))
    return turns


def open_stance(turns, hip_yaw, chest_yaw, mean=None):
    """Turn hips and chest to a target opening toward -X. Compensate hip sockets to keep both leg
    chains and root travel intact. The upper body turns as a unit from Spine2 up.
    With mean, a loop's average opening, the whole loop turns by one angle and keeps its swing.
    """
    def correction(k, name, wanted):
        if wanted is None:
            return Quaternion()
        return Quaternion((0,0,1),-math.radians(wanted-(mean[k] if mean else heading(turns,name))))

    pelvis, chest = correction(0,'Hips',hip_yaw),correction(1,'Spine2',chest_yaw)
    shift = {}
    for side in ('Left','Right'):
        leg = 'mixamorig:'+side+'UpLeg'
        before = turns[hips] @ (rest[leg].translation*rig.matrix_world.to_scale().x)
        shift[leg] = before-pelvis@before
    for name, weight in (('Hips',0),('Spine',.33),('Spine1',.67)):
        key = 'mixamorig:'+name
        turns[key] = pelvis.slerp(chest,weight) @ turns[key]
    rotate_chain(turns,'Spine2',chest)
    return shift


def shaped(spec, grabbed, frame):
    """Re-pose a grabbed pose: 'bend' turns limbs in the picture plane, 'point' aims them in it, 'stand' plants the feet.

    The source keeps driving the trunk, the arms and the breathing. Returns the turns, the hip position and
    how far any hip socket is moved.
    """
    firm = (spec.get('stand') or {}).get('firm')
    if firm is not None:
        # A clip that plants its feet only for a part of itself: 1 as stand has them, 0 as the take has them.
        w = eased(spec,firm,frame)
        loose, held = spec.setdefault('_firm',({**spec,'stand':None},{**spec,'stand':{f:v for f,v in spec['stand'].items() if f!='firm'}}))
        return shaped(held,grabbed,frame) if w>=1 else shaped(loose,grabbed,frame) if w<=0 else blend(shaped(loose,grabbed,frame),shaped(held,grabbed,frame),w)
    turns, root = dict(grabbed[0]), grabbed[1].copy()
    bone = lambda name: 'mixamorig:'+name
    bent(spec,turns,frame)
    pelvis = eased(spec,spec['stance_yaw'],frame)
    chest = eased(spec,spec.get('chest_yaw'),frame)
    shift = open_stance(turns,pelvis,chest,spec.get('mean')) if pelvis is not None or chest is not None else {}
    gaze = eased(spec,spec.get('head_yaw'),frame)
    if gaze is not None:
        # Aim the Head bone itself so mask, eyes, crest and both horns move together.
        bind = bind_turn('Head')
        forward = grabbed[0][bone('Head')] @ bind.inverted() @ Vector((0,-1,0))
        pitch = max(-.18,min(.22,-forward.z*.55))
        # nod: degrees his head is bowed, for a clip that does not leave it to its source
        nod = eased(spec,spec.get('nod'),frame)
        pitch = pitch if nod is None else math.radians(nod)
        target = Quaternion((0,0,1),-math.radians(gaze)) @ Quaternion((1,0,0),pitch)
        rotate_chain(turns,'Head',target @ bind @ turns[bone('Head')].inverted())
    for name, aimed in spec.get('point',{}).items():
        degrees, weight = (eased(spec,v,frame) for v in aimed)
        if not weight:
            continue
        top = rig.data.bones[bone(name)]
        child = next(c for c in top.children if c.name in rest)
        now = (turns[top.name] @ rest[child.name].translation).normalized()
        if degrees is None:
            # Only turned about the vertical to face the way he does, so a sole stays flat.
            q = Quaternion((0,0,1),-math.atan2(now.x,-now.y)*weight)
        else:
            aim = Vector((0,-math.cos(math.radians(degrees)),math.sin(math.radians(degrees))))
            q = now.rotation_difference(now.lerp(aim,weight).normalized())
        rotate_chain(turns,name,q)
    stand = spec.get('stand')
    drop = eased(spec,spec.get('heel_drop',0),frame)
    if not stand and not drop:
        return sunk(spec,(turns,root,shift),frame)
    stand = stand or {}
    unit = rig.matrix_world.to_scale().x
    offset = lambda parent, child: turns[parent] @ (rest[child].translation*unit)
    legs = []
    for side in ('Left','Right'):
        up, low, foot = (bone(side+n) for n in ('UpLeg','Leg','Foot'))
        socket, thigh, shin = offset(hips,up), offset(up,low)*LEGS, offset(low,foot)*SHINS
        socket += shift.get(up,Vector())
        legs.append([up,low,socket,thigh,shin,root+socket+thigh+shin])
        if stand.get('flat'):
            # A twisted pelvis puts one hip ahead of the other, which would bend that knee. Both sockets
            # sit under the spine, so the two legs mirror each other in the picture.
            shift[up] = shift.get(up,Vector())+Vector((0,-socket.y,0))
            legs[-1][2] = socket+Vector((0,-socket.y,0))
    legs.sort(key=lambda leg: leg[5].y)      # -Y is forward
    if stand.get('flat'):
        # Both soles on the deck, toes forward: the feet as they are in the upright bind pose.
        upright = Quaternion((1,0,0),-math.pi/2)
        world = rig.matrix_world.to_quaternion()
        height = min(leg[5].z for leg in legs)
        for leg in legs:
            leg[5].z = height
            top = rig.data.bones[leg[1].replace('Leg','Foot')]
            for b in [top,*top.children_recursive]:
                turns[b.name] = upright @ world @ b.matrix_local.to_quaternion()
    if drop:
        # Extend the legs in the fall so the heels still support the armour.
        for leg in legs:
            leg[5].z -= drop/1000
    else:
        lift = []
        front, back, bent_to, sway = (eased(spec,stand.get(k,0),frame) for k in ('front','back','reach','sway'))
        middle = root.y
        root.y -= sway/1000
        for leg, ahead in zip(legs,(front,-back)):
            # The ankle stays at its own height and depth, at a fixed place under the hips, which sway may carry forward over it.
            ankle = leg[5]
            ankle.y = middle-ahead/1000
            gap = ankle-(root+leg[2])
            reach = (leg[3].length+leg[4].length)*bent_to
            lift.append(ankle.z+math.sqrt(reach**2-gap.x**2-gap.y**2)-(root+leg[2]).z)
        breathing = root.z-stand.setdefault('level',root.z)
        root.z += min(lift)+breathing*.5
    splay, legs_at = stand.get('splay'), [leg[0] for leg in legs]
    for up, low, socket, thigh, shin, ankle in legs:
        hip = root+socket
        axis = ankle-hip
        a, b = thigh.length, shin.length
        d = min(axis.length,(a+b)*.9995)
        axis.normalize()
        # splay: how far each knee turns out from straight ahead, the front one's degrees first
        out = math.radians(splay[legs_at.index(up)]) if splay else 0
        fore = thigh if drop else Vector((math.sin(out)*(1 if 'Left' in up else -1),-math.cos(out),0))
        fore = (fore-axis*fore.dot(axis)).normalized()
        along = (a*a+d*d-b*b)/(2*d)
        knee = axis*along+fore*math.sqrt(max(0,a*a-along*along))
        turns[up] = thigh.rotation_difference(knee) @ turns[up]
        turns[low] = shin.rotation_difference(axis*d-knee) @ turns[low]
    return turns, root, shift


def sunk(spec, posed, frame):
    """The clip's sink, off for every clip that has none: (down, forward) by exposure, mm. His hips go down and forward and both ankles stay where the take has them, so a blow lands with bent knees
    and his weight over the front foot, and no foot slides for it."""
    if not spec.get('sink'):
        return posed
    down, ahead = (eased(spec,v,frame)/1000 for v in spec['sink'])
    turns, root, shift = posed
    if abs(down)+abs(ahead)<1e-6:
        return posed
    root.y -= ahead
    root.z -= down
    for up, low, socket, thigh, shin, ankle in ankles((turns,root,shift)).values():
        axis = ankle+Vector((0,ahead,down))-socket
        m, n = thigh.length, shin.length
        d = max(abs(m-n)*1.001,min(axis.length,(m+n)*.9995))
        axis.normalize()
        fore = thigh+Vector((0,-.2,0))*thigh.length        # the knee keeps the side it bends to
        fore = (fore-axis*fore.dot(axis)).normalized()
        along = (m*m+d*d-n*n)/(2*d)
        knee = axis*along+fore*math.sqrt(max(0,m*m-along*along))
        turns[up] = thigh.rotation_difference(knee) @ turns[up]
        turns[low] = shin.rotation_difference(axis*d-knee) @ turns[low]
    return posed


def blend(a, b, t):
    shift = {n: a[2].get(n,Vector()).lerp(b[2].get(n,Vector()),t) for n in {*a[2],*b[2]}}
    return {n: q.slerp(b[0][n],t) for n,q in a[0].items()}, a[1].lerp(b[1],t), shift


def kicked(spec, turns, shift):
    """A kick of a fighter whose legs were made longer still lands where it did: the foot in the air stays as far from his hips as the shorter leg had it
    (kicks of his costume: the lengths of thigh and shin it was made with), and his knee takes up the rest."""
    old = getattr(costume,'kicks',None)
    if not old or not (spec.get('limb')=='foot' or 'foot' in (spec.get('limbs') or ())):
        return turns
    unit, legs = rig.matrix_world.to_scale().x, {}
    for side in ('Left','Right'):
        up, low, foot = ('mixamorig:'+side+n for n in ('UpLeg','Leg','Foot'))
        socket = turns[hips] @ (rest[up].translation*unit)+shift.get(up,Vector())
        thigh, shin = turns[up] @ (rest[low].translation*unit), turns[low] @ (rest[foot].translation*unit)
        legs[side] = up, low, thigh, shin, socket.z+thigh.z*LEGS+shin.z*SHINS
    turns = dict(turns)
    for side, other in (('Left','Right'),('Right','Left')):
        up, low, thigh, shin, height = legs[side]
        t = min(1,max(0,((height-legs[other][4])*1000-5)/9))
        if not t:
            continue
        want = (thigh*LEGS+shin*SHINS).lerp(thigh*old[0]+shin*old[1],t*t*(3-2*t))
        a, b = thigh.length*LEGS, shin.length*SHINS
        axis, d = want.normalized(), max(abs(a-b)*1.001,min((a+b)*.9995,want.length))
        fore = thigh+Vector((0,-.2,1))*thigh.length*.15
        fore = (fore-axis*fore.dot(axis)).normalized()
        along = (a*a+d*d-b*b)/(2*d)
        knee = axis*along+fore*math.sqrt(max(0,a*a-along*along))
        turns[up] = thigh.rotation_difference(knee) @ turns[up]
        turns[low] = shin.rotation_difference(axis*d-knee) @ turns[low]
    return turns


HOP = 3.2      # mm over the deck, as in ground: 6 cm in the fight


def ankles(posed):
    """Where each ankle is, seen from the hips, with what the two-bone solve of its leg needs."""
    turns, _, shift = posed
    unit, legs = rig.matrix_world.to_scale().x, {}
    for side in ('Left','Right'):
        up, low, foot = ('mixamorig:'+side+n for n in ('UpLeg','Leg','Foot'))
        socket = turns[hips] @ (rest[up].translation*unit)+shift.get(up,Vector())
        thigh, shin = turns[up] @ (rest[low].translation*unit)*LEGS, turns[low] @ (rest[foot].translation*unit)*SHINS
        legs[side] = up, low, socket, thigh, shin, socket+thigh+shin
    return legs


def stepping(a, b, t, body, switch=False):
    """For a clip with steps=True: a blend of two poses in which the feet change places by stepping and not by sliding through each other.

    body is the blend, a fraction t of the way from a to b. The foot that has to come forward goes first, in an arc, while the other bears him; then the other one goes.
    switch: both go at once, passing under him in one low hop (HOP), as a fighter changes his stance on the spot.
    A foot that stays within 6 cm only slides. Clips without the flag are not touched.
    """
    start, end, now = ankles(a), ankles(b), ankles(body)
    turns, unit = dict(body[0]), 1/UNIT
    far = {s: end[s][5].y-start[s][5].y for s in now}
    first = min(far,key=far.get)      # -Y is forward
    both = min(abs(v) for v in far.values())*UNIT>.06
    for side, (up,low,socket,thigh,shin,_) in now.items():
        u = t if switch or not both else min(1,t/.56) if side==first else max(0,(t-.44)/.56)
        goal = start[side][5].lerp(end[side][5],u*u*(3-2*u))
        # up to 9 cm off the deck, for a whole step
        # his hips sink or rise evenly, over whichever foot bears him
        goal.z = start[side][5].z+(end[side][5].z-start[side][5].z)*t*t*(3-2*t)
        goal.z += math.sin(math.pi*u)*min(.09,.16*max(0,abs(far[side])*UNIT-.06))*unit
        axis = goal-socket
        m, n = thigh.length, shin.length
        d = max(abs(m-n)*1.001,min(axis.length,(m+n)*.9995))
        axis.normalize()
        fore = thigh+Vector((0,-.2,0))*thigh.length
        fore = (fore-axis*fore.dot(axis)).normalized()
        along = (m*m+d*d-n*n)/(2*d)
        knee = axis*along+fore*math.sqrt(max(0,m*m-along*along))
        turns[up] = thigh.rotation_difference(knee) @ turns[up]
        turns[low] = shin.rotation_difference(axis*d-knee) @ turns[low]
    return turns, body[1], body[2]


def planted(spec, posed, n):
    """The clip's plant, off for every clip that has none: where both ankles are in every drawing, so that a foot he stands on stays where it is while the game carries him (plant_feet.py).

    A row is (right, left): metres of the fight ahead of his hips, over the deck, and how flat the sole lies, 0 as the take has it to 1. Its last number is how high his hips are.
    Hips that are too high for his legs come down as far as they must.
    """
    rows = spec.get('plant')
    if not rows:
        return posed
    feet, high = rows[min(n,len(rows)-1)][:2], rows[min(n,len(rows)-1)][2]
    turns, root, shift = dict(posed[0]), posed[1].copy(), posed[2]
    k = 2.98/1.9/UNIT
    legs, goals, sink = ankles(posed), {}, 0
    upright, world, unit = Quaternion((1,0,0),-math.pi/2), rig.matrix_world.to_quaternion(), rig.matrix_world.to_scale().x
    for side, (ahead,over,flat) in zip(('Right','Left'),feet):
        up, low, socket, thigh, shin, ankle = legs[side]
        foot = rig.data.bones['mixamorig:'+side+'Foot']
        if flat:
            for b in [foot,*foot.children_recursive]:
                turns[b.name] = turns[b.name].slerp(upright @ world @ b.matrix_local.to_quaternion(),flat)
        # The plan speaks of the ball of the foot, as the anchors do. Seen from the side his feet stand in one line, so a leg need not reach across.
        ball = turns[foot.name] @ (rest[foot.name.replace('Foot','ToeBase')].translation*unit)*.84
        goal = goals[side] = Vector((max(-.13*k,min(.13*k,ankle.x)),-ahead*k-ball.y,(over-high)*k-ball.z))
        across = (goal-socket).to_2d().length
        if over<.05:
            sink = max(sink,socket.z-goal.z-math.sqrt(max(0,((thigh.length+shin.length)*.996)**2-across**2)))
    for side in goals:
        up, low, socket, thigh, shin, _ = legs[side]
        axis = goals[side]+Vector((0,0,sink))-socket
        m, n_ = thigh.length, shin.length
        d = max(abs(m-n_)*1.001,min(axis.length,(m+n_)*.9995))
        axis.normalize()
        fore = thigh+Vector((0,-.2,0))*m        # the knee keeps the side it bends to
        fore = (fore-axis*fore.dot(axis)).normalized()
        along = (m*m+d*d-n_*n_)/(2*d)
        knee = axis*along+fore*math.sqrt(max(0,m*m-along*along))
        turns[up] = thigh.rotation_difference(knee) @ turns[up]
        turns[low] = shin.rotation_difference(axis*d-knee) @ turns[low]
    root.z -= sink
    return turns, root, shift


def copy_pose(pose, yaw, spec):
    """Put a grabbed world pose on the master.

    The pack clips ship without a skin, so their rest pose differs from the
    master's. Posed bone axes are the same skeleton, which makes a world-space copy exact.
    """
    turns, root, shift = pose
    turns = kicked(spec,turns,shift)
    space = rig.matrix_world.inverted() @ Matrix.Rotation(math.radians(yaw),4,'Z')
    spin = space.to_quaternion()
    posed = {}
    for p in rig.pose.bones:
        base = posed[p.parent.name] @ rest[p.name] if p.parent else None
        at = base.translation if p.parent else space @ root
        if p.name in shift:
            at = at+space.to_3x3() @ shift[p.name]
        if p.name in KNEES:
            top = posed[p.parent.name]
            at = top.translation+(at-top.translation)*LEGS
        if p.name in ANKLES:
            shin = posed[p.parent.name]
            at = shin.translation+(at-shin.translation)*SHINS
        if p.name in TRUNK:
            low = posed[p.parent.name]
            at = low.translation+(at-low.translation)*TORSO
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
    if draft or key not in (who.get('smooth') or CLIPS):
        return None
    return spec.get('rate',who['rate'])


def hips_forward(spec, donor, frame):
    """Where the hips are at a source frame, forward in world units."""
    root = shaped(spec,taken(spec,donor,frame),frame)[1]
    return -(Matrix.Rotation(math.radians(turned(spec,frame)),3,'Z') @ root).y*UNIT


def paces(key, count, stride):
    """Drawings for each exposure of a clip the game stretches, or None to spread them evenly.

    played.json holds a sub-boss's moves and steps, played_kage.json how long each exposure of Kage's stays. A long recovery gets the drawings it needs to run at his rate too.
    """
    him = PLAYED.get(who.get('plays') or who['id'])
    if draft or not him or drawing_rate(key,CLIPS[key]) is None:
        return None
    stays = played.stays(him,key,count,CLIPS[key].get('strikes',[]),CLIPS[key].get('moves',()),stride*1.9/2.98)
    if not stays:
        return None
    found = played.spread(stays,who['rate']/60)
    # A blow is over in three fight frames an exposure, and moves furthest in them: it keeps at least the clip's own rate, or the weapon is seen
    # a frame behind the hit (WeaponAlignmentTests).
    own = round(who['rate']/CLIPS[key].get('fps',15))
    live = {k for s in CLIPS[key].get('strikes',[]) for k in (s,s+1)}
    return [max(n,own) if k in live else n for k,n in enumerate(found)]


def breaths(spec):
    """The held poses of a clip that breathe: (first, last) exposure of each, by its field breathe. They are played out and back over a third of the drawings."""
    asked, frames, found, i = spec.get('breathe'), spec['frames'], [], 0
    while asked and i<len(frames):
        j = i
        while j+1<len(frames) and frames[j+1]==frames[i]:
            j += 1
        if j>i and (asked is True or any(i<=k<=j for k in asked)):
            found.append((i,j))
        i = j+1
    return found


def creeping(frames, strikes, loop, breathing=()):
    """The source time of each exposure. For a fighter with creep a held pose is never quite still.

    A windup sinks the last of the way into its pose while it is held, and a blow goes on a little after it has landed.
    The strike itself is on the frame the table names. A hold that breathes goes .4 of that way, since it goes it more than once.
    """
    times = list(frames)
    if not who.get('creep') or loop:
        return times
    i = 0
    while i<len(frames):
        j = i
        while j+1<len(frames) and frames[j+1]==frames[i]:
            j += 1
        held, a = j-i, frames[i]
        if held:
            before = a-frames[i-1] if i else 0
            after = frames[j+1]-a if j+1<len(frames) else 0
            struck = any(i<=s+1 and s<=j for s in strikes)
            into, on = (min(1.2,.3*d) if 0<d<=FAR else 0 for d in (before,after))
            if struck and not on and a+1.2<=max(frames):
                on = 1.2    # the next pose lies behind or far off: the blow follows through where it is
            if (i,j) in breathing:
                into, on = .4*into, .4*on
            if on and (struck or not into):
                times[i:j+1] = [a+on*n/held for n in range(held+1)]
            elif into and not struck:
                times[i:j+1] = [a-into*(1-n/held) for n in range(held+1)]
        i = j+1
    return times


def near(angle, other):
    """An angle, a whole turn on where that is the shorter way: a weapon that has gone right round settles without unwinding."""
    return angle+360*round((other-angle)/360) if who.get('creep') else angle


def limb_point(limb):
    """Contact point: one (bone, fraction) pair or the middle of several."""
    if isinstance(limb,str):
        # 'foot' or 'knee': whichever of the two is further forward in this drawing
        bone, fraction = ('Foot',.84) if limb=='foot' else ('Leg',0)
        limb = min(((side+bone,fraction) for side in ('Left','Right')),key=lambda p:(rig.matrix_world @ rig.pose.bones['mixamorig:'+p[0]].tail).y)
    pairs = [limb] if isinstance(limb[0],str) else limb
    total = Vector()
    for name, fraction in pairs:
        b = rig.pose.bones['mixamorig:'+name]
        total += rig.matrix_world @ b.head.lerp(b.tail,fraction)
    return total/len(pairs)


def carried_at(spec, held, k):
    """Where a weapon is at an exposure: in the hand while the clip draws it, else slung or put away."""
    off = held is not costume.held[0]
    drawn = spec.get('blade') or off and spec.get('off_blade')
    at = spec.get('off_carry' if off else 'carry') or ('hand' if drawn else 'back' if held.spec.get('sling') else 'none')
    return at if isinstance(at,str) else at[k]


def place(held):
    """Put a weapon in the hand at its aim, or on the bone it hangs from. Armour may have tipped it up to clear the deck.

    A costume may instead set held.world, a world matrix, for a weapon that has left the hand (the Chainthrower's sickle).
    """
    if getattr(held,'world',None) is not None:
        held.socket.matrix_world = held.world
        return
    unit = rig.matrix_world.to_scale().x
    if held.at=='back':
        sling = held.spec['sling']
        bone = sling.get('bone','Spine2')
        along = Vector(sling['along']).normalized()
        edge = along.cross(Vector((0,1,0))).normalized()*(-1 if sling.get('flip') else 1)
        turn = costume.frame(bone) @ Matrix((along,edge.cross(along),edge)).transposed().to_quaternion()
        at = (costume.position(bone)+costume.frame(bone) @ Vector(sling['at']))/1000
        held.socket.matrix_world = Matrix.LocRotScale(at,turn,rig.matrix_world.to_scale())
        return
    # The hand socket stays fixed. Animate wrist aim in bone space for each drawing.
    parent = (rig.matrix_world @ rig.pose.bones['mixamorig:'+held.side+'Hand'].matrix).to_quaternion()
    aim = Matrix.Rotation(-math.pi/2-math.radians(held.yaw),3,'Z') @ Matrix.Rotation(-math.radians(held.aim),3,'Y')
    held.socket.rotation_quaternion = parent.inverted() @ aim.to_quaternion()
    # Kage offsets the sword for his drawn glove. Solid equipment stays on the socket.
    held.socket.location = held.rest + parent.inverted() @ Vector((costume.weapon_shift/1000/unit,0,0))
    if held.solid and getattr(costume,'falls',False):
        # A fist flung down on the deck would drive the weapon through it. It lies on its lowest part, or the edge of its guard.
        update()
        s_, c_ = math.sin(math.radians(held.aim)), math.cos(math.radians(held.aim))
        solid = getattr(held.solid,'vertices',None)
        low = min(p.x*s_+p.z*c_ for p in solid) if solid else -getattr(costume,'guard',0)
        lift = max(0,.6*costume.ink-low-held.socket.matrix_world.translation.z*1000)
        held.socket.location += parent.inverted() @ Vector((0,0,lift/1000/unit))


def blade_at(held):
    """Hilt and tip of a weapon, or of the fist that has none."""
    if not held.solid:
        b = rig.pose.bones['mixamorig:'+held.side+'Hand']
        return [rig.matrix_world @ b.head.lerp(b.tail,t) for t in (0,.5)]
    return [ob.matrix_world.translation for ob in (held.hilt,held.tip)]


# How far in front of a point his own limb, sleeve or trouser leg may be, mm. Whatever is nearer the camera than that hides it.
OWN = dict(eyes=3, hands=5, feet=6, knees=8, elbows=7, guard=4, scabbard=5, chest=14, hips=14, load=5)


def hidden(at, own):
    """Whether his body is drawn over a place. Weapons pass over him all the time and don't count, nor does what this drawing leaves out."""
    graph = bpy.context.evaluated_depsgraph_get()
    sockets, loose = {held.socket for held in costume.held}, getattr(costume,'LOOSE',())
    ahead = Vector((1,0,0))
    start = Vector((cam.location.x,at.y,at.z))
    while start.x<at.x-own/1000:
        hit, place, _, _, ob, _ = s.ray_cast(graph,start,ahead,distance=at.x-own/1000-start.x)
        if not hit:
            return False
        if not ob.original.hide_render and ob.original.parent not in sockets and not (loose and ob.original.name.startswith(loose)):
            return True
        start.x = place.x+1e-5
    return False


def anchors():
    """The points of contract.ANCHORS on the finished pose, for a character with anchors=True.

    His costume may know better: an optional method anchors() of it returns {name: world place in metres, or None for a point he has not},
    for as many of the names as it likes. The bones answer for the rest.
    """
    def bone(name, along=0.):
        b = rig.pose.bones['mixamorig:'+name]
        return rig.matrix_world @ b.head.lerp(b.tail,along)
    places = dict(eyes=costume.eye, chest=(bone('Spine2')+bone('Neck'))/2, hips=bone('Hips'),
                  scabbard=(costume.position('Hips')+costume.frame('Hips') @ Vector((9,-5,5)))/1000)
    for short, side in (('R','Right'),('L','Left')):
        places.update({'hand'+short:bone(side+'Hand',.5), 'foot'+short:bone(side+'Foot',.84),
                       'knee'+short:bone(side+'Leg'), 'elbow'+short:bone(side+'ForeArm')})
    if hasattr(costume,'anchors'):
        own = costume.anchors()
        unknown = set(own)-{n for names in contract.ANCHORS.values() for n in names}
        assert not unknown, f'The costume names points nobody knows: {unknown}'
        places.update(own)
    if 'guard' not in places and costume.held[0].solid:
        # A sword that is put away has its guard on the mouth of the scabbard.
        places['guard'] = places['scabbard'] if costume.held[0].at=='none' else costume.held[0].hilt.matrix_world.translation
    found = {}
    for field, names in contract.ANCHORS.items():
        if any(places.get(n) is None for n in names):
            continue
        found[field] = []
        for n in names:
            behind = hidden(places[n],OWN[field]) or n=='eyes' and not getattr(costume,'eye_facing',True)
            found[field] += [round(v,4) for v in uv(places[n])]+[int(behind)]
    return found


def pose(spec, body_pose, yaw, frame, offset, tick, ground, angle=None, off_angle=0, exposure=0, weapon_yaw=None):
    """Pose and dress the fighter. ground is (rule, next rule, fraction). An angle draws the costume. weapon_yaw replaces the clip's own."""
    rig.location = (0,0,0)
    update()
    if spec.get('calm') is not None and 'stands' not in spec:
        # A quiet idle breathes over feet that stand still: it is centred on the hips of its first pose, and the hips move.
        copy_pose(shaped(spec,spec['still'],min(spec['frames'])), yaw, spec)
        update()
        root = rig.matrix_world @ rig.pose.bones[hips].head
        spec['stands'] = Vector((root.x,root.y,0))
    copy_pose(body_pose, yaw, spec)
    update()
    root = rig.matrix_world @ rig.pose.bones[hips].head
    travel = spec.get('stands',Vector((root.x,root.y,0)))
    rig.location = -travel
    costume.orient_head(spec.get('head','level')=='level', spec.get('lifts',()))
    update()
    boot, floor, cuffs = costume.measure()
    # foot: lowest boot on the deck. body: lowest skin point on the deck. natural: source height.
    heights = {'foot':boot,'body':floor,'natural':0}
    # a number: his lowest point is that many mm over the deck, for a leap the game gives no height
    under, after = (floor-g/1000 if isinstance(g,(int,float)) else heights[g] for g in ground[:2])
    drop = under+(after-under)*ground[2]
    rig.location.z = -drop
    for cuff in cuffs:
        cuff.z -= drop*1000
    update()
    draw = angle is not None
    costume.aim, costume.clip, costume.exposure = angle or 0, spec, exposure
    costume.weapon_yaw = eased(spec,spec.get('weapon_yaw',0),frame) if weapon_yaw is None else weapon_yaw
    for held in costume.held:
        main = held is costume.held[0]
        held.at = carried_at(spec,held,exposure)
        held.aim = costume.aim if main else off_angle
        held.yaw = costume.weapon_yaw if main else eased(spec,spec.get('off_yaw',costume.weapon_yaw),frame)
        held.show()
    # With empty hands the katana rides in its scabbard.
    costume.sheathed = costume.held[0].at!='hand'
    costume.step(tick,(travel+offset)*1000,cuffs,draw)
    if not draw:
        return
    for held in costume.held:
        place(held)
    update()
    main, *others = [[uv(p) for p in blade_at(held)] for held in costume.held]
    ends = main[1:]+[o[1] for o in others]
    # An unarmed blow lands with its limb, any other with the weapon, or the weapons, the clip names in blow.
    blow = spec.get('blow','main')
    end = ends[-1] if blow=='off' else max(ends) if blow=='both' else ends[0]
    limb = spec['limbs'][exposure] if spec.get('limbs') else spec.get('limb')
    turned_to = {p.name: (rig.matrix_world @ p.matrix).to_quaternion() for p in rig.pose.bones}
    data = dict(sourceFrame=round(frame,2),eye=uv(costume.eye),
                eyeFacing=getattr(costume,'eye_facing',True),neck=uv(rig.matrix_world @ rig.pose.bones['mixamorig:Neck'].head),
                head=[c for n in ('Head','HeadTop_End') for c in uv(rig.matrix_world @ rig.pose.bones['mixamorig:'+n].head)],pivot=uv(rig.matrix_world @ rig.pose.bones[hips].head),
                grounded=ground[0]==ground[1]=='foot',Blade_Hilt=main[0],Blade_Tip=main[1],
                contact=uv(limb_point(limb)) if limb else end, root=-travel.y*UNIT,
                stance=[round(v,2) for v in headings(turned_to)])
    for hilt, tip in others:
        data.update(Off_Hilt=hilt,Off_Tip=tip)
    if getattr(costume,'falls',False) and hasattr(costume,'heels'):
        # measured before the body was put on the deck
        data['heels'] = [c for p in costume.heels() for c in uv(p-Vector((0,0,drop)))]
    if who.get('anchors') or layered:
        data.update(anchors())
    if layered:
        data.update(headAnchor=layers.head_anchor(costume,uv,hidden),pose=layers.joints(costume))
    return data


def simulate(spec, donor, steps, clock, frames, ground):
    """Run the cloth over every source frame. Returns the state after each. A clock of None reads the source frame itself."""
    costume.reset()
    states = {}
    for tick,(f,offset) in enumerate(steps):
        # Between exposures, keep the ground rule of the one before.
        nearest = max((i for i,g in enumerate(frames) if g<=f), key=lambda i:(frames[i],-i), default=0)
        k = frames.index(f) if f in frames else nearest
        pose(spec,shaped(spec,taken(spec,donor,f),f),turned(spec,f),f,offset,f if clock is None else tick+clock,(ground[k],ground[k],0))
        states[f] = costume.snapshot()
    return states


def resting(idle, k=0):
    """The first pose of an idle and its cloth, which finished moves settle toward. k: another exposure, of a jump a blow in the air comes out of."""
    spec = CLIPS[idle]
    donor, extra = open_source(spec)
    prepare(spec,donor)
    first = spec['frames'][k]
    states = simulate(spec,donor,[(first,Vector())]*40,0,spec['frames'],['foot']*len(spec['frames']))
    blade = spec.get('blade') or [0]*len(spec['frames'])
    found = shaped(spec,taken(spec,donor,first),first), states[first], blade[k], (spec.get('off_blade') or blade)[k], eased(spec,spec.get('weapon_yaw',0),first)
    for o in extra:
        bpy.data.objects.remove(o)
    return found


def widen(canvas):
    """Frame a picture this many cells wide. Pixels per unit and the feet stay where they are."""
    cam.data.ortho_scale = scale*canvas
    cam.location = (-.4,0,.35*scale*canvas)
    s.render.resolution_x = s.render.resolution_y = round(CELL*canvas)


rests = {}
for key in wanted:
    spec = CLIPS[key]
    frames = spec['frames']
    canvas = max(CANVAS,spec.get('canvas',0))
    widen(canvas)
    # Full-size pictures of a set with layers are drawn several to a render call, unless --no-tray asks for one each.
    tray = layers.Tray(bpy,cam,body,costume,round(CELL*canvas),scale*canvas,out) if deep and not half and '--no-tray' not in args else None
    costume.falls = contract.base(key) in FALLS
    count = len(frames)
    blade = spec.get('blade')
    ground = spec.get('ground','foot')
    ground = [ground]*count if isinstance(ground,str) else ground
    loop = spec.get('loop',False)
    strikes = spec.get('strikes',[])
    for option in ('stance_yaw','chest_yaw','head_yaw','weapon_yaw','off_yaw','heel_drop'):
        keys = spec.get(option)
        if isinstance(keys,list):
            assert len(keys)==count and len(set(zip(frames,keys)))==len(set(frames)), (key,option,'one value per source pose')
    assert not blade or len(blade)==count, (key,'one blade angle per exposure')
    assert all(isinstance(spec.get(c),(str,type(None))) or len(spec[c])==count for c in ('off_blade','carry','off_carry')), \
        (key,'one off_blade, carry and off_carry per exposure')
    assert len(spec.get('limbs',ground))==count, (key,'one of limbs per exposure')
    assert len(ground)==count and all(0<=k<count for k in strikes), key
    donor, extra = open_source(spec)
    prepare(spec,donor)
    for o in extra:
        o.hide_render = True
    off_blade = spec.get('off_blade') or blade
    first, last = min(frames), math.ceil(max(frames))
    # A pendulum loop plays its source out and back again over the same drawings, as breathing does.
    swings = spec.get('pendulum')
    assert not swings or loop and frames[0]==first and 'period' not in spec, (key,'a pendulum loops from its first source frame and has no period')
    span = list(range(first,first+spec.get('period',last-first+1)))
    fps = spec.get('fps',15)
    rate = drawing_rate(key,spec) or fps
    # A foe's blow snaps: nothing is drawn between the end of its windup and the exposure after the strike.
    snaps = {k for s in strikes for k in (s-1,s)} if who.get('snap') else ()
    # Loops run one unseen cycle first so the cloth meets itself at the seam.
    if swings:
        stride, ground_by = Vector(), 0
        steps = [(f,Vector()) for f in ([first]*WARMUP+(span+span[-2:0:-1])*3+[first])]
    elif loop:
        ends = []
        for f in (first,span[-1]):
            ends.append(grab(donor,f)[1])
        stride = Matrix.Rotation(math.radians(turned(spec,first)),3,'Z') @ (ends[1]-ends[0])
        stride.z = 0
        stride *= len(span)/max(1,len(span)-1)
        # How far the ground goes by in one cycle, whichever way he walks: the game counts his steps by it.
        ground_by = abs(stride.y)*UNIT if contract.base(key)=='WalkBack' else -stride.y*UNIT
        steps = [(f,Vector()) for f in span]+[(f,stride) for f in span]
    else:
        # A splice holds its first pose before it starts, so the cloth has come to rest in it.
        steps = [(f,Vector()) for f in range(first-WARMUP if isinstance(donor,Splice) else max(0,first-WARMUP),last+1)]
    # The cloth clock reads as the source frame on every drawn exposure.
    clock = None if swings else first-len(span) if loop else steps[0][0]
    # Moves that end on their feet ease into the Idle stance over their last exposure.
    settle = spec.get('settle', spec.get('kind','none')!='none')
    # An attack of a fighter with enter flows out of the Idle stance over its first exposure, instead of standing wound up in one frame.
    # A blow in the air (leaps of the character file) flows out of the top of his jump.
    early = key in APPROVED and key in contract.EARLY.get(who['id'],())
    who['creep'], spec['saya_free'] = CREEP and not early and not spec.get('frozen'), early       # frozen: each held pose of this clip is one picture
    enter = not early and spec.get('enter', bool(who.get('enter')) and spec.get('kind','none')!='none')
    rested = begun = None
    if enter:
        # The idle is the one of the stance he strikes in: Garan's cleaver is in his hands before his cleaver blows, not on his back.
        leap = key in who.get('leaps',())
        stand = contract.variant('Idle',spec.get('stance') or contract.stance(key))
        above = contract.variant('Jump',spec.get('stance'))
        if leap:
            stand = above if above in CLIPS else 'Jump'
        begun = rests['leap '+stand if leap else stand] = rests.get('leap '+stand if leap else stand) or resting(stand,3 if leap else 0)
    if settle:
        # He settles into the idle of the stance he is in.
        idle = contract.variant('Idle',spec.get('stance') or contract.stance(key))
        rested = rests[idle] = rests.get(idle) or resting(idle)
    # Simulate every source frame first. Loops keep the second cycle.
    states = simulate(spec,donor,steps,clock,frames,ground)
    # Then draw at the character's rate between the exposures. A held pose is drawn once.
    breathing = breaths(spec)
    assert not breathing or not loop, (key,'a loop breathes with pendulum')
    source_at = creeping(frames,strikes,loop,breathing)
    clip_time = curve(source_at, frames[0]+(0 if swings else len(span)) if loop else None)
    cloth_time = None
    if 'cloth_hold' in spec:
        # Spend the approach's spare cloth samples across the breath. Body, blade and drawing order keep their own clock.
        hold = contract.cloth_hold(spec)
        assert hold, (key,'invalid cloth_hold')
        i,j,start = hold
        samples = source_at.copy()
        samples[i:j+1] = [start+(source_at[j]-start)*k/(j-i) for k in range(j-i+1)]
        cloth_time = curve(samples)
    aims, off_aims = (curve(b, b[0] if loop else None) if b else lambda u: 0 for b in (blade,off_blade))
    pace = paces(key,count,ground_by if loop else 0)
    if key in APPROVED:
        assert APPROVED[key]['frameCount']==count, (key,'has other exposures than the approved clip')
        begins = APPROVED[key].get('starts')
        pace = [b-a for a,b in zip(begins,begins[1:])] if begins else None
    starts = [0,*accumulate(pace)] if pace else None
    total = starts[-1] if pace else math.ceil(count*rate/fps)
    times = [k+j/n for k,n in enumerate(pace) for j in range(n)] if pace else [n*count/total for n in range(total)]
    for i,j in breathing if pace else ():
        # The hold lasts from its first exposure to where the last one leaves it. Its drawings are played out and back, each picture stored once.
        assert i or not enter, (key,'he comes out of his stance in the first exposure: it cannot breathe')
        times[starts[i]:starts[j]] = [i+(j-i)*x for x in played.breath(starts[j]-starts[i])]
    drawings, images, seen = [], [], {}
    carried = []
    for n in range(total):
        u = times[n]
        k = int(u+1e-6)
        t = 0 if k in snaps else max(0,u-k)
        to = (k+1)%count if loop else min(k+1,count-1)
        a, b = source_at[k], source_at[to]
        f = clip_time(k+t)
        rest_of = [m for m in range(total) if int(times[m]+1e-6)==count-1]
        come_in = [m for m in range(total) if int(times[m]+1e-6)==0] if enter else ()
        if settle and k==count-1:
            t = (rest_of.index(n)+1)/(len(rest_of)+1)
            t = t*t*(3-2*t)
            mark, f = (a,'settle',round(t,3)), a
        elif k==count-1 and t>1e-6 and who.get('creep') and not loop and spec.get('kind','none')!='none':
            # A blow that ends as it is, in the air, goes on a little instead of standing still in its last pose.
            f = a+1.2*t
            mark, t = (round(f,3),), 0
        elif t<1e-6 or a==b:
            mark, f, t = (a,), a, 0
        elif b<a and not swings or b-a>FAR or k in spec.get('blend',()):
            end = b+len(span) if loop and to==0 else b
            t = (f-a)/(end-a)
            mark = (a,b,round(t,3))
        else:
            mark = (round(f,3),)
        # How much of the clip's own pose there is: it takes over from the stance over the first exposure.
        own = 1
        if n in come_in:
            own = (come_in.index(n)+1)/(len(come_in)+.5)
            own = own*own*(3-2*own)
            mark = (*mark,'enter',round(own,3))
        # Even a held pose can lose a ring or gain a mask between exposures.
        drawing = mark, tuple(spec[field][k] for field in who.get('switches',()) if isinstance(spec.get(field),list))
        if spec.get('plant') and 'settle' not in mark:
            drawing = (*drawing,str(spec['plant'][n]))
        if drawing not in seen:
            seen[drawing] = len(images)
            low_rule, high_rule = ground[k], ground[to]
            hop = 0
            aim, off_aim = aims(k+t), off_aims(k+t)
            if 'settle' in mark:
                yaw = turned(spec,a)*(1-t)
                here = planted(spec,shaped(spec,taken(spec,donor,a),a),rest_of[0])
                body_pose = blend(here,rested[0],t)
                if spec.get('steps'):
                    # Of the blend, not of its easing: two even steps
                    even = (rest_of.index(n)+1)/(len(rest_of)+1)
                    body_pose = stepping(here,rested[0],even,body_pose,True)
                    # The hop is as high as the feet have far to go
                    far = [abs(v[5].y-ankles(rested[0])[s][5].y)*UNIT for s,v in ankles(here).items()]
                    hop = HOP*min(1,max(0,min(far)-.06)/.5)*math.sin(math.pi*even)
                costume.tween = states[a],rested[1],t
                high_rule = 'foot'
                aim, off_aim = (b[k]+(near(r,b[k])-b[k])*t if b else 0 for b,r in ((blade,rested[2]),(off_blade,rested[3])))
            elif len(mark)-(2 if own<1 else 0)==3:
                yaw = turned(spec,a)
                yaw += (turned(spec,b)-yaw)*t
                here, there = shaped(spec,taken(spec,donor,a),a), shaped(spec,taken(spec,donor,b),b)
                body_pose = blend(here,there,t)
                if spec.get('steps'):
                    body_pose = stepping(here,there,t,body_pose)
                costume.tween = states[round(a)],states[round(b)],t
            else:
                yaw = turned(spec,f)
                body_pose = shaped(spec,taken(spec,donor,f),f)
                cloth_frame = cloth_time(k+t) if cloth_time else f
                low = min(last,math.floor(cloth_frame))
                costume.tween = states[low],states[min(last,low+1)],min(1,cloth_frame-low)
            if own<1:
                # The blade comes from where the Idle holds it, the shorter way round.
                yaw -= near(turned(spec,frames[0]),0)*(1-own)
                clip_pose = body_pose
                body_pose = blend(begun[0],clip_pose,own)
                if spec.get('steps'):
                    body_pose = stepping(begun[0],clip_pose,own,body_pose)
                costume.tween = begun[1],states[round(a)],own
                heading_of, held_at, held_yaw = eased(spec,spec.get('weapon_yaw',0),f), begun[2], begun[4]
                if abs((heading_of-held_yaw+180)%360-180)>90:
                    # The clip holds the weapon turned about: the same way it points in the Idle stance, written from behind.
                    held_at, held_yaw = 180-held_at, held_yaw+180
                aim, off_aim = (r+(near(v,r)-r)*own if b else 0 for r,v,b in ((held_at,aim,blade),(begun[3],off_aim,off_blade)))
                heading_of = near(heading_of,held_yaw)
                heading_of = held_yaw+(heading_of-held_yaw)*own
            if 'settle' not in mark:
                body_pose = planted(spec,body_pose,n)
            if hop:
                low_rule = high_rule = hop
            data = pose(spec,body_pose,yaw,f,Vector(),f,(low_rule,high_rule,t),aim,off_aim,k,heading_of if own<1 else None)
            saya = bpy.data.objects.get('Saya')
            if saya:
                saya.hide_render = not costume.sheathed
            if not measure and not pose_only and (key not in REST or len(images) in REST[key]):
                shot = out/f'{key}_{len(images):02d}.png', out/f'{key}_{len(images):02d}_depth.png'
                if tray:
                    tray.add(None if only_depth else shot[0],shot[1])
                else:
                    if not only_depth:
                        s.render.filepath = str(shot[0])
                        bpy.ops.render.render(write_still=True)
                    if deep:
                        layers.draw_depth(bpy,costume,shot[1])
                print('SHOT',key,n,mark,flush=True)
            images.append(data)
            if key == 'Idle' and n == 0 and not half and not pose_only and not only_depth:
                # Native close-up for inspecting the ink bevels.
                cam.data.ortho_scale, cam.location.y, rise = who['portrait']
                cam.location.z = costume.eye.z + rise
                s.render.filepath = str(out/'portrait.png')
                bpy.ops.render.render(write_still=True)
                widen(canvas)
        drawings.append(seen[drawing])
        # How far the source carried the hips by this drawing. The strip stays centred on them, so the game
        # moves the fighter by it to keep the planted foot still.
        root = images[seen[drawing]]['root']
        if 'settle' in mark or 'enter' in mark:
            # The stance is blended in at its own place. The fighter is carried by the clip's hips alone.
            root = hips_forward(spec,donor,a if 'settle' in mark else f)
        elif loop and to==0 and len(mark)==3:
            # Across the seam he walks on into the next cycle, not back to the start of this one.
            root = hips_forward(spec,donor,a)
            root += (hips_forward(spec,donor,first)-stride.y*UNIT-root)*t
        carried.append(root)
    if measure:
        final = [images[i]['stance'] for i in drawings]
        sourced = [headings(grab(donor,f)[0]) for f in frames]
        for label, rows in (('source',sourced),('final',final)):
            print('STANCE',key,label,'average',*(f'{stance.average(a):.1f}' for a in zip(*rows)),
                  '| by exposure',*('/'.join(f'{v:.0f}' for v in r) for r in rows),flush=True)
        for o in extra:
            bpy.data.objects.remove(o)
        continue
    if tray:
        tray.draw()
    exposures = [images[drawings[starts[k] if pace else min(total-1,math.ceil(k*total/count-1e-6))]] for k in range(count)]
    for data in images:
        data.pop('root',None)
        if contract.base(key) not in FALLS:
            data.pop('neck',None)
        if contract.base(key)!='Impaled':
            data.pop('head',None)
    entry = dict(id=key,fileName=key+'.png',source=spec['source'] if isinstance(spec['source'],str) else ' + '.join(dict.fromkeys(p for _,p,_ in spec['source'])),cellWidth=CELL,cellHeight=CELL,frameCount=count,
                 fps=fps,loop=loop,pivotNormalized=[.5,.15],attackType=spec.get('kind','none'),
                 weapon='sheathed' if costume.sheathed else 'drawn',strikes=strikes,
                 activeStartFrame=strikes[0] if strikes else -1,
                 activeEndFrame=min(count-1,strikes[-1]+1) if strikes else -1,
                 cancelFrame=spec.get('cancel',count),drawings=drawings,images=images,
                 travel=[0 if spec.get('planted') else round(r-carried[0],4) for r in carried],moves=list(spec.get('moves',())),stride=round(ground_by,4) if loop else 0,
                 frames=exposures)
    if pace:
        entry['starts'] = starts
    if key in REST:
        entry['rest'] = REST[key]
    # One manifest per clip lets several Blender processes share an export.
    (out/f"{key}{'_pose' if pose_only else ''}.json").write_text(json.dumps(entry,indent=None if layered else 2))
    for o in extra:
        bpy.data.objects.remove(o)
