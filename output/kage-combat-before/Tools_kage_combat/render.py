"""Run with Blender 5.2 -b --factory-startup -P Tools/kage_combat/render.py [-- preview]."""
import bpy
import json
import math
import sys
from pathlib import Path
from mathutils import Matrix, Vector

source = Path("D:/SETUP's/kage_2")
out = Path(__file__).resolve().parents[2] / 'Temp/kage-render'
out.mkdir(parents=True, exist_ok=True)
scale = .172
# FBX frame and projected edge angle in degrees. Repeated exposures are holds.
clips = {
    'Horizontal': ('Standing Melee Attack Horizontal', 'slash',
                   [1,16,20,20,29,33,33,48,68], [38,157,166,166,6,-38,-38,6,38]),
    'Shield': ('Sword And Shield Slash', 'slash',
               [1,12,20,20,25,31,31,40,51], [55,23,145,145,-16,-57,-57,5,55]),
    'SwordFight': ('Sword Fight One', 'slash',
                   [40,56,65,65,77,81,81,88,175], [35,-25,-12,-12,25,77,77,120,35]),
    'Thrust': ('Thrust Slash', 'thrust',
               [1,12,19,19,28,31,31,61,87], [28,4,0,0,0,-5,-5,55,28]),
    'Air': ('Standing Melee Run Jump Attack', 'slash',
            [30,38,45,45,52,56,56,70,97], [163,171,160,160,-20,-14,-14,16,40]),
    'Boxing': ('Boxing', 'unarmed', [1,6,9,9,14,17,17,22,36], []),
    'Martelo': ('Martelo 2', 'kick', [1,8,12,12,16,20,20,27,39], []),
    'Chapa': ('Chapa Giratoria 2', 'kick', [26,43,51,51,55,58,58,63,72], []),
    'Stride': ('Standing Melee Run Jump Attack', 'none', [1,4,6,8,11,13,16,19],
               [27,21,16,12,21,31,38,35]),
    'Roll': ('Stand To Roll', 'none', [3,15,23,29,34,38,43,54,63], []),
}
bpy.ops.wm.read_factory_settings(use_empty=True)
s = bpy.context.scene
update = bpy.context.view_layer.update

def load(name):
    bpy.ops.import_scene.fbx(filepath=str(source / (name + '.fbx')), use_image_search=False)
    return next(o for o in bpy.context.selected_objects if o.type == 'ARMATURE')

rig = load(clips['Horizontal'][0])
body = next(o for o in s.objects if o.type == 'MESH')
hand = 'mixamorig:RightHand'
hips = 'mixamorig:Hips'
actions = {'Horizontal': rig.animation_data.action}

# Curl the distal glove vertices around the grip. This rig has no finger joints.
for side in ('Right', 'Left'):
    bone = 'mixamorig:' + side + 'Hand'
    group = body.vertex_groups[bone].index
    local = (rig.matrix_world @ rig.data.bones[bone].matrix_local).inverted() @ body.matrix_world
    for v in body.data.vertices:
        if any(g.group == group and g.weight > .55 for g in v.groups):
            p = local @ v.co
            if p.y > .245:
                p.y = .245 + (p.y - .245) * .31
                v.co = local.inverted() @ p

def emission(name, color):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    nodes = m.node_tree.nodes
    e = nodes.new('ShaderNodeEmission')
    e.inputs[0].default_value = (*color, 1)
    m.node_tree.links.new(e.outputs[0],nodes['Material Output'].inputs[0])
    return m

ink = emission('Sumi', (.001,.001,.002))
ink.use_backface_culling = True
lacquer = emission('Black lacquer',(.003,.004,.009))
m = body.data.materials[0]
nodes = m.node_tree.nodes
base = nodes['Principled BSDF'].inputs[0].links[0].from_socket
def node(kind, *args):
    n = nodes.new('ShaderNode' + kind)
    for port, value in zip(n.inputs,args):
        if hasattr(value, 'node'):
            m.node_tree.links.new(value,port)
        else:
            port.default_value = value
    return n

