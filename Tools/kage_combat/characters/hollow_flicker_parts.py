"""The Flicker's beak, bindings and shards of violet steel. Bind dimensions in mm."""
from math import cos, sin, radians, tau
import bpy
from mathutils import Vector as V
from costume import X, Y, Z
from parts import Solid, radial
from wardrobe import ArmorCostume, SIDES
from characters.hollow_parts import hollow_face, surface, torn_cloth


def visor():
    face, eyes = hollow_face()
    # Ash lacquer below the peak. Carry the crack on round the temple.
    face.colors = ['mask' if c=='skin' else c for c in face.colors]
    for sign in (-1,1):
        crack = [surface(sign,a,z,1.22) for a,z in
                 ((.49,7.7),(.73,8.3),(.77,7.6),(.98,8.1),(1.18,9.6))]
        eyes.cord(crack,[.19,.31,.23,.38,.06],'glow',n=6)
    return face,eyes


def hood():
    silk = Solid()
    # Open below the brow. The two folds come together in a point over the visor.
    silk.loft([[V((w*sin(a),back-d*cos(a)-peak*max(0,cos(a))**5,z))
                for a in (tau*j/24 for j in range(24))]
               for z,w,d,back,peak in ((9.8,7,8,0,5.6),(10.5,7.8,8.8,0,6.7),
                                       (11.4,7.9,9,0,5.1),(15,7,8,1,1.3),
                                       (17.4,4.8,5.3,1,0),(18.1,1.2,1,1,0))],
              ['shadow','rim','lit','mid','lit'])
    silk.loft([[V((w*sin(a),back-d*cos(a),z)) for z,w,d,back in
                ((-3,5,5,3),(-2,7.5,7,3),(2,8,8,2),(10,7.9,9,1),
                 (14,7,7,1),(13,6,6,1),(2,6,6,2),(-2,4,4,3))]
               for a in (1.25+(tau-2.5)*j/20 for j in range(21))],
              lambda i,j: ('shadow','lit','mid','cloth','lit','shadow','shadow','cloth')[j])
    return silk


def fang():
    steel = Solid()
    steel.profile(V(),Y,Z,[(-5.8,.65,.8),(-4.9,1.45,1.6),(-4.1,1,1),(3,1,1),
                           (3.1,1.4,3.7),(3.8,1.6,3.3),(4.2,1,1.7)],
                  ['hot','deep','ink','shadow','rim','steel_dark'],bevel=.49)
    # Diamond section, split violet fuller and a pale cutting edge.
    steel.loft([[V((x,y*w,z*w+lift)) for y,z in
                 ((0,-1.9),(-.54,-.88),(-.76,.25),(-.49,.84),(0,1.55),
                  (.49,.84),(.76,.25),(.54,-.88))]
                for x,w,lift in ((4,.8,0),(6.8,1.2,0),(10,1,.14),(18,.72,.36),(24,.012,0))],
               lambda i,j: ('white','steel','bright','glow','glow','bright','steel','white')[j])
    return steel


