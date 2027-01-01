"""Takashi, put together. Needs Blender. Millimetres, upright: +X his left, -Y ahead, +Z up.

Each part of him is a module with a class that this one inherits: takashi_head.py (Head), takashi_cloak.py (Cloak), takashi_robe.py (Robe). His weapons are plain models in
takashi_weapons.py. This file holds what they share: the sections of his trunk, where his arms and hands are, where the sword and its scabbard are, and the order of a drawing.

Clip fields over those of moves.py. One value for the clip, or one per exposure:
  stance   None (sheathed), 'drawn', 'susanoo' or 'domain': see takashi.py
  blade    the sword in his right hand. A clip without blade has it in its scabbard at his left hip
  hands    'right', or 'both': the left hand takes the grip where it can reach it
  left, right   what an empty hand does: 'fist', 'open' or 'loose'
  toes     (right, left): where each foot points, degrees from straight ahead toward the camera
  wind     how hard it blows from ahead of him (raikon_parts.py)

A drawing (step) goes in this order. Every hook ending in _cloth is run on every simulated step and may only solve chains unless draw is set; the others run once, for the picture.
  robe_legs    the hakama. Returns the points it covers: with his trunk they make self.front, the depth map (Screen, shizune_parts.py) that says what lies before what
  reach_arms   self.arms_now[side] = shoulder, elbow, hand, haft (haft: the way the grip points, or None for an empty hand)
  put_away     self.saya_now = place, axes: the scabbard at his left hip
  cloak_cloth, robe_cloth (sleeves, obi, tassels), head_cloth (ribbons)
  robe, cloak, domain, head

The camera looks along +X from his right side, so what is nearer has the smaller x. Nobody sees a thing move along X: what covers what is settled that way and by nothing else.
Four flat tones with a hard edge (ShizuneCostume.cel) paint everything. A model says with Shape.toned how light a place is, from -1 to 1, and with Shape.drawn how much line it gets.
"""
from math import cos, radians, sin
import bpy
import numpy as np
from mathutils import Matrix, Vector as V
from costume import X, Y, Z, srgb
from wardrobe import SIDES, ArmorCostume
from characters.raikon_parts import RaikonCostume
from characters.shizune_parts import INNER, Screen, ShizuneCostume
from characters.soma_parts import SomaCostume
from characters.takashi import BUTT, COLLAR, PAINT, RING, RING_R, TIP, TONES, UNLIT
from characters.takashi_head import Head, face, on_face
from characters.takashi_cloak import Cloak
from characters.takashi_robe import Robe, waraji
from characters.takashi_weapons import burning, flames, ribbons, ribbons_sheathed, saya, sword, wave_blade

# What the models of the others are painted with: Raikon's hand, and Soma's cloth where his own is still to come.
DYE = dict(red='glove',plate='glove',rose='glovelit',knuckle='glovelit',hakama='plum',kosode='plum',plain='plum',soot='plumline',lemon='gold',wood='gold')
NUMBERS = dict(sheath=0.,kick=0.,laid=0.,slide=0.,roll=0.,air=0.,tied=0.,saya_aim=200.)


