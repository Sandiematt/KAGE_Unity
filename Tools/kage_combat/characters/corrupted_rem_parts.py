"""Corrupted Rem, put together. Needs Blender. Millimetres, upright: +X his left, -Y ahead, +Z up.

Each part of him is a module with a class that this one inherits: corrupted_rem_body.py (Body: the owner's own model, posed by its weights), corrupted_rem_head.py, corrupted_rem_hands.py (Hands),
corrupted_rem_cloth.py (Cloth) and corrupted_rem_sword.py (Zankyo). This file holds what they share: where his arms and his sword are, and the order of a drawing.

Clip fields over those of moves.py. One value for the clip, or one per exposure:
  blade    the sword in his right hand. He has no scabbard: with carry 'none' it is not there
  hands    'right', or 'both': his left hand is on the grip where it can reach it
  left, right   what an empty hand does: 'fist', 'loose', 'open', 'claw' (spread and hooked: the live claw sits on it) or 'point'
  hold     mm from his right hand to his left one on the grip: BEHIND (-6, by itself) or AHEAD, as in his stance. Between the two it slides along the grip
  slide    mm the grip has slid forward through his right hand  roll   the sword turned about its haft, in half turns: 1 has the edge up
  wind     0 hangs, .3 is his stance, 1.3 streams straight back, below 0 it blows from behind
  nod      degrees his head is bowed
  toes     (right, left): degrees each foot points toward the camera. Each may be a list
  air      1: the deck does not tip his sword up

The camera looks along +X from his right side, so what is nearer has the smaller x. Nobody sees a thing move along X: what covers what is settled that way and by nothing else.
"""
from math import cos, radians, sin
from pathlib import Path
import bpy
import numpy as np
from mathutils import Matrix, Vector as V
from costume import X, Y, Z, srgb
from wardrobe import SIDES, ArmorCostume
from characters.raikon_parts import INNER, Shape, WIND
from characters.shizune_parts import Screen, ShizuneCostume
from characters.soma_parts import SomaCostume
from characters.corrupted_rem import BEHIND, CHARACTER, PAINT, TONES, UNLIT
from characters.corrupted_rem_body import Body, matrix
from characters.corrupted_rem_cloth import BELT, Cloth
from characters.corrupted_rem_garments import Garments
from characters.corrupted_rem_hands import Hands
from characters.corrupted_rem_head import BAND, TIE, at as head_at, band, crescent, face, hair, knot, skin, tail
from characters.corrupted_rem_sword import LINE, zankyo

CONTOUR = .46           # the strong line round him: as fine as in the owner's pictures
WRIST = 3.0             # from his wrist to the middle of his fist, mm
NUMBERS = dict(slide=0.,roll=0.,air=0.,hold=BEHIND)
WORDS = dict(hands='right',left='loose',right='fist')
SEAT = V(CHARACTER['head']['offset'])   # the middle of his skull from the Head bone, in the head's own axes


def boot():
    """Nothing: his feet are the model's."""
    from parts import Solid
    s = Solid()
    s.profile(V(),X,Y,[(-.1,.1,.1),(.1,.1,.1)],['dark'],n=4)
    return s