class FlickerCostume(ArmorCostume):
    def measure(self):
        sole, body, calves = super().measure()
        # In the inverted part of the roll the peaked hood reaches the floor
        # before the head pad. Include the ink hull just as for the boots.
        if (self.frame('Head')@Z).z < 0:
            hood_mesh = self.parts['helmet'].evaluated_get(bpy.context.evaluated_depsgraph_get())
            body = min(body,min((hood_mesh.matrix_world@v.co).z for v in hood_mesh.data.vertices))
        hands = min(self.grip(side).z for side in SIDES)
        return sole, min(body,(hands-4.3)*.001), calves

    def clear(self, held):
        # On the floor pivot around the fist, including when the pommel lands first.
        height = self.grip(held.side).z
        for _ in range(91):
            a = radians(held.aim)
            low,x = min((p.x*sin(a)+p.z*cos(a),p.x) for p in held.solid.vertices)
            if height+low >= .6*self.ink:
                break
            held.aim += 1 if x*cos(a)>=0 else -1
        a = radians(held.aim)
        return radial(-radians(held.yaw))*cos(a)+Z*sin(a)

    def step(self, frame, travel, cuffs, draw):
        if not draw:
            return
        self.bindings()
        for side in SIDES:
            self.leg(side,self.trousers_volume(side))
        self.arms()
        q = self.frame('Head')
        base = self.position('Head')+q@self.skull
        self.eye = (base+q@surface(-1,.62,5.05,.6))*.001
        self.eyes.hide_render = (frame>=self.clip.get('dies',1e9) or frame<self.clip.get('wake',-1)
                                 or (self.clip.get('tuck',False) and 25<=frame<=46))
        self.eye_facing = (q@Y).x>-.28 and not self.eyes.hide_render
        # Match the ripple in the ties and sash to Death at each splice.
        frame += self.clip.get('cloth_offset',0)
        # Keep the ties separate in profile. Both flatten under the hood during a fall.
        for sign,length,drop in ((-1,29,1),(1,23,9)):
            knot = base+q@V((sign*3.8,6.2,9))
            self.ribbon('Tie '+str(sign),'Head',knot,length,drop,2.6,frame+sign*4,
                        (.68,.83,.89,1,.76),('cloth','lit','deep','rim') if sign<0
                        else ('shadow','wrap','mask_dark','mask'))
        hip = self.position('Hips')
        self.ribbon('Tatter','Hips',hip+self.frame('Hips')@V((-4,5,1)),38,22,6,frame,
                    (.82,1,.93,.68,.8,.59,.88,.92),('cloth','mid','deep','bright'))

    def ribbon(self, name, bone, root, length, drop, width, frame, hem, tones):
        path = []
        # The closer the knot is to the deck, the more the fold lies on its side.
        lift = min(1,max(0,(root.z-6)/16))
        for i in range(9):
            t = i/8
            p = root+Y*(length*t)+Z*(2.2*t*sin(frame*.19-t*5)-drop*t*(1.5-.5*t))
            p.z = max(2.1+lift*width,p.z)
            path.append(p)
        cloth = torn_cloth(path,V((1,0,2.4*lift)),(width*.69,width),hem,tones)
        for p in cloth.vertices:
            p.z = max(.65,p.z)
        self.articulated(name,bone,cloth)

    def bindings(self):
        hip,mid,chest,neck,head = (self.position(n) for n in ('Hips','Spine1','Spine2','Neck','Head'))
        q,r,s = (self.frame(n) for n in ('Hips','Spine1','Spine2'))
        wraps = Solid()
        # Overlapping bias bands follow the twist between pelvis and shoulders.
        stations = [(hip-q@Z*4,q,7),(hip,q,7.6),(mid,r,6.3),(mid.lerp(chest,.4),r,7.1),
                    (chest,s,8.4),(chest.lerp(neck,.5),s,9),(neck,s,4.4)]
        wraps.loft([[p+rot@V((w*sin(a),-.84*w*cos(a),(-1)**i*1.4*sin(a)))
                     for a in (tau*j/24 for j in range(24))]
                    for i,(p,rot,w) in enumerate(stations)],
                   ['shadow','cloth','wrap','mask_dark','wrap','cloth'])
        for p,rot,w in stations[2:6]:
            wraps.loft([[p+rot@V(((w+h)*sin(a),-(.84*w+h)*cos(a),1.9*sin(a)+z))
                         for z,h in ((-1,-.9),(-1,.54),(.45,.75),(.92,.62),(.96,-.9))]
                        for a in (tau*j/24 for j in range(24))],
                       lambda i,j: ('shadow','cloth','mask','wrap','shadow')[j],loop=True)
        self.articulated('Wraps','Spine1',wraps)
        collar = Solid()
        collar.cord([neck-s@Z*4,neck,neck.lerp(head,.48),head],[4.8,6.5,5.3,3.6],
                    lambda i,j: ('mid','deep','cloth')[i],n=16)
        self.articulated('Cowl','Neck',collar)
        sash = Solid()
        sash.profile(hip,q@X,q@Y,[(-5,7,5.6),(-3,8.2,7),(.5,8.4,7.3),(1,8.6,7.5),
                                  (3.2,8.1,6.8),(3.7,7.4,6.3)],['shadow','mid','bright','deep','lit'])
        self.articulated('Sash','Hips',sash)