diffuse = node('BsdfDiffuse',(1,1,1,1))
light = node('ShaderToRGB',diffuse.outputs[0])
ramp = node('ValToRGB',light.outputs[0]).color_ramp
ramp.interpolation = 'CONSTANT'
ramp.elements[0].color = (.36,.38,.46,1)
ramp.elements[1].position = .37
mul = node('MixRGB',1,base, next(n for n in nodes if n.type=='VALTORGB').outputs[0])
mul.blend_type = 'MULTIPLY'
sat = node('HueSaturation',.5,1.38,1.55,1,mul.outputs[0])
bright = node('Math',node('RGBToBW',base).outputs[0],.155)
bright.operation = 'GREATER_THAN'
eyes = node('MixRGB',bright.outputs[0],sat.outputs[0],(1,1,1,1))
m.node_tree.links.new(node('Emission',eyes.outputs[0]).outputs[0], nodes['Material Output'].inputs[0])
body.data.materials.append(ink)
outline = body.modifiers.new('Ink contour','SOLIDIFY')
outline.use_flip_normals = True
outline.use_rim = False
outline.material_offset = 1
outline.thickness = -.00059 / body.matrix_world.to_scale().x

def empty(name):
    obj = bpy.data.objects.new(name,None)
    s.collection.objects.link(obj)
    return obj

sword = empty('Katana')
sword.parent = rig
sword.parent_type = 'BONE'
sword.parent_bone = hand
sword.location = (0,.215-rig.data.bones[hand].length,.065)
sword.rotation_mode = 'QUATERNION'
hilt,tip = empty('Blade_Hilt'),empty('Blade_Tip')
hilt.parent = tip.parent = sword
hilt.location = (.42,0,0)
tip.location = (3.76,0,.19)
steel = emission('Folded steel',(.16,.23,.32))
edge = emission('Honed edge',(.88,.96,1))
gold = emission('Brass',(.94,.48,.11))
wrap = emission('Ray skin',(.23,.018,.03))

# Sword profile in local XZ. Bevel, spine, binding and guard share one rigid parent.
def ribbon(name, mat, points, depth=0):
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata([(x,-depth,z) for x,b,t in points for z in (b,t)],[],
                     [(i,i+2,i+3,i+1) for i in range(0,len(points)*2-2,2)])
    ob = bpy.data.objects.new(name,mesh)
    s.collection.objects.link(ob)
    ob.parent = sword
    mesh.materials.append(mat)
    return ob

def blade(mat, low, high, length, depth):
    steps = []
    for i in range(33):
        t = i/32
        taper = (1-.28*t)*min(1,(1-t)*13)
        curve = .19*t*t
        steps.append((.41+length*t,curve+low*taper,curve+high*taper))
    ribbon(mat.name,mat,steps,depth)

blade(lacquer,-.118,.118,3.35,0)
blade(steel,-.08,.08,3.30,.012)
blade(edge,-.08,.004,3.29,.024)
ribbon('Grip',lacquer,[(-.86,-.087,.087),(.43,-.087,.087)])
for i in range(10):
    x = -.82 + i*.12
    ribbon('Braid',wrap,[(x,0,0),(x+.05,-.057,.057),(x+.10,0,0)],.012)
for x,w,r in [(-.89,.085,.088),(.33,.105,.315),(.435,.14,.095)]:
    ribbon('Fitting',gold,[(x,-r,r),(x+w,-r,r)],.035)

sys.path.insert(0, str(Path(__file__).resolve().parent))
sys.dont_write_bytecode = True
from dynamics import Costume
costume = Costume(rig,body,emission)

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
s.eevee.taa_render_samples = 20
s.render.resolution_x = s.render.resolution_y = 512
s.render.resolution_percentage = 100
s.render.film_transparent = True
s.render.image_settings.color_mode = 'RGBA'
s.view_settings.view_transform = 'Standard'
s.render.fps = 15

def retarget(src):
    # Transfer world-space bone directions with rest-axis correction for the A-pose.
    # Bake only shared bones to the master, dropping the donor finger channels.
    rig.animation_data.action = None
    for i in range(int(src.animation_data.action.frame_range[1])+1):
        s.frame_set(i)
        for p in rig.pose.bones:
            q = src.pose.bones.get(p.name)
            if q is None:
                continue
            rest = p.bone.matrix_local.to_quaternion()
            ref = q.bone.matrix_local.to_quaternion()
            axis = Vector((0,1,0))
            upright = Matrix.Rotation(-math.pi/2,3,'X').to_quaternion()
            correction = (upright @ rest @ axis).rotation_difference(ref @ axis) @ upright
            if p.name.endswith(('Hips','Head','Spine1','Spine2')):
                correction = upright
            rot = q.matrix.to_quaternion() @ ref.inverted() @ correction @ rest
            pos = p.head.copy() if p.parent else q.head * .041
            p.matrix = Matrix.LocRotScale(pos,rot,Vector((1,1,1)))
            update()
            p.keyframe_insert('rotation_quaternion',frame=i)
            if not p.parent:
                p.keyframe_insert('location',frame=i)
    return rig.animation_data.action

