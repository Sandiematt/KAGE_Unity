"""The game's fire, burning: the Tripo flames (docs/flame-tripo-ledger.md) brought to life, one heat picture for each frame of a loop.

  blender -b --factory-startup -P Tools/flame_art/burn.py -- OUT KIND [KIND ...] [--frames 32] [--only 0,8,16]

KIND is pyre, row, jet, lick or burst (KINDS below). What is rendered is no colour but heat: 0 outside, little at the rim of a tongue, most in the middle of it, less the older and the higher it is. sheet.py
packs it and the game's shader (KageFlame.shader) cuts it into flat tones.

How it burns. Tripo sculpted one tongue with a belly, an S and a hooked tip (Flame_Lick), a whole fire of them (Flame_Pyre) and a blast (Flame_Jet). Every kind is made of many such tongues, each with a life of
its own, as an animator draws them: it comes up out of the bed, stretches, the bend in it wanders upward with it, its foot pinches off, it floats away, cools and is eaten up. Then it starts again at the
bottom. Each goes round once or twice in the loop, so the last frame runs into the first.
"""
import math, os, sys
from pathlib import Path
import bpy
import numpy as np

TAU = 2*math.pi
ROOT = Path(__file__).resolve().parents[2]
MESHES = ROOT/'Assets/Kage/Art/Tripo/Flame'
args = sys.argv[sys.argv.index('--')+1:]


def option(name, default):
    return args.pop(args.index(name)+1) if name in args and not args.__setitem__(args.index(name),name) else default


FRAMES = int(option('--frames',32))
ONLY = [int(v) for v in option('--only','').split(',') if v]
args = [a for a in args if not a.startswith('--')]
OUT, WANTED = Path(args[0]), args[1:]
SCALE = 2                       # rendered this much larger than the cell


def smooth(a, b, x):
    t = np.clip((x-a)/(b-a),0,1)
    return t*t*(3-2*t)


def mix(a, b, t):
    return a+(b-a)*t


def load(name, keep):
    bpy.ops.object.select_all(action='DESELECT')
    bpy.ops.wm.stl_import(filepath=str(MESHES/f'{name}.stl'))
    ob = bpy.context.selected_objects[0]
    bpy.context.view_layer.objects.active = ob
    if len(ob.data.polygons)>keep:
        m = ob.modifiers.new('d','DECIMATE'); m.ratio = keep/len(ob.data.polygons); bpy.ops.object.modifier_apply(modifier='d')
    co = np.empty(len(ob.data.vertices)*3); ob.data.vertices.foreach_get('co',co); co = co.reshape(-1,3)
    # Tripo's front looks along X: here the picture is X-Z and the eye looks along +Y
    co = np.c_[co[:,1],co[:,0],co[:,2]-co[:,2].min()]
    faces = np.empty(len(ob.data.polygons)*3,int); ob.data.polygons.foreach_get('vertices',faces)
    bpy.data.objects.remove(ob)
    return co, faces.reshape(-1,3)[:,::-1]


class Tongue:
    """A copy of a sculpt with its own place, size and hour."""
    def __init__(self, shape, n, **at):
        self.co, faces = shape
        self.at = at
        me = bpy.data.meshes.new(f'tongue {n}')
        me.from_pydata(self.co.tolist(),[],faces.tolist())
        me.polygons.foreach_set('use_smooth',[True]*len(me.polygons))
        me.attributes.new('heat','FLOAT','POINT')
        me.materials.append(HEAT)
        self.ob = bpy.data.objects.new(me.name,me)
        bpy.context.scene.collection.objects.link(self.ob)

    def put(self, co, heat):
        me = self.ob.data
        me.vertices.foreach_set('co',co.ravel())
        me.attributes['heat'].data.foreach_set('value',np.broadcast_to(heat,(len(co),)).ravel().astype(np.float32))
        me.update()


def heat_material():
    m = bpy.data.materials.new('heat'); m.use_nodes = True
    t = m.node_tree; t.nodes.clear()
    new, link = t.nodes.new, t.links.new
    out, glow, geo, eye, own, power, times = (new('ShaderNode'+n) for n in ('OutputMaterial','Emission','NewGeometry','VectorMath','Attribute','Math','Math'))
    eye.operation = 'DOT_PRODUCT'; eye.inputs[1].default_value = (0,-1,0)
    own.attribute_name = 'heat'
    power.operation, power.inputs[1].default_value, power.use_clamp = 'POWER', .85, True
    times.operation = 'MULTIPLY'
    link(geo.outputs['Normal'],eye.inputs[0]); link(eye.outputs['Value'],power.inputs[0])
    link(power.outputs[0],times.inputs[0]); link(own.outputs['Fac'],times.inputs[1])
    link(times.outputs[0],glow.inputs[0]); link(glow.outputs[0],out.inputs[0])
    return m