class TakashiCostume(Head, Cloak, Robe, SomaCostume):
    legs, shins = 1.20, 1.16        # long legs under a long trunk
    dye = property(lambda self: DYE,lambda self,_: None)

    def __init__(self, rig, body, emission, who):
        self.outer, self.hand_axes, self.fields = {}, {}, None
        ArmorCostume.__init__(self,rig,body,emission,who)
        for name,index in self.paint.items():
            if name in TONES:
                self.cel(self.materials[index],PAINT[name],*TONES[name])
            elif name in UNLIT:
                # What gives light itself takes none.
                tree = self.materials[index].node_tree
                glow = next(n for n in tree.nodes if n.type=='EMISSION').inputs[0]
                for wire in list(glow.links):
                    tree.links.remove(wire)
                glow.default_value = (*srgb(PAINT[name]),1)
        self.edge_line = self.materials[-1]
        shoe = waraji()
        for name,model in (('Mask',face()[0]),('Right boot',shoe),('Left boot',shoe)):
            ob = self.parts[name]
            ob.data.polygons.foreach_set('use_smooth',[True]*len(ob.data.polygons))
            ob.data.set_sharp_from_angle(angle=radians(42))
            ob.modifiers['Ink contour'].thickness = -INNER*self.ink
            self.wash(ob,model.tones)
            self.share(ob,model.ink)
        self.models, self.casts, self.caught = {}, {}, None
        self.weights, self.sheets, self.steel, self.scabbard_way, self.corners = {}, {}, None, None, None
        self.lows, self.turns, self.asides, self.front = {}, {}, {}, None
        self.soles = {side:self.parts[side+' boot'].rotation_quaternion.copy() for side in SIDES}
        ring = [(RING+RING_R*cos(a),0,RING_R*sin(a)) for a in np.linspace(0,2*np.pi,24)]
        self.line = np.array([(x,0,z) for x in np.linspace(BUTT,COLLAR,12) for z in (-1.1,1.1)]+ring+
                             [(x,0,TIP[1]*max(0,(x-RING)/(TIP[0]-RING))**2+z) for x in np.linspace(RING+RING_R,TIP[0],30) for z in (-1.8,1.7)])
        for part in (Head,Cloak,Robe):
            part.begin(self)

    def paper(self, paint, *names):
        """A paint that is printed: pictures beside this file, drawn by takashi_cloth.py, multiplied by the four tones. A part gives the places with painted(..., places)."""
        whole, self.cel = self.cel, lambda material,_,deep,shade,light,says=None: ShizuneCostume.cel(material,(214,206,210),(112,100,108),(160,148,156),(255,255,255),says)
        self.printed(self.materials[self.paint[paint]],*(names if len(names)>1 else names*2))
        del self.cel

    # ---- fields ----
    def asked(self, clip, frame):
        found = {name:float(self.read(clip,name,default,frame)) for name,default in NUMBERS.items()}
        found.update(hands=self.read(clip,'hands','right',frame),left=self.read(clip,'left','fist',frame),right=self.read(clip,'right','fist',frame),saya='hip')
        return found

    @property
    def phase(self):
        return dict(susanoo=2,domain=3).get(self.clip.get('stance'),1)

    @property
    def toes(self):
        return dict(zip(SIDES,self.clip.get('toes',(0,0))))

    # ---- a drawing ----
    def step(self, frame, travel, cuffs, draw):
        hip = self.position('Hips')
        speed, spin = self.advance(hip+travel,self.frame('Hips')@X)
        self.now = frame
        self.settle_fields(frame)
        self.strength = self.blow(frame)
        self.stack = self.sections()
        self.legs_now = {side:[self.position(side+n) for n in ('UpLeg','Leg','Foot')] for side in SIDES}
        moving = frame, travel, speed, spin, draw
        cloth = self.robe_legs(*moving)
        if draw:
            self.front = Screen(np.concatenate([np.asarray(c).reshape(-1,3) for c in cloth]+[self.wall(np.linspace(.3,5.2,24),range(0,360,8),1.9).reshape(-1,3)]))
        self.arms_now = self.reach_arms(frame)
        self.put_away(draw)
        self.cloak_cloth(*moving)
        self.robe_cloth(*moving)
        self.head_cloth(*moving)
        if not draw:
            return
        self.robe()
        self.cloak()
        self.domain()
        self.head_drawn()
        q = self.frame('Head')
        self.contour('Mask',q.inverted()@X)
        for side in SIDES:
            # Each foot stands as near or as far as the cloth it comes out of, and points where it should: a planted one always points ahead in the rig.
            ob, bone = self.parts[side+' boot'], self.bone(side+'Foot')
            ob.location = V((0,-bone.bone.length,0))+(self.rig.matrix_world@bone.matrix).to_quaternion().inverted()@X*(.1*self.asides.get(side,0))
            turn = Matrix.Rotation(-radians(self.toes[side]),3,'Z').to_quaternion()
            ob.rotation_quaternion = self.soles[side]@turn
            self.contour(side+' boot',turn.inverted()@(self.frame(side+'Foot').inverted()@X))
        self.armed()
        for key,ob in self.outer.items():
            ob.hide_render = self.parts[key[:-8]].hide_render
        self.eyes.hide_render = not self.clip.get('wake',-1e9)<=frame<self.clip.get('dies',1e9)
        self.eye_facing = (q@Y).x>-.3
        near = -1 if (q@X).x>=0 else 1
        self.eye = (self.position('Head')+q@(self.skull+on_face(5.8,7.5,near)))*.001

    # ---- trunk ----
    def sections(self):
        """Centre, frame, half width, front, back, from the hips (0) to the neck (6): a broad flat breast, square shoulders, a firm waist."""
        hips, low, mid, high = (self.frame(n) for n in ('Hips','Spine','Spine1','Spine2'))
        a, b, c, d, neck = (self.position(n) for n in ('Hips','Spine','Spine1','Spine2','Neck'))
        return [(a+hips@V((0,0,-1.5)),hips,6.2,5.2,5.6), (a.lerp(b,.75),low,5.5,4.7,4.8), (c,mid,6.2,5.2,5.2),
                (d,high,8.3,6.2,6.0), (d.lerp(neck,.5),high,9.2,5.6,6.2), (d.lerp(neck,.86),high,5.8,3.9,5.0),
                (neck+high@V((0,0,1.0)),high,3.0,2.8,3.3)]

    # ---- the sword and its scabbard ----
    def carried(self):
        """The scabbard at his left hip, through the obi: the place of the grip of the sword that is in it, and its axes. The edge is up, as a katana is worn."""
        q, hip = self.frame('Hips'), self.position('Hips')
        along = (q@V((.20,.93,-.27))).normalized()
        mouth = hip+q@V((7.4,-4.6,3.4))
        for _ in range(60):
            if (mouth+along*(TIP[0]+3-RING)).z>2.4:
                break
            along = (along+Z*.05).normalized()
        up = along.cross(q@X)
        up = up if up.z<0 else -up
        up = (up-along*up.dot(along)).normalized()
        return mouth-along*(RING+RING_R), Matrix((along,up.cross(along),up)).transposed()

    def put_away(self, draw):
        held, = self.held
        at, turn = self.saya_now = self.carried()
        if held.at!='hand':
            held.world = Matrix.LocRotScale(at/1000,turn.to_quaternion(),self.rig.matrix_world.to_scale())
            self.turns['Right'] = self.turn_now = turn
        if draw:
            self.rigid('Scabbard','Hips',lambda: saya(worn=True),at,turn)

    def reach_arms(self, frame):
        # Soma's arms take two swords. Takashi has one.
        held = self.held
        if len(held)==1:
            self.held = [held[0],type('None_',(),dict(at='none',side='Left',world=None))()]
        try:
            return super().reach_arms(frame)
        finally:
            self.held = held

    def armed(self):
        """The sword where it is: the ring-guard sword of phase I, or the same one on fire."""
        held, ob = self.held[0], self.parts['Held weapon']
        hull = ob.modifiers['Ink contour']
        if not ob.get('dressed'):
            ob['dressed'] = True
            self.share(ob,held.solid.ink)
            self.wash(ob,held.solid.tones)
            ob.data.polygons.foreach_set('use_smooth',[True]*len(ob.data.polygons))
            ob.data.set_sharp_from_angle(angle=radians(30))
        hull.thickness = -INNER*self.ink
        self.contour('Held weapon',self.turns['Right'].transposed()@X)
        ob.hide_render = held.at=='none' or self.phase==3
        at, turn = (self.arms_now['Right'][2], self.turn_now) if held.at=='hand' else self.saya_now
        if self.phase==3:
            self.rigid('Burning sword','RightHand',burning,at,turn)
            self.rigid('Blade flames','RightHand',flames,at+X*.6,turn)
        # The ribbons at the ring hang down, and the sword lies in its scabbard with its edge up: they are a model of their own for each way it is carried.
        tied = 'none' if held.at=='none' else 'Sheathed ribbons' if held.at!='hand' else 'Ribbons'
        models = {'Ribbons':ribbons,'Sheathed ribbons':ribbons_sheathed}
        if tied in models:
            # With his back to us the ring is beyond him, and so are they.
            beyond = 14. if tied=='Sheathed ribbons' and (self.frame('Hips')@-Y).x>.3 else 0.
            self.rigid(tied,'RightHand',models[tied],at+X*beyond,turn)
        for name,shown in (('Burning sword',self.phase==3),('Blade flames',self.phase==3),*((name,name==tied) for name in models)):
            if name in self.parts:
                self.parts[name].hide_render = not shown

    def room(self, points):
        """How far toward the camera the sword must be held to pass outside all he wears, mm."""
        need = float(self.front.need(points,True,1.6).max()) if self.front is not None else 0
        return min(40,max(0,need,self.brim(points)))

    def measure(self):
        """The feet are measured where they are, not where the last drawing put them for the sake of what covers what."""
        for side in SIDES:
            self.parts[side+' boot'].location = (0,-self.bone(side+'Foot').bone.length,0)
        bpy.context.view_layer.update()
        return ShizuneCostume.measure(self)

    def anchors(self):
        q, root = self.frame('Head'), self.position('Head')
        near = -1 if (q@X).x>=0 else 1
        arms = {name+side[0]:self.arms_now[side][k]/1000 for side in SIDES for name,k in (('elbow',1),('hand',2))}
        at, turn = self.saya_now
        return dict(eyes=(root+q@(self.skull+on_face(5.8,7.5,near,.3)))/1000, scabbard=(at+turn@(X*(RING+RING_R)))/1000, **arms)
