"""Akari's costume: puts her parts together (akari.py lists the files). Needs Blender. Millimetres, upright: +X her left, -Y ahead, +Z up.

She is built as Raikon and Sayo are: what lies on cloth is a flat pattern warped onto the sheet under it, the ink is thin inside her and strong round the whole of
her, and a mesh has only the paints it uses. Each part is a mixin with <part>_build (once) and <part>_step or <part>_draw (every drawing).
"""
from math import radians
import bpy
import numpy as np
from mathutils import Matrix, Vector as V
from costume import X, Y, Z, srgb
from parts import Solid
from wardrobe import SIDES, ArmorCostume
from characters.akari import LEGS, PAINT, PHASES
from characters.sayo_parts import SayoCostume
# parts.find looks for her models here.
from characters.akari_body import Body, boot
from characters.akari_fans import Fans, front_fan, rear_fan
from characters.akari_head import Head, eye_point, face, hair
from characters.akari_skirt import Skirt

UNLIT = ('silk','silkdark','rose','lash','jewellit','knuckle','sakuralit','pollen')       # one flat tone, whichever way they face
# Where the light ends on a paint, and how dark its shaded band is. The painting's sumi is nearly black but for a few lit planes.
BANDS = [(('sumi','leg','boot','glove'),.56,(.24,.24,.26)), (('hair',),.34,(.40,.36,.40)), (('gold',),.30,(.70,.58,.52)), (('sakura','pink'),.26,(.66,.50,.60)), (('',),.30,(.54,.48,.54))]


class AkariCostume(Head, Body, Skirt, Fans, SayoCostume):
    legs = LEGS

    def __init__(self, rig, body, emission, who):
        self.outer, self.hand_axes, self.slim, self.back_of, self.waits = {}, {}, None, None, False
        ArmorCostume.__init__(self,rig,body,emission,who)
        self.phase = 1
        for name,index in self.paint.items():
            ramp = next((n for n in self.materials[index].node_tree.nodes if n.type=='VALTORGB'),None)
            if not ramp:
                continue
            ends = ramp.color_ramp.elements
            if name in UNLIT:
                ends[0].color = (1,1,1,1)
                continue
            place, shade = next((p,s) for names,p,s in BANDS if name.startswith(names))
            ends[0].color, ends[1].position = (*shade,1), place
        self.flats, self.solid, self.points, self.weights = {}, {}, {}, {}
        self.sheets = {}        # the skirt of this drawing, for what must stay outside it: {name: Drape}
        self.steel = self.scabbard_way = self.thumb = None
        bpy.context.scene.render.use_persistent_data = True
        for part in ('head','body','skirt','fans'):
            getattr(self,part+'_build')()

    # ---- phases ----
    def show_phase(self):
        """Repaint what PHASES names. A clip says its phase itself, or by its stance."""
        phase = self.clip.get('phase',1)
        if phase==self.phase:
            return
        self.phase = phase
        for name,color in {**PAINT,**PHASES.get(phase,{})}.items():
            tree = self.materials[self.paint[name]].node_tree
            mul = next((n for n in tree.nodes if n.type in ('MIX_RGB','MIX') and not n.inputs[1].is_linked),None)
            socket = mul.inputs[1] if mul else tree.nodes['Emission'].inputs[0]
            socket.default_value = (*srgb(color),1)

    # ---- meshes ----
    def reshape(self, name, model):
        """New points for a mesh whose faces stay: a fan that opens, in the axes of its own socket."""
        data = self.parts[name].data
        data.vertices.foreach_set('co',np.array([tuple(p) for p in model.vertices],np.float32).ravel())
        data.update()
        if name not in self.weights:
            self.weights[name] = True
            self.share(self.parts[name],getattr(model,'ink',None))

    def articulated(self, name, parent, solid, line=.30):
        points = np.array([tuple(v) for v in solid.vertices])
        if self.slim is not None and name.endswith((' grip',' fist',' palm',' loose')):
            points = self.slim+(points-self.slim)*self.SLIM       # a slighter hand, about the place where it holds what it holds
        return self.lay(name,parent,points,solid,line)

    # ---- a drawing ----
    def step(self, frame, travel, cuffs, draw):
        for held in self.held:
            held.show()
        hip = self.position('Hips')
        speed, spin = self.advance(hip+travel,self.frame('Hips')@X)
        self.now = frame
        self.strength = s = self.blow(frame)
        # How far cloth leans back for each mm it falls, and how much it flutters.
        self.lean = (.07+2.4*abs(s)**1.25)*(1 if s>=0 else -1)
        self.flutter = .02+.42*abs(s)
        self.stack = self.sections()
        self.legs_now = {side:[self.position(side+n) for n in ('UpLeg','Leg','Foot')] for side in SIDES}
        self.skirt_step(frame,travel,speed,spin,draw)
        self.arms_now = self.reach_arms(frame)      # after the skirt, which the hands stay outside of
        self.head_step(frame,travel,speed,spin,draw)
        if not draw:
            return
        self.show_phase()
        self.skirt_draw(frame)
        self.body_draw(frame)
        self.head_draw(frame)
        self.fans_draw(frame)
        # What is mounted once turns with its bone.
        for name in ('Mask','Hair','Right boot','Left boot'):
            bone = name.replace(' boot','Foot') if 'boot' in name else 'Head'
            self.contour(name,self.frame(bone).inverted()@X)
        for held,name in zip(self.held,('Held weapon','Held off weapon')):
            self.contour(name,self.aimed(held).transposed()@X)
            self.parts[name].hide_render = held.at=='none'
            self.parts[name].modifiers['Ink contour'].thickness = -.34*self.ink
        for key,ob in self.outer.items():
            ob.hide_render = self.parts[key[:-8]].hide_render
        q = self.frame('Head')
        self.eyes.hide_render = frame>=self.clip.get('dies',1e9)
        self.eye_facing = (q@Y).x>-.3
        near = -1 if (q@X).x>=0 else 1
        self.eye = (self.position('Head')+q@(self.skull+eye_point(near)))*.001

    # ---- points ----
    def anchors(self):
        """Points for effects that the bones do not know (render.py): her eyes and her arms as they are drawn, metres."""
        q, root = self.frame('Head'), self.position('Head')
        near = -1 if (q@X).x>=0 else 1
        eye = lambda side: root+q@(self.skull+eye_point(side))
        aside = min(1,abs((q@Y).y))
        arms = {name+side[0]:self.arms_now[side][k]/1000 for side in SIDES for name,k in (('elbow',1),('hand',2))}
        return dict(eyes=((eye(1)+eye(-1))*.5).lerp(eye(near),aside)/1000, scabbard=None, **arms)