def rising(tongue, t):
    """One tongue of a standing fire at the hour t of the loop, 0 to 1."""
    a, v = tongue.at, tongue.co
    u = (t*a.get('times',1)+a['hour'])%1
    h, tall, wide = v[:,2], a['tall'], a['wide']
    grow = mix(.55,1,smooth(0,.3,u))*mix(1,.62,smooth(.55,1,u))
    foot = mix(-.16,.74,smooth(.30,.95,u))          # its foot pinches together, higher and higher up, until only the hook is left and floats
    pinch = smooth(foot,foot+.30,h)
    turn = math.radians(a.get('yaw',0)+30*math.sin(TAU*(u+a['hour'])))
    c, s = math.cos(turn), math.sin(turn)
    x, y = (v[:,0]*c-v[:,1]*s)*a.get('flip',1), v[:,0]*s+v[:,1]*c
    z = mix(-.80,a.get('rise',.55),u**.92)*tall+h*tall*mix(.82,1.18,smooth(0,.55,u))*mix(1,.80,smooth(.6,1,u))
    bend = .055*tall*np.sin(TAU*(1.15*z/tall-t*a.get('times',1)+a['hour']*.35))*smooth(.05,.9,z/tall)
    lean = a.get('lean',0)*np.clip(z,0,None)**1.5
    co = np.c_[a['x']+x*wide*grow*pinch+bend+lean,a.get('deep',0)+y*wide*grow*pinch,z]
    heat = mix(1.02,.70,smooth(.1,1,h))*mix(1,.30,smooth(.56,1,u))*smooth(0,.12,u)
    tongue.put(co,heat*a.get('hot',1))


def bed(ball, t):
    """What lies under the tongues, so that the foot of the fire never opens."""
    a, v = ball.at, ball.co
    beat = 1+.12*math.sin(TAU*(t*a.get('times',1)+a['hour']))
    co = np.c_[a['x']+v[:,0]*a['wide'],a.get('deep',0)+v[:,1]*a['wide'],v[:,2]*a['tall']*beat-.25*a['tall']]
    ball.put(co,a.get('hot',1)*mix(1.0,.80,smooth(.2,1,v[:,2])))


def blown(blast, t):
    """The stream out of a spout. The sculpt is a cone full of swept-back curls, and a cone that grows out of its own point is the same cone: so each copy only grows, its curls travel outward, and the next one
    comes up inside it while it is eaten away."""
    a, v = blast.at, blast.co
    u = (t+a['hour'])%1
    size = a['far']*.42*(1.25/.42)**u
    x, y, z = v[:,0]+.5, v[:,1]*a['flip'], (v[:,2]-.317)*a['flip']
    curl = .030*np.sin(TAU*(2.2*x*size/a['far']-t+a['hour']))*smooth(.1,.9,x)
    co = np.c_[x*size,a['deep']*size+y*size*1.2,a['mid']+(z*.78+curl)*size+.05*size*x**3]
    far = x*size/a['far']
    heat = mix(1.06,.74,smooth(.1,1,far))*smooth(0,.14,u)*mix(1,.06,smooth(.50,1,u))*mix(1,0,smooth(.84,1.05,far))
    blast.put(co,heat)


def torn(tongue, t):
    """A tongue that the stream tears off its end, its hook ahead."""
    a, v = tongue.at, tongue.co
    u = (t*a.get('times',1)+a['hour'])%1
    at = mix(.58,1.02,1-(1-u)**1.5)*a['far']
    size = a['wide']*mix(.5,1,smooth(0,.4,u))*mix(1,.5,smooth(.5,1,u))
    h = v[:,2]
    pinch = smooth(mix(-.3,.6,u),mix(0,.95,u),h)
    side = a['side']*at*.46
    co = np.c_[at+(h-.5)*a['tall'],a['deep']+v[:,1]*size*pinch,a['mid']+side*(1+.5*h*a['tall'])+v[:,0]*a['flip']*size*pinch+.16*u*u]
    tongue.put(co,mix(1.0,.62,smooth(.1,1,h))*mix(1,.30,smooth(.5,1,u))*smooth(0,.25,u))


