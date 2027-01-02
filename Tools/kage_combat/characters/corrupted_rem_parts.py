"""Corrupted Rem, put together. Needs Blender. Millimetres, upright: +X his left, -Y ahead, +Z up.

He is made of parts traced from the owner's pictures: each garment by itself, with a few flat hard-edged tones and its ink line, laid in the picture plane and led by the skeleton. How that works is in
corrupted_rem_flat.py, what lies before what and the order of a drawing in corrupted_rem_order.py. Each part of him is a module with its patterns (pixels of the pictures) and a class that this one
inherits: corrupted_rem_head.py, corrupted_rem_trunk.py, corrupted_rem_coat.py, corrupted_rem_legs.py; the sword is corrupted_rem_sword.py. corrupted_rem_trace.py makes their sheets, and
corrupted_rem_view.py shows a pose without Blender.

Clip fields over those of moves.py. One value for the clip, or one per exposure:
  blade    the sword in his right hand. He has no scabbard: with carry 'none' it is not there
  hands    'right', or 'both': his left hand is on the grip where it can reach it
  hold     mm from his right hand to his left one on the grip: ahead of it, by the guard, as the owner's picture has it; -6 is behind it. Between the two it slides along the grip
  slide    mm the grip has slid forward through his right hand: 2 with both hands on it, so that the left one clears the guard      roll   the sword turned about its haft, in half turns: 1 has the edge up
  left, right   what an empty hand does: 'fist', 'loose', 'open', 'claw' (spread and hooked: the live claw sits on it) or 'point'
  wind     0 hangs, .3 is his stance, 1.3 streams straight back, below 0 it blows from behind
  nod      degrees his head is bowed          toes   (right, left): degrees each foot points toward the camera          air   1: the deck does not tip his sword up
"""
import json
import os
from math import atan2, degrees, hypot
import bpy
import numpy as np
from mathutils import Matrix, Vector as V
from costume import X, Y, Z
from wardrobe import SIDES, ArmorCostume
from characters.raikon_parts import WIND
from characters.soma_parts import SomaCostume
from characters.corrupted_rem import AHEAD, TIP
from characters.corrupted_rem_body import Body
from characters.corrupted_rem_coat import Coat
from characters.corrupted_rem_flat import HERE, Figure
from characters.corrupted_rem_head import Head
from characters.corrupted_rem_legs import Legs
from characters.corrupted_rem_order import ORDER, drawn, placed
from characters.corrupted_rem_sword import LINE
from characters.corrupted_rem_trunk import Trunk

CELL = .7               # mm between the places of the net a part is drawn on
STEP = 1.5              # mm of depth between one part and the next
NUMBERS = dict(slide=0.,roll=0.,air=0.,hold=AHEAD)
WORDS = dict(hands='right',left='loose',right='fist')


def broad(way, least=.78):
    """A direction of the sword in the picture, never shorter than it is 38 degrees out of it."""
    long = hypot(*way)
    return way if long>=least or long<1e-4 else [v*least/long for v in way]


def nothing():
    """What the wardrobe wants to mount, and he has not: a speck, never drawn."""
    from parts import Solid
    s = Solid()
    s.profile(V(),X,Y,[(-.1,.1,.1),(.1,.1,.1)],['seam'],n=4)
    return s


def boot():
    return nothing()


def face():
    return nothing(), nothing()


def zankyo():
    """The sword as a bar, for the deck to push against. What is seen is the traced one."""
    from parts import Solid
    s = Solid()
    s.loft([[V((x,y,z)) for y,z in ((-.1,-1.),(.1,-1.),(.1,1.),(-.1,1.))] for x in (LINE[0][0],20,40)]+[[V((TIP[0],y,TIP[1])) for y in (-.01,.01,.01,-.01)]],['seam']*3)
    return s