class RemCostume(Hands, Garments, Body, Cloth, SomaCostume):
    legs, shins, torso = 1.074, .890, 1.307       # the owner's model at 51 mm a metre. His hips and ankles stand where the rig's do, his trunk is longer

    def __init__(self, rig, body, emission, who):
        self.outer, self.hand_axes, self.fields, self.sheets_ink = {}, {}, None, {}
        ArmorCostume.__init__(self,rig,body,emission,who)
        self.dye = dict(rose='glovelit',knuckle='glovelit',red='glove',plate='glove')
        for name,index in self.paint.items():
            if name in TONES:
                ShizuneCostume.cel(self.materials[index],PAINT[name],*TONES[name])
            elif name in UNLIT:
                self.flat_paint(self.materials[index],PAINT[name])
        self.pictured(self.materials[self.paint['body']],'corrupted_rem_paint.png')
        self.pictured(self.materials[self.paint['cloth']],'corrupted_rem_cloth.png',inside=.50)
        self.ink_sheet = bpy.data.materials.new('Cloth ink')
        self.ink_sheet.use_nodes = True
        nodes = self.ink_sheet.node_tree.nodes
        nodes.clear()
        e, o = nodes.new('ShaderNodeEmission'), nodes.new('ShaderNodeOutputMaterial')
        self.ink_sheet.node_tree.links.new(e.outputs[0],o.inputs[0])
        self.pictured(self.ink_sheet,'corrupted_rem_cloth_ink.png',flat=PAINT['seam'])
        self.edge_line = self.materials[-1]
        for side in SIDES:
            bpy.data.objects.remove(self.parts.pop(side+' boot'))
        self.parts['Mask'].modifiers['Ink contour'].thickness = -INNER*self.ink
        self.models, self.casts, self.caught = {}, {}, None
        self.weights, self.sheets, self.steel, self.scabbard_way, self.corners = {}, {}, None, None, None
        self.lows, self.turns_of, self.front, self.tail_grids = {}, {}, None, {}
        self.begin()

    # ---- paint ----
    @staticmethod
    def flat_paint(material, paint):
        tree = material.node_tree
        glow = next(n for n in tree.nodes if n.type=='EMISSION').inputs[0]
        for wire in list(glow.links):
            tree.links.remove(wire)
        glow.default_value = (*srgb(paint),1)

    @staticmethod
    def pictured(material, name, inside=1., flat=None):
        """A material that is a picture beside this file, as it stands: flat tones, and nothing where the picture is clear. inside: how dark the other side of a cloth is."""
        tree = material.node_tree
        nodes, link = tree.nodes, tree.links.new
        glow, out = next(n for n in nodes if n.type=='EMISSION'), next(n for n in nodes if n.type=='OUTPUT_MATERIAL')
        for wire in list(glow.inputs[0].links):
            tree.links.remove(wire)
        place, picture = nodes.new('ShaderNodeUVMap'), nodes.new('ShaderNodeTexImage')
        place.uv_map = 'paint'
        picture.image = bpy.data.images.load(str(Path(__file__).with_name(name)))
        picture.interpolation = 'Linear'
        link(place.outputs[0],picture.inputs[0])
        if flat:
            glow.inputs[0].default_value = (*srgb(flat),1)
        elif inside<1:
            side, mix = nodes.new('ShaderNodeNewGeometry'), nodes.new('ShaderNodeVectorMath')
            mix.operation = 'SCALE'
            level = nodes.new('ShaderNodeMapRange')
            level.inputs[3].default_value, level.inputs[4].default_value = 1., inside
            link(side.outputs['Backfacing'],level.inputs[0])
            link(picture.outputs[0],mix.inputs[0])
            link(level.outputs[0],mix.inputs['Scale'])
            link(mix.outputs[0],glow.inputs[0])
        else:
            link(picture.outputs[0],glow.inputs[0])
        if name.startswith('corrupted_rem_cloth'):
            clear, blend, cut = nodes.new('ShaderNodeBsdfTransparent'), nodes.new('ShaderNodeMixShader'), nodes.new('ShaderNodeMath')
            cut.operation = 'GREATER_THAN'
            cut.inputs[1].default_value = .5
            link(picture.outputs[1],cut.inputs[0])
            link(cut.outputs[0],blend.inputs[0])
            link(clear.outputs[0],blend.inputs[1])
            link(glow.outputs[0],blend.inputs[2])
            link(blend.outputs[0],out.inputs[0])

    def cloth_contour(self, name, ob):
        """The strong line round him goes round his loose cloth as well: a black copy far behind him, a little larger."""
        copy = bpy.data.objects.new(name+' ink',ob.data)
        bpy.context.scene.collection.objects.link(copy)
        copy.parent = ob
        for slot in range(len(copy.material_slots)):
            copy.material_slots[slot].link = 'OBJECT'
            copy.material_slots[slot].material = self.ink_sheet
        self.sheets_ink[name] = copy

    # ---- fields ----
    def asked(self, clip, frame):
        out = {name:float(self.read(clip,name,default,frame)) for name,default in NUMBERS.items()}
        out['wind'] = self.wind_of(clip,frame)
        out.update({name:self.read(clip,name,default,frame) for name,default in WORDS.items()})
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

    @property
    def toes(self):
        return {side:self.read({**self.clip,'toes':way},'toes',0,self.now) for side,way in zip(SIDES,self.clip.get('toes',(0,0)))}

    # ---- a drawing ----
    def step(self, frame, travel, cuffs, draw):
        hip = self.position('Hips')
        speed, spin = self.advance(hip+travel,self.frame('Hips')@X)
        self.now = frame
        self.settle_fields(frame)
        s = self.strength = self.fields['wind']
        self.lean = .5*min(14.,(abs(s)/.3)**2.5)*(1 if s>=0 else -1)
        self.pose_body()
        self.legs_now = {side:[V(self.bones_now[side+n][1]) for n in ('UpLeg','Leg','Foot')] for side in SIDES}
        head, q = self.position('Head'), self.frame('Head')
        self.skull_now = head+q@SEAT
        self.tie_now = self.skull_now+q@head_at(*TIE), q
        # The knot of the headband slides round to the side we see.
        turn = self.head_turn(q)
        self.knot_way = radians(104+70*turn) if turn>=0 else radians(104)
        near = -1 if (q@X).x>=0 else 1
        self.near = near
        # The ends of the band come from the back of it.
        y, w = BAND(3.0)
        self.knot_now = self.skull_now+q@skin(near*2.75,y,.3), q
        self.flesh = Screen(self.shape_now[self.screened]) if draw else None
        self.tails(frame,travel,speed,spin,draw)
        if draw:
            self.front = Screen(np.concatenate([self.shape_now[self.screened],*(g.reshape(-1,3) for g in self.tail_grids.values())]))
        self.arms_now = self.reach_arms(frame)
        held = self.held[0]
        hand, axis = self.arms_now['Right'][2], self.turn_now
        self.pommel_now = hand+axis@V((-9.9+self.fields['slide'],0,-.5))
        self.ribbons(frame,travel,speed,spin,draw)
        self.belt(frame,travel,speed,spin,draw)
        self.tassel(frame,travel,speed,spin,draw)
        swing = self.swing_tail(frame,travel,speed,spin,draw)
        if not draw:
            return
        self.body_drawn()
        self.collar()
        self.head_drawn(swing)
        for side in SIDES:
            _, elbow, hand, haft = self.arms_now[side]
            low = (hand-elbow).normalized()
            self.hand(side,elbow,hand,haft,low)
            # The last turn of the wrapping, over the seam between the arm and the hand.
            cuff = Shape()
            cuff.cord([hand-low*d for d in (5.0,4.7,3.4,2.2,1.9)],[1.45,1.62,1.60,1.50,1.30],'glovelit' if side=='Left' else lambda i,j: 'bandage' if i==1 else 'glovelit',n=14)
            self.articulated(side+' cuff',side+'ForeArm',cuff)
            self.bell(side)
        ob = self.parts['Held weapon']
        hull = ob.modifiers['Ink contour']
        if not hull.vertex_group:
            self.share(ob,held.solid.ink)
            self.wash(ob,held.solid.tones)
            ob.data.polygons.foreach_set('use_smooth',[True]*len(ob.data.polygons))
            ob.data.set_sharp_from_angle(angle=radians(30))
        hull.thickness = -.24*self.ink
        self.contour('Held weapon',self.turn_now.transposed()@X)
        ob.hide_render = held.at=='none'
        for o in self.outer.values():
            o.modifiers['Ink contour'].thickness = -CONTOUR*self.ink
        for key,o in self.outer.items():
            o.hide_render = self.parts[key[:-8]].hide_render

    def head_turn(self, q):
        """-1 when he looks at us, 0 from beside, 1 when his back is to us."""
        return max(-1.,min(1.,(q@-Y).x))

    def head_drawn(self, swing):
        q, at = self.frame('Head'), self.skull_now
        turn = q.to_matrix()
        self.contour('Mask',q.inverted()@X)
        self.rigid('Hair','Head',hair,at,turn)
        neck = Shape()
        low, high = V(self.bones_now['Neck'][1]), at+q@V((0,1.4,-4.6))
        neck.cord([low-self.frame('Spine2')@Z*1.5,low.lerp(high,.5)-q@Y*.0,high],[2.7,2.9,3.3],'face',n=16)
        self.articulated('Neck','Head',neck,0)
        self.rigid('Band','Head',band,at,turn)
        look = self.head_turn(q)
        # The crescent: in the middle of his brow from ahead, on our side of it from beside.
        a = self.near*radians(43)*(1-abs(look))**.7
        outer, inner = crescent()
        y, w = BAND(a)
        points = []
        for ring in (outer,inner):
            for px,pz in ring:
                points.append(skin(a+self.near*px*-.16,y-pz/.0190-4,.66))
        n = len(outer)
        if 'Crescent' not in self.models:
            m = self.models['Crescent'] = Shape()
            m.vertices, m.faces = points, [(i,i+1,n+i+1,n+i) for i in range(n-1)]
            m.colors = ['white']*len(m.faces)
        self.lay('Crescent','Head',np.array([tuple(at+q@p) for p in points]),self.models['Crescent'],0,contour=False).hide_render = look>.55
        way = self.knot_way
        y, w = BAND(way)
        place, out = skin(self.near*way,y,.35), (skin(self.near*way,y,3.)-skin(self.near*way,y,.35)).normalized()
        side = Z.cross(out).normalized()
        self.rigid('Knot','Head',knot,at+q@place,(q.to_matrix()@Matrix((out,side,out.cross(side))).transposed()))
        if 'Ponytail' not in self.models:
            m = self.models['Ponytail'] = tail()
            self.tail_points = np.array([tuple(v) for v in m.vertices])
        root, way, moved = swing
        p = self.tail_points@matrix(q).T+np.array(tuple(at))
        along = np.clip((p-np.array(tuple(root)))@np.array(tuple(way))/11.,0,1)
        k = along*5
        low = np.minimum(4,k.astype(int))
        p += moved[low]+(moved[low+1]-moved[low])*(k-low)[:,None]
        self.lay('Ponytail','Head',p,self.models['Ponytail'],INNER)
        self.eyes.hide_render = not self.clip.get('wake',-1e9)<=self.now<self.clip.get('dies',1e9)
        self.eye_facing = (q@Y).x>-.3
        self.eye = (at+q@skin(self.near*radians(38),676,.1))*.001

    # ---- arms and sword ----
    def room(self, points):
        """How far toward the camera his sword must be held to pass outside all he wears, mm."""
        return min(40,max(0,float(self.front.need(points,True,1.5).max()))) if self.front is not None else 0

    def reach_arms(self, frame):
        held, = self.held
        f, scale = self.fields, self.rig.matrix_world.to_scale()
        held.world = None
        self.turn_now = Matrix.Identity(3)
        out = {}
        for side in SIDES:
            shoulder, bend, wrist = (V(self.bones_now[side+n][1]) for n in ('Arm','ForeArm','Hand'))
            upper, lower = (bend-shoulder).length, (wrist-bend).length+WRIST
            hand, haft = wrist+(wrist-bend).normalized()*WRIST, None
            if side=='Right' and held.at=='hand':
                turn, lift = self.cleared('zankyo',held.solid.vertices,held.aim,held.yaw,hand.z,f['slide'],f['roll'])
                hand = hand+Z*lift
                spine = (LINE+np.array((f['slide'],0,0)))@np.array(turn).T
                hand.x -= self.room(spine+np.array(tuple(hand)))
                self.turn_now, haft = turn, turn@X
                held.world = Matrix.LocRotScale((hand+haft*f['slide'])/1000,turn.to_quaternion(),scale)
            elif side=='Left' and f['hands']=='both' and held.at=='hand':
                right, blade = out['Right'][2], out['Right'][3]
                # As near to where the clip has it as his arm reaches, on the grip and off his other hand.
                want = f['hold']
                spots = [want+d for d in (0,.5,-.5,1,-1,1.5,-1.5)]
                spot = next((d for d in spots if V((0,*(right+blade*d-shoulder).yz)).length<=(upper+lower)*1.03),None)
                if spot is not None:
                    hand, haft = right+blade*spot, blade
            elbow = self.bent(shoulder,bend,hand,upper,lower)
            out[side] = shoulder, elbow, hand, haft
            self.aim_arm(side,shoulder,elbow,hand)
        return out

    def measure(self):
        """The soles of the model, with their ink, where this pose has them."""
        sole = self.soles()-.45*self.ink
        pads = {**self.who.get('pads',{})}
        if getattr(self,'falls',False):
            pads.update(self.who.get('lying',{}))
        body = min(sole/1000,*((self.position(name).z-size)*.001 for name,size in pads.items()))
        return sole/1000, body, [self.position(s+'Leg').lerp(self.position(s+'Foot'),.55) for s in SIDES]

    def anchors(self):
        arms = {name+side[0]:self.arms_now[side][k]/1000 for side in SIDES for name,k in (('elbow',1),('hand',2))}
        q = self.frame('Head')
        return dict(eyes=(self.skull_now+q@skin(self.near*radians(38),676,.4))/1000, **arms)