def flung(tongue, t):
    """A tongue of a burst, once and not again: out from the middle, and eaten up."""
    a, v = tongue.at, tongue.co
    late = a['hour']
    u = np.clip((t-late)/(1-late-a.get('soon',0)),0,1)
    out = a['far']*(1-(1-u)**2.6)
    size = a['wide']*mix(.45,1,smooth(0,.25,u))*mix(1,.10,smooth(.30,1,u))
    long = a['tall']*mix(.35,1,smooth(0,.30,u))*mix(1,.55,smooth(.4,1,u))
    h = v[:,2]
    side = v[:,0]*a.get('flip',1)*size
    d, n = np.array([math.cos(a['way']),math.sin(a['way'])]), np.array([-math.sin(a['way']),math.cos(a['way'])])
    along = out*.72+h*long
    p = d[None]*along[:,None]+n[None]*side[:,None]
    p[:,1] += .22*u*u*a['far']
    heat = mix(1.1,.72,smooth(.1,1,h))*mix(1,.05,smooth(.22,.95,u))
    tongue.put(np.c_[p[:,0],a.get('deep',0)+v[:,1]*size,p[:,1]],float(u<1)*heat*a.get('hot',1))


def bursts(blast, t):
    """A blast of a burst: out of the middle at once, then it is eaten up from its foot."""
    a, v = blast.at, blast.co
    u = np.clip((t-a['hour'])/(1-a['hour']-a['soon']),0,1)
    size = a['far']*(1-(1-u)**3.2)*mix(1,1.14,u)
    x, z = v[:,0]+.5, (v[:,2]-.317)*a['flip']*a['fat']
    c, s = math.cos(a['way']+.25*a['flip']*u), math.sin(a['way']+.25*a['flip']*u)
    near = mix(0,1,smooth(u*.95-.25,u*.95+.05,x))           # hollow from the middle
    co = np.c_[(x*c-z*s)*size,a['deep']+v[:,1]*size,(x*s+z*c)*size+.16*u*u]
    blast.put(co,float(0<u<1)*mix(1.12,.80,smooth(.2,1,x))*mix(1,.06,smooth(.20,.92,u))*near)


def sphere():
    bpy.ops.mesh.primitive_uv_sphere_add(segments=40,ring_count=24,radius=.5,location=(0,0,.5))
    ob = bpy.context.active_object; bpy.ops.object.transform_apply(location=True)
    bpy.ops.object.modifier_add(type='TRIANGULATE'); bpy.ops.object.modifier_apply(modifier=ob.modifiers[0].name)
    co = np.array([v.co for v in ob.data.vertices]); f = np.array([p.vertices for p in ob.data.polygons]); bpy.data.objects.remove(ob)
    return co, f


