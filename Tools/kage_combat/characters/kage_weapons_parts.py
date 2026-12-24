"""Kage with a weapon that is not his katana: his own costume, holding solid models.

Every weapon has two files of its own, so two people can draw weapons at the same time:
  characters/kage_<weapon>.py        the CHARACTER: dict(KAGE, ...) with dress=('characters.kage_<weapon>_parts','<Class>')
  characters/kage_<weapon>_parts.py  its models (functions returning a Solid) and a subclass of KageWeaponCostume with its METAL
This file is shared by all of them. Change it only for something every weapon needs, and draw the others' Idle again after.

Clip fields read here, beside those of moves.py:
  slide   mm the weapon has run forward through his right hand. One value, or one per exposure
  hands   'both': the left hand takes the haft wherever it can reach it, within hold=(near, far) mm ahead of the right hand
          (negative is behind it). 'right': the left arm keeps its source. One value, or one per exposure. HANDS is the default
  air     True: in the air, where physics gives the height, the weapon may point below the deck line of the strip. One value, or one per
          exposure (a finisher's flight). Read by the weapons that have such blows (aloft)
"""
from math import cos, radians, sin, sqrt
from mathutils import Vector as V
from costume import X, Y, Z, srgb
from dynamics import KageCostume
from look import shade
from parts import Solid, radial

FIST = 2.6      # mm from the wrist to the middle of the drawn fist


class KageWeaponCostume(KageCostume):
    METAL = {}          # paint of the models, sRGB. Same two-band shading as every fighter's equipment
    UNLIT = ()          # names in METAL that keep one flat tone: a glow, an edge light
    HANDS = 'right'
    KATANA = True       # his own sword stays in its scabbard at the hip, as on the clips every set borrows from KageCombat

    def __init__(self, rig, body, emission):
        super().__init__(rig,body,emission)
        for name,color in self.METAL.items():
            assert name not in self.paint, (name,'is one of his own paints')
            m = emission('Cloth '+name,srgb(color))
            if name not in self.UNLIT:
                shade(m.node_tree,m.node_tree.nodes['Emission'],(*srgb(color),1))
            # The contour stays the last slot.
            self.paint[name] = len(self.materials)-1
            self.materials.insert(-1,m)
        self.moved = {}     # joints of his left arm where the haft takes them, by bone name

    def position(self, name):
        found = self.moved.get(name)
        return found.copy() if found else super().position(name)

    def at_exposure(self, name, default, frame):
        """A clip field of this file at a source frame: words step, numbers ease between exposures."""
        values = self.clip.get(name,default)
        if not isinstance(values,list):
            return values
        keys = sorted(dict(zip(self.clip['frames'],values)).items())
        if isinstance(values[0],str):
            return ([v for f,v in keys if f<=frame] or [keys[0][1]])[-1]
        for (a,u),(b,v) in zip(keys,keys[1:]):
            if frame<=b:
                return u+(v-u)*max(0,frame-a)/(b-a)
        return keys[-1][1]

    def grip(self, side):
        turn = (self.rig.matrix_world @ self.bone(side+'Hand').matrix).to_quaternion()
        return super().position(side+'Hand')+turn@V((0,2.15,.65))

    def way(self, held, slide=0):
        """Which way the haft points, after tipping it up until its lowest point rests on the deck."""
        height = self.grip(held.side).z
        for _ in range(120):
            s, c = sin(radians(held.aim)), cos(radians(held.aim))
            low, end = min(((p.x+slide)*s+p.z*c,p.x+slide) for p in held.solid.vertices)
            if height+low>=.6*self.ink-.01:
                break
            held.aim += (1 if c>=0 else -1)*(1 if end>0 else -1)
        return radial(-radians(held.yaw))*cos(radians(held.aim))+Z*sin(radians(held.aim))

    def take(self, frame):
        """Run the weapon through his right hand and lead his left one to it."""
        self.moved = {}
        self.both = False
        for held in self.held:
            if held.at!='hand' or not held.solid:
                continue
            main = held is self.held[0]
            slide = self.at_exposure('slide',0,frame) if main else 0
            blade = self.way(held,slide)
            unit = self.rig.matrix_world.to_scale().x
            hand = (self.rig.matrix_world@self.bone(held.side+'Hand').matrix).to_quaternion()
            if not hasattr(held,'home'):
                held.home = held.rest.copy()
            held.rest = held.home+hand.inverted()@(blade*(slide/1000/unit))
            if not main or self.at_exposure('hands',self.HANDS,frame)!='both':
                continue
            shoulder, elbow, wrist = (super(KageWeaponCostume,self).position('Left'+n) for n in ('Arm','ForeArm','Hand'))
            right = self.grip('Right')
            near, far = held.spec.get('hold',(7,26))
            upper, lower = (elbow-shoulder).length, (wrist-elbow).length
            want = max(near,min(far,(wrist-right).dot(blade)))
            spots = [near+(far-near)*i/24 for i in range(25)]
            spots = [d for d in spots if (right+blade*d-shoulder).length<=(upper+lower+FIST)*.985]
            if not spots:
                continue
            target = right+blade*min(spots,key=lambda d:abs(d-want))
            # The fist, not the wrist, closes on the haft.
            for _ in range(3):
                wrist = target-(target-elbow).normalized()*FIST
                elbow = self.bent(shoulder,elbow,wrist,upper,lower)
            self.moved = {'LeftForeArm':elbow,'LeftHand':wrist}
            self.both = True

    @staticmethod
    def bent(shoulder, elbow, hand, upper, lower):
        """The elbow of an arm that must end at hand, bent the way the source bends it."""
        line = hand-shoulder
        d = max(abs(upper-lower)+.2,min(upper+lower-.05,line.length))
        axis = line.normalized()
        pole = (elbow-shoulder)-axis*(elbow-shoulder).dot(axis)
        pole = pole.normalized() if pole.length>.2 else (-Z+axis*axis.z).normalized()
        along = (upper**2+d**2-lower**2)/(2*d)
        return shoulder+axis*along+pole*sqrt(max(0,upper**2-along**2))

    def lead_arms(self, trunk):
        super().lead_arms(trunk)
        # A left hand on the haft comes forward with the weapon, however far along it is.
        if self.both and self.weapon_shift:
            self.shift['Left'] = self.weapon_shift

    def saya(self, hip):
        if self.KATANA:
            sheathed, self.sheathed = self.sheathed, True
            super().saya(hip)
            self.sheathed = sheathed
            # render.py hides the object called Saya while a weapon is in the hand. This one is worn all the time.
            self.parts['Saya'].name = 'Worn saya'

    def aloft(self, frame=None):
        """True at an exposure the clip's air puts in the air (above): the weapon may point below the deck line there."""
        return self.at_exposure('air',0,getattr(self,'shown',0) if frame is None else frame)>.5

    def step(self, frame, travel, cuffs, draw):
        self.shown = frame        # the source frame on show, for aloft
        self.moved, self.both = {}, False
        if draw:
            self.take(frame)
        super().step(frame,travel,cuffs,draw)