class RemCostume(Head, Trunk, Coat, Legs, Figure, Body, SomaCostume):
    legs, shins, torso = 1.074, .890, 1.307       # the owner's model at 51 mm a metre. His hips and ankles stand where the rig's do, his trunk is longer

    def __init__(self, rig, body, emission, who):
        self.outer, self.hand_axes, self.fields = {}, {}, None
        ArmorCostume.__init__(self,rig,body,emission,who)
        for side in SIDES:
            bpy.data.objects.remove(self.parts.pop(side+' boot'))
        for name in ('Mask','Eyes'):
            bpy.data.objects.remove(self.parts.pop(name))
        self.eyes = None
        self.models, self.casts, self.caught, self.front = {}, {}, None, None
        self.weights, self.sheets, self.steel, self.scabbard_way, self.corners = {}, {}, None, None, None
        self.lows, self.nets, self.painted_, self.paints = {}, {}, {}, {}
        for name in ('head','trunk','coat','legs','sword'):
            self.open_sheet(name)
        # A painted edge is as sharp as the pixels it falls on: Blender's own filter would spread it over one and a half.
        bpy.context.scene.render.filter_size = .9
        self.begin()

    # ---- paint and nets ----
    def paint_of(self, sheet):
        """One material for each sheet: its flat tones as they are, and nothing where it is clear."""
        if sheet in self.paints:
            return self.paints[sheet]
        m = self.paints[sheet] = bpy.data.materials.new('Traced '+sheet)
        m.use_nodes = True
        nodes, link = m.node_tree.nodes, m.node_tree.links.new
        nodes.clear()
        at, picture, glow, clear, mix, out, cut = (nodes.new('ShaderNode'+n) for n in ('UVMap','TexImage','Emission','BsdfTransparent','MixShader','OutputMaterial','Math'))
        at.uv_map = 'paint'
        picture.image = bpy.data.images.load(str(HERE/f'corrupted_rem_{sheet}.png'))
        picture.extension = 'CLIP'
        cut.operation, cut.inputs[1].default_value = 'GREATER_THAN', .42
        for a,b in ((at.outputs[0],picture.inputs[0]),(picture.outputs[0],glow.inputs[0]),(picture.outputs[1],cut.inputs[0]),(cut.outputs[0],mix.inputs[0]),(clear.outputs[0],mix.inputs[1]),
                    (glow.outputs[0],mix.inputs[2]),(mix.outputs[0],out.inputs[0])):
            link(a,b)
        return m

    def net(self, part):
        """The net a part is drawn on: its places in the picture, their places in the sheet, and the faces that have paint."""
        if part in self.nets:
            return self.nets[part]
        d = self.parts_of[part]
        image = self.paint_of(d['sheet']).node_tree.nodes['Image Texture'].image
        if d['sheet'] not in self.sheets:
            self.sheets[d['sheet']] = np.array(image.pixels[:],np.float32).reshape(image.size[1],image.size[0],4)[::-1,:,3]
        x, y, w, h = d['px']
        cover = self.sheets[d['sheet']][y:y+h,x:x+w]
        n, m = max(1,int(np.ceil(d['wide']/CELL))), max(1,int(np.ceil(d['high']/CELL)))
        gx, gy = np.meshgrid(np.linspace(0,1,n+1),np.linspace(0,1,m+1))
        faces = [(j*(n+1)+i,(j+1)*(n+1)+i,(j+1)*(n+1)+i+1,j*(n+1)+i+1) for j in range(m) for i in range(n)
                 if cover[max(0,int(j/m*h)-1):int((j+1)/m*h)+2,max(0,int(i/n*w)-1):int((i+1)/n*w)+2].max()>.2]
        used = np.unique(np.array(faces))
        new = np.full((n+1)*(m+1),-1)
        new[used] = np.arange(len(used))
        gx, gy = gx.ravel()[used], gy.ravel()[used]
        u0, v0, u1, v1 = d['uv']
        self.nets[part] = placed(d,gx,gy), np.stack([u0+(u1-u0)*gx,v1-(v1-v0)*gy],1), [tuple(new[list(f)].tolist()) for f in faces]
        return self.nets[part]

    def lay(self, name, part, mapping):
        if not self.drawing:
            return
        places, uv, faces = self.net(part)
        own = name, part             # a place may have one drawing now and another one then
        if own not in self.painted_:
            data = bpy.data.meshes.new(name)
            data.from_pydata(np.zeros((len(places),3)).tolist(),[],faces)
            data.materials.append(self.paint_of(self.parts_of[part]['sheet']))
            corner = np.empty(len(data.loops),int)
            data.loops.foreach_get('vertex_index',corner)
            data.uv_layers.new(name='paint').data.foreach_set('uv',uv[corner].astype(np.float32).ravel())
            ob = self.painted_[own] = bpy.data.objects.new(name,data)
            ob.scale = (.001,)*3
            bpy.context.scene.collection.objects.link(ob)
        ob = self.painted_[own]
        # A third column is depth within the part, mm nearer to us (0 to 1): where it folds over itself.
        q = mapping(places)
        near = np.full(len(q),(len(ORDER)/2-ORDER.index(name))*STEP)-(q[:,2] if q.shape[1]>2 else 0.)
        ob.data.vertices.foreach_set('co',np.stack([near,-q[:,0],q[:,1]],1).astype(np.float32).ravel())
        ob.data.update()
        ob.hide_render = False
        self.shown.add(own)

    def hang(self, part, path, stiff, drag):
        guide = [V((0,-p[0],p[1]))+self.travel_now for p in path]
        chain = self.solve('Chain '+part,guide,V((0,.03*(self.wind-.3),0)),stiff,drag,(),.6)
        out = [np.array((-(p-self.travel_now).y,(p-self.travel_now).z)) for p in chain]
        self.swung[part] = [[round(float(x),2) for x in b-a] for a,b in zip(path,out)]
        return out

    # ---- fields ----
    def asked(self, clip, frame):
        out = {name:float(self.read(clip,name,default,frame)) for name,default in NUMBERS.items()}
        out['wind'] = self.wind_of(clip,frame)
        out.update({name:self.read(clip,name,default,frame) for name,default in WORDS.items()})
        if out['hands']=='both' and 'slide' not in clip:
            out['slide'] = 2.
        return out

    def wind_of(self, clip, frame):
        value = lambda w: WIND[w]*.3 if isinstance(w,str) else w
        wind = clip.get('wind',.3)
        return float(self.read({**clip,'wind':[value(w) for w in wind] if isinstance(wind,list) else value(wind)},'wind',.3,frame))

    def settle_fields(self, frame):
        self.fields = self.asked(self.clip,frame)
        if not self.tween:
            return
        before, after, t = self.tween
        if before.get('clip') is self.clip and after.get('clip') is self.clip and abs(after['frame']-before['frame'])<=1:
            return
        a, b = before.get('fields',self.fields), after.get('fields',self.fields)
        self.fields = {name:a[name]+(b[name]-a[name])*t for name in (*NUMBERS,'wind')}
        self.fields.update({name:(a if t<.5 else b)[name] for name in WORDS})

    def at_frame(self, name, default, frame):
        return self.fields[name] if self.fields and name in self.fields else super().at_frame(name,default,frame)

    # ---- a drawing ----
    def flat_rig(self):
        """The joints and the lean of hips, chest, head and feet, as the picture sees them: ahead and up, mm, and degrees. D: how far from us each joint is, mm."""
        bones = self.bones()
        self.J, self.D = {n:np.array((-p[1],p[2])) for n,p in bones.items()}, {n:float(p[0]) for n,p in bones.items()}
        lean = lambda n: -degrees(atan2(-(self.frame(n)@Z).y,(self.frame(n)@Z).z))
        up = self.J['Neck']-self.J['Spine1']
        self.A = dict(hips=lean('Hips'),chest=-degrees(atan2(*up)),head=lean('Head'),RightFoot=lean('RightFoot'),LeftFoot=lean('LeftFoot'),
                      hips_yaw=self.yaw_of('Hips'),chest_yaw=self.yaw_of('Spine2'),head_yaw=self.yaw_of('Head'),toes=[float(t) for t in self.toes_now()])

    def yaw_of(self, name):
        """Degrees a bone is turned from profile toward us."""
        across = self.frame(name)@X
        return -degrees(atan2(across.y,across.x))

    def toes_now(self):
        return [self.read({**self.clip,'toes':way},'toes',0,self.now) for way in self.clip.get('toes',(0,0))]

    def sword_at(self, hand):
        held = self.held[0]
        held.world = None
        self.turn_now = Matrix.Identity(3)
        if held.at!='hand':
            return None
        f = self.fields
        self.turn_now, lift = self.cleared('zankyo',held.solid.vertices,held.aim,held.yaw,float(hand[1]),f['slide'],f['roll'])
        on, up = self.turn_now@X, self.turn_now@Z
        # broad() in corrupted_rem_lines.py keeps the sword near the picture in every exposure. Between two of them it may pass through edge-on, and was gone for one drawing: it stays as broad there
        return dict(on=broad([-on.y,on.z]),up=broad([-up.y,up.z]),lift=float(lift))

    def step(self, frame, travel, cuffs, draw):
        hip = self.position('Hips')
        self.advance(hip+travel,self.frame('Hips')@X)
        self.now, self.drawing, self.shown, self.travel_now, self.swung = frame, draw, set(), travel, {}
        self.settle_fields(frame)
        self.wind = self.strength = self.fields['wind']
        self.flat_rig()
        drawn(self)
        q = self.frame('Head')
        self.eye, self.eye_facing = V((-.02,-(self.T['skull'][0]+5.2)/1000,(self.T['skull'][1]+1.4)/1000)), (q@Y).x>-.3
        if not draw:
            return
        for own,ob in self.painted_.items():
            ob.hide_render = own not in self.shown
        held = self.held[0]
        self.parts['Held weapon'].hide_render = True
        if self.sword:
            at = self.T['grip']
            held.world = Matrix.LocRotScale(V((0,-at[0],at[1]))/1000,self.turn_now.to_quaternion(),self.rig.matrix_world.to_scale())
        if os.environ.get('KAGE_POSES'):
            self.write_pose(os.environ['KAGE_POSES'])

    def write_pose(self, path):
        """For corrupted_rem_view.py: what the rig says of this drawing."""
        plain = lambda v: [round(float(x),3) for x in v]
        same = lambda c: sum(repr(self.clip.get(k))==repr(v) for k,v in c.items())/len(c)
        name = max(self.who['clips'],key=lambda k: same(self.who['clips'][k]))
        data = dict(J={n:plain(p) for n,p in self.J.items()},D={n:round(d,2) for n,d in self.D.items()},A=self.A,fields=self.fields,wind=self.wind,now=self.now,sword=self.sword,exposure=self.exposure,swung=self.swung,
                    clip={k:self.clip[k] for k in ('frames','loop','pendulum','period') if k in self.clip})
        with open(path,'a') as f:
            f.write(json.dumps([name,data])+'\n')

    def measure(self):
        """The soles, with their ink, where this pose has them."""
        sole = self.soles()
        pads = {**self.who.get('pads',{})}
        if getattr(self,'falls',False):
            pads.update(self.who.get('lying',{}))
        body = min(sole/1000,*((self.position(name).z-size)*.001 for name,size in pads.items()))
        return sole/1000, body, [self.position(s+'Leg').lerp(self.position(s+'Foot'),.55) for s in SIDES]

    def anchors(self):
        spot = lambda name: V((0,-self.T[name][0],self.T[name][1]))/1000
        return dict(eyes=self.eye,handR=spot('Righthand'),handL=spot('Lefthand'),elbowR=spot('Rightelbow'),elbowL=spot('Leftelbow'))