def make(kind):
    """The tongues of a kind and how each moves, and what the cell shows: px wide and high, and the metres of this scene from left to right, and the height of its lower edge."""
    dice = np.random.default_rng({'pyre':5,'row':11,'jet':4,'lick':2,'burst':9}[kind])
    lick, ball, blast = load('Flame_Lick',7000), sphere(), load('Flame_Jet',16000) if kind in ('jet','burst') else None
    n, out = [0], []

    def add(shape, move, **at):
        out.append((Tongue(shape,n[0],**at),move)); n[0] += 1

    if kind=='pyre':
        # highest in the middle. The hours go round by the golden section, so that no two neighbours are born together
        for i in range(17):
            x = (i-8)/8; near = 1-abs(x)**1.5
            add(lick,rising,x=.30*x+dice.uniform(-.02,.02),deep=dice.uniform(-.16,.16),tall=mix(.36,.80,near)*dice.uniform(.9,1.1),wide=mix(.52,.88,near)*dice.uniform(.85,1.1),
                hour=(i*.618)%1,flip=1 if (i*7)%3 else -1,yaw=dice.uniform(-30,30),rise=mix(.35,.62,near),times=1 if near>.45 else 2,lean=-.10*x)
        for i in range(5):
            add(ball,bed,x=(i-2)*.125,deep=.12,wide=.26,tall=mix(.34,.20,abs(i-2)/2),hour=i*.37,times=2,hot=.98)
        return out, (144,256), .76, -.005
    if kind=='row':
        wide = 368/112
        for i in range(46):
            x = (i+dice.uniform(-.3,.3))/46*wide
            at = dict(deep=dice.uniform(-.2,.2),tall=dice.uniform(.40,.74),wide=dice.uniform(.80,1.25),hour=(i*.618)%1,flip=1 if (i*5)%3 else -1,yaw=dice.uniform(-35,35),
                      rise=dice.uniform(.25,.55),times=1 if i%3 else 2)
            for side in (-1,0,1):
                if -.5<x+side*wide<wide+.5:
                    add(lick,rising,x=x+side*wide,**at)
        for i in range(-1,21):
            add(ball,bed,x=(i+.5)*wide/20,deep=.35,wide=.36,tall=.17+.03*math.sin(i%20*2.4),hour=(i%20)*.37,times=2,hot=.95)
        return out, (368,112), wide, -.005
    if kind=='jet':
        wide = 272/144
        for i in range(4):
            add(blast,blown,far=1.74,hour=i/4,flip=1 if i%2 else -1,deep=.10*(i%2),mid=.46)
        for i in range(16):
            add(lick,torn,far=1.50*dice.uniform(.85,1.0),side=dice.uniform(-.72,.72),wide=dice.uniform(.38,.68),tall=dice.uniform(.24,.38),hour=(i*.618)%1,flip=1 if i%2 else -1,deep=dice.uniform(-.5,-.2),mid=.46)
        return out, (272,144), wide, -.02
    if kind=='lick':
        for i in range(6):
            add(lick,rising,x=(i-2.5)*.022,deep=dice.uniform(-.08,.08),tall=dice.uniform(.46,.62),wide=dice.uniform(.72,.95),hour=(i*.618)%1,flip=1 if i%2 else -1,yaw=dice.uniform(-20,20),
                rise=.52,times=1 if i%3 else 2)
        add(ball,bed,x=0,deep=.08,wide=.27,tall=.36,hour=0,times=2,hot=1)
        return out, (96,144), .70, -.02
    if kind=='burst':
        for i in range(9):
            way = TAU*(i+dice.uniform(-.25,.25))/9
            add(blast,bursts,way=way,far=dice.uniform(.66,.84)*(1+.12*max(0,math.sin(way))),fat=dice.uniform(.95,1.25),hour=dice.uniform(0,.05),soon=dice.uniform(0,.22),flip=1 if i%2 else -1,deep=.12*(i%3-1))
        for i in range(20):
            way = TAU*(i+dice.uniform(-.4,.4))/20
            add(lick,flung,way=way,far=dice.uniform(.40,.62)*(1+.12*max(0,math.sin(way))),wide=dice.uniform(.45,.8),tall=dice.uniform(.28,.50),hour=dice.uniform(0,.08),soon=dice.uniform(0,.3),
                flip=1 if i%2 else -1,deep=dice.uniform(-.4,-.2))
        return out, (192,192), 2.0, -1.0
    raise SystemExit('no such fire: '+kind)


scene = bpy.context.scene
bpy.ops.object.select_all(action='SELECT'); bpy.ops.object.delete()
HEAT = heat_material()
for engine in ('BLENDER_EEVEE','BLENDER_EEVEE_NEXT'):
    try:
        scene.render.engine = engine; break
    except TypeError:
        pass
scene.render.film_transparent = False
world = bpy.data.worlds.new('dark'); scene.world = world; world.use_nodes = True
for node in world.node_tree.nodes:
    if node.type=='BACKGROUND':
        node.inputs[0].default_value = (0,0,0,1); node.inputs[1].default_value = 0
scene.view_settings.view_transform = 'Raw'
picture = scene.render.image_settings
picture.file_format, picture.color_mode, picture.color_depth = 'PNG', 'BW', '16'
scene.eevee.taa_render_samples = 8
eye = bpy.data.objects.new('eye',bpy.data.cameras.new('eye')); scene.collection.objects.link(eye); scene.camera = eye
eye.data.type, eye.data.clip_end, eye.rotation_euler = 'ORTHO', 40, (math.pi/2,0,0)
OUT.mkdir(parents=True,exist_ok=True)
for kind in WANTED:
    for ob in [o for o in scene.objects if o.type=='MESH']:
        bpy.data.objects.remove(ob)
    tongues, (w,h), metres, low = make(kind)
    scene.render.resolution_x, scene.render.resolution_y = w*SCALE, h*SCALE
    eye.data.sensor_fit, eye.data.ortho_scale = 'HORIZONTAL', metres
    left = 0 if kind in ('row','jet') else -metres/2
    eye.location = (left+metres/2,-10,low+metres*h/w/2)
    for frame in ONLY or range(FRAMES):
        t = frame/FRAMES
        for tongue,move in tongues:
            move(tongue,t)
        scene.render.filepath = str(OUT/f'{kind}_{frame:02d}.png')
        bpy.ops.render.render(write_still=True)
    print('BURNT',kind,len(tongues),'tongues')