def uv(v):
    return [round(.5-v.y/scale,6),round(.15+v.z/scale,6)]

def point(name, fraction):
    b = rig.pose.bones['mixamorig:'+name]
    return rig.matrix_world @ b.head.lerp(b.tail,fraction)

def pose(key, frame, angle, draw):
    rig.location = (0,0,0)
    s.frame_set(frame)
    root = rig.matrix_world @ rig.pose.bones[hips].head
    travel = Vector((root.x,root.y,0))
    rig.location = -travel
    costume.orient_head(key)
    update()
    low,cuffs = costume.measure()
    airborne = (key=='Air' and 28<=frame<50) or (key=='Roll' and 21<=frame<43)
    if not airborne:
        rig.location.z = -low
        for cuff in cuffs:
            cuff.z -= low*1000
        update()
    costume.step(frame,travel*1000,cuffs,draw)
    if not draw:
        return
    # The hand socket stays fixed. Animate wrist aim in bone space for each exposure.
    parent = (rig.matrix_world @ rig.pose.bones[hand].matrix).to_quaternion()
    aim = Matrix.Rotation(-math.pi/2,3,'Z') @ Matrix.Rotation(-math.radians(angle),3,'Y')
    sword.rotation_quaternion = parent.inverted() @ aim.to_quaternion()
    update()
    hit = {'Boxing':('LeftHand',.27),'Martelo':('LeftFoot',.84),'Chapa':('RightFoot',.84)}
    pivot = rig.matrix_world @ rig.pose.bones[hips].head
    return dict(sourceFrame=frame,eye=uv(costume.eye),pivot=uv(pivot),bootZ=round(low if airborne else 0,7),Blade_Hilt=uv(hilt.matrix_world.translation),
                Blade_Tip=uv(tip.matrix_world.translation),contact=uv(point(*hit[key])) if key in hit else uv(tip.matrix_world.translation))

# '-- preview' renders three clips; '-- only Roll Chapa' renders just those.
args = sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
wanted = args[1:] if args[:1]==['only'] else ('Horizontal','Martelo','Shield') if 'preview' in args else tuple(clips)
for key,(name,kind,frames,angles) in clips.items():
    if key not in wanted:
        continue
    if key == 'Stride':
        actions[key] = actions['Air']
    if key not in actions:
        donor = load(name)
        for o in bpy.context.selected_objects:
            o.hide_render = True
        actions[key] = retarget(donor) if key=='Shield' else donor.animation_data.action
    rig.animation_data.action = actions[key]
    rig.animation_data.action_slot = actions[key].slots[0]
    for layer in actions[key].layers:
        for strip in layer.strips:
            for bag in strip.channelbags:
                for fc in bag.fcurves:
                    for pt in fc.keyframe_points:
                        pt.interpolation = 'CONSTANT'
    for ob in sword.children:
        ob.hide_render = not angles
    # With empty hands the katana rides in its scabbard.
    costume.sheathed = not angles
    if 'Saya' in costume.parts:
        for ob in s.objects:
            if ob.name=='Saya':
                ob.hide_render = bool(angles)
    samples = {}
    costume.reset()
    for f in range(int(actions[key].frame_range[1])+1):
        draw = f in frames
        data = pose(key,f,angles[frames.index(f)] if draw and angles else 0,draw)
        if not draw:
            continue
        samples[f] = data
        print('SHOT',key,f,samples[f],flush=True)
        s.render.filepath = str(out / f'{key}_{f}.png')
        bpy.ops.render.render(write_still=True)
        if key == 'Horizontal' and f == 1:
            # Separate native close-up for inspecting the ink bevels.
            cam.data.ortho_scale = .038
            cam.location.y = .003
            cam.location.z = costume.eye.z + .002
            s.render.filepath = str(out/'portrait.png')
            bpy.ops.render.render(write_still=True)
            cam.location = (-.4,0,.35*scale)
            cam.data.ortho_scale = scale
    entry = (dict(id=key,fileName=key+'.png',cellWidth=512,cellHeight=512,frameCount=len(frames),
                         fps=15,loop=key=='Stride',pivotNormalized=[.5,.15],activeStartFrame=4 if kind!='none' else -1,
                         activeEndFrame=5 if kind!='none' else -1,attackType=kind,frames=[samples[f] for f in frames]))
    # One manifest per clip lets several Blender processes share an export.
    (out/f'{key}.json').write_text(json.dumps(entry,indent=2))
